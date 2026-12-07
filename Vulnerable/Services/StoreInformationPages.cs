namespace MysteryBoxStore.Vulnerable.Services;

public sealed record StoreInformationPage(string Title, string Intro, IReadOnlyList<string> Paragraphs);

public static class StoreInformationPages
{
    private static readonly IReadOnlyDictionary<string, StoreInformationPage> Pages =
        new Dictionary<string, StoreInformationPage>(StringComparer.OrdinalIgnoreCase)
        {
            ["buying-guide"] = new(
                "Hướng dẫn mua hàng",
                "Cách trải nghiệm cửa hàng MysteryBoxStore trong môi trường thực hành.",
                new[]
                {
                    "Duyệt danh mục, chọn sản phẩm và xem thông tin chi tiết trước khi thêm vào giỏ hàng.",
                    "Các chức năng đặt hàng chỉ phục vụ minh họa. Không có thanh toán hoặc giao dịch thương mại thật."
                }),
            ["returns"] = new(
                "Chính sách đổi trả",
                "Website này là ứng dụng mô phỏng, không xử lý việc giao hoặc nhận sản phẩm thật.",
                new[]
                {
                    "Đơn hàng được tạo chỉ để minh họa luồng nghiệp vụ và không thể dùng làm yêu cầu đổi trả thực tế.",
                    "Chỉ sử dụng dữ liệu giả trong môi trường localhost."
                }),
            ["shipping"] = new(
                "Vận chuyển & Giao hàng",
                "Cửa hàng không tích hợp hãng vận chuyển hoặc dịch vụ giao hàng.",
                new[]
                {
                    "Địa chỉ nhận hàng chỉ được dùng trong dữ liệu thử nghiệm của đơn hàng minh họa.",
                    "Không nhập địa chỉ nhà hoặc thông tin cá nhân thật."
                }),
            ["payment"] = new(
                "Thanh toán",
                "Checkout không kết nối cổng thanh toán và không thu tiền.",
                new[]
                {
                    "Đơn hàng được tạo nhằm minh họa quy trình cửa hàng; trạng thái đơn không đại diện cho giao dịch thật.",
                    "Không nhập thông tin thẻ hoặc thông tin thanh toán thật."
                }),
            ["terms"] = new(
                "Điều khoản sử dụng",
                "MysteryBoxStore.Vulnerable chỉ dành cho thực hành an toàn thông tin có kiểm soát.",
                new[]
                {
                    "Chạy ứng dụng trên localhost với dữ liệu giả; không triển khai công khai hoặc cho phép truy cập từ Internet.",
                    "Không sử dụng tài khoản, mật khẩu hoặc dữ liệu cá nhân thật."
                }),
            ["cookie-policy"] = new(
                "Chính sách cookie",
                "Ứng dụng dùng cookie xác thực để minh họa luồng đăng nhập của phiên bản Vulnerable.",
                new[]
                {
                    "Cookie và cấu hình hiện tại chỉ dành cho môi trường lab localhost, không phù hợp cho dịch vụ công khai.",
                    "Không đăng nhập bằng tài khoản hoặc mật khẩu được dùng trên hệ thống khác."
                }),
            ["data-policy"] = new(
                "Bảo mật dữ liệu",
                "Chỉ dùng dữ liệu giả khi thực hành với phiên bản này.",
                new[]
                {
                    "Database cửa hàng có thể lưu hồ sơ, giỏ hàng, đơn hàng và nhật ký đăng nhập thử nghiệm.",
                    "Không đưa dữ liệu thật vào ứng dụng; không kết nối tới hệ thống ngoài phạm vi lab."
                })
        };

    public static bool TryGet(string? slug, out StoreInformationPage? page)
    {
        if (!string.IsNullOrWhiteSpace(slug) && Pages.TryGetValue(slug, out var found))
        {
            page = found;
            return true;
        }

        page = null;
        return false;
    }
}
