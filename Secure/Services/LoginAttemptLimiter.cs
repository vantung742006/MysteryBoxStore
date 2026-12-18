namespace MysteryBoxStore.Secure.Services;

/// <summary>
/// In-process, per-client-IP rolling-window login limiter. State is bounded and is
/// intentionally local to one application instance.
/// </summary>
public sealed class LoginAttemptLimiter
{
    private const int FailureLimit = 5;
    private const int MaximumTrackedAddresses = 10_000;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan CapacityRetry = TimeSpan.FromMinutes(1);

    private readonly object _gate = new();
    private readonly Dictionary<string, AttemptState> _attempts = new(StringComparer.Ordinal);
    private int _operations;
    private DateTimeOffset _lastCapacityCleanup = DateTimeOffset.MinValue;

    public bool TryBeginAttempt(
        string clientAddress,
        out AttemptReservation? reservation,
        out TimeSpan retryAfter)
    {
        var now = DateTimeOffset.UtcNow;
        lock (_gate)
        {
            _operations++;
            if (_operations % 128 == 0)
            {
                RemoveExpiredEntries(now);
            }

            if (!_attempts.TryGetValue(clientAddress, out var state))
            {
                if (_attempts.Count >= MaximumTrackedAddresses)
                {
                    if (now - _lastCapacityCleanup >= TimeSpan.FromSeconds(1))
                    {
                        RemoveExpiredEntries(now);
                        _lastCapacityCleanup = now;
                    }

                    if (_attempts.Count < MaximumTrackedAddresses)
                    {
                        state = new AttemptState();
                        _attempts.Add(clientAddress, state);
                    }
                    else
                    {
                        reservation = null;
                        retryAfter = CapacityRetry;
                        return false;
                    }
                }
                else
                {
                    state = new AttemptState();
                    _attempts.Add(clientAddress, state);
                }
            }

            RemoveExpiredFailures(state, now);
            if (state.Failures.Count + state.InFlight >= FailureLimit)
            {
                reservation = null;
                retryAfter = state.Failures.Count > 0
                    ? state.Failures.Peek() + Window - now
                    : TimeSpan.FromSeconds(1);
                if (retryAfter <= TimeSpan.Zero)
                {
                    retryAfter = TimeSpan.FromSeconds(1);
                }

                return false;
            }

            state.InFlight++;
            state.LastSeen = now;
            reservation = new AttemptReservation(this, clientAddress, state);
            retryAfter = TimeSpan.Zero;
            return true;
        }
    }

    private void Complete(string clientAddress, AttemptState state, bool succeeded)
    {
        var now = DateTimeOffset.UtcNow;
        lock (_gate)
        {
            if (!_attempts.TryGetValue(clientAddress, out var current) || !ReferenceEquals(current, state))
            {
                return;
            }

            if (state.InFlight > 0)
            {
                state.InFlight--;
            }

            state.LastSeen = now;
            if (succeeded)
            {
                state.Failures.Clear();
            }
            else
            {
                RemoveExpiredFailures(state, now);
                state.Failures.Enqueue(now);
            }
        }
    }

    private void RemoveExpiredEntries(DateTimeOffset now)
    {
        var expiredAddresses = _attempts
            .Where(pair => pair.Value.InFlight == 0 && pair.Value.LastSeen + Window <= now)
            .Select(pair => pair.Key)
            .ToArray();

        foreach (var address in expiredAddresses)
        {
            _attempts.Remove(address);
        }
    }

    private static void RemoveExpiredFailures(AttemptState state, DateTimeOffset now)
    {
        while (state.Failures.Count > 0 && state.Failures.Peek() + Window <= now)
        {
            state.Failures.Dequeue();
        }
    }

    internal sealed class AttemptState
    {
        public Queue<DateTimeOffset> Failures { get; } = new();
        public int InFlight { get; set; }
        public DateTimeOffset LastSeen { get; set; } = DateTimeOffset.UtcNow;
    }

    public sealed class AttemptReservation : IDisposable
    {
        private readonly LoginAttemptLimiter _owner;
        private readonly string _clientAddress;
        private readonly AttemptState _state;
        private int _completed;

        internal AttemptReservation(LoginAttemptLimiter owner, string clientAddress, AttemptState state)
        {
            _owner = owner;
            _clientAddress = clientAddress;
            _state = state;
        }

        public void Complete(bool succeeded)
        {
            if (Interlocked.Exchange(ref _completed, 1) == 0)
            {
                _owner.Complete(_clientAddress, _state, succeeded);
            }
        }

        public void Dispose() => Complete(succeeded: false);
    }
}
