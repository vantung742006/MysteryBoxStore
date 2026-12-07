namespace MysteryBoxStore.Vulnerable.Tests;

public class StoreInformationPagesTests
{
    [Theory]
    [InlineData("buying-guide", "Hướng dẫn mua hàng")]
    [InlineData("returns", "Chính sách đổi trả")]
    [InlineData("shipping", "Vận chuyển & Giao hàng")]
    [InlineData("payment", "Thanh toán")]
    [InlineData("terms", "Điều khoản sử dụng")]
    [InlineData("cookie-policy", "Chính sách cookie")]
    [InlineData("data-policy", "Bảo mật dữ liệu")]
    public void Returns_content_for_each_footer_destination(string slug, string expectedTitle)
    {
        var found = MysteryBoxStore.Vulnerable.Services.StoreInformationPages.TryGet(slug, out var page);

        Assert.True(found);
        Assert.Equal(expectedTitle, page!.Title);
        Assert.NotEmpty(page.Paragraphs);
    }

    [Fact]
    public void Does_not_resolve_unknown_information_page()
    {
        var found = MysteryBoxStore.Vulnerable.Services.StoreInformationPages.TryGet("not-a-page", out var page);

        Assert.False(found);
        Assert.Null(page);
    }
}
