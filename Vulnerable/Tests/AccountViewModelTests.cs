using System.ComponentModel.DataAnnotations;
using MysteryBoxStore.Vulnerable.Models.ViewModels;

namespace MysteryBoxStore.Vulnerable.Tests;

public class AccountViewModelTests
{
    [Fact]
    public void Registration_rejects_missing_required_values()
    {
        var model = new RegisterViewModel();

        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            new List<ValidationResult>(),
            validateAllProperties: true);

        Assert.False(isValid);
    }

    [Fact]
    public void Registration_rejects_mismatched_password_confirmation()
    {
        var model = new RegisterViewModel
        {
            FullName = "Test User",
            Email = "test@example.com",
            Password = "demo-password",
            ConfirmPassword = "different-password"
        };

        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            new List<ValidationResult>(),
            validateAllProperties: true);

        Assert.False(isValid);
    }

    [Fact]
    public void Login_rejects_missing_credentials()
    {
        var model = new LoginViewModel();
        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            new List<ValidationResult>(),
            validateAllProperties: true);

        Assert.False(isValid);
    }
}
