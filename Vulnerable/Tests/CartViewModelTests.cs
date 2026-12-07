using System.ComponentModel.DataAnnotations;
using MysteryBoxStore.Vulnerable.Models.ViewModels;

namespace MysteryBoxStore.Vulnerable.Tests;

public class CartViewModelTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(99, true)]
    [InlineData(100, false)]
    public void Add_cart_quantity_is_limited_to_one_through_ninety_nine(int quantity, bool expectedValid)
    {
        var model = new AddCartItemViewModel
        {
            ProductId = 1,
            Quantity = quantity
        };

        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            new List<ValidationResult>(),
            validateAllProperties: true);

        Assert.Equal(expectedValid, isValid);
    }
}
