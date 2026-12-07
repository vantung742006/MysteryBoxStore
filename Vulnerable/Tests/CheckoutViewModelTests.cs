using System.ComponentModel.DataAnnotations;
using System.Reflection;
using MysteryBoxStore.Vulnerable.Models.ViewModels;

namespace MysteryBoxStore.Vulnerable.Tests;

public class CheckoutViewModelTests
{
    [Fact]
    public void Checkout_rejects_missing_recipient_details()
    {
        var model = new CheckoutViewModel();

        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            new List<ValidationResult>(),
            validateAllProperties: true);

        Assert.False(isValid);
    }

    [Theory]
    [InlineData("RecipientName", 101)]
    [InlineData("RecipientPhone", 21)]
    [InlineData("RecipientAddress", 501)]
    [InlineData("Notes", 1001)]
    public void Checkout_rejects_values_exceeding_existing_column_limits(string propertyName, int length)
    {
        var model = CreateCheckoutModel();
        SetProperty(model, propertyName, new string('x', length));

        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            new List<ValidationResult>(),
            validateAllProperties: true);

        Assert.False(isValid);
    }

    private static object CreateCheckoutModel()
    {
        return new CheckoutViewModel
        {
            RecipientName = "Test User",
            RecipientPhone = "0123456789",
            RecipientAddress = "123 Example Street"
        };
    }

    private static void SetProperty(object model, string propertyName, string value)
    {
        var property = model.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);

        Assert.NotNull(property);
        property.SetValue(model, value);
    }
}
