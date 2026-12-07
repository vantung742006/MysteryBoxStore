using System.ComponentModel.DataAnnotations;
using System.Reflection;
using MysteryBoxStore.Vulnerable.Models.ViewModels;

namespace MysteryBoxStore.Vulnerable.Tests;

public class ProfileViewModelTests
{
    [Fact]
    public void Profile_rejects_missing_required_values()
    {
        var modelType = typeof(RegisterViewModel).Assembly
            .GetType("MysteryBoxStore.Vulnerable.Models.ViewModels.ProfileViewModel");

        Assert.NotNull(modelType);
        var model = Activator.CreateInstance(modelType)!;
        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            new List<ValidationResult>(),
            validateAllProperties: true);

        Assert.False(isValid);
    }

    [Theory]
    [InlineData("FullName", 101)]
    [InlineData("Email", 201)]
    [InlineData("Phone", 21)]
    [InlineData("Address", 501)]
    public void Profile_rejects_values_exceeding_existing_column_limits(string propertyName, int length)
    {
        var model = CreateProfileModel();
        SetProperty(model, propertyName, new string('x', length));

        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            new List<ValidationResult>(),
            validateAllProperties: true);

        Assert.False(isValid);
    }

    private static object CreateProfileModel()
    {
        var modelType = typeof(RegisterViewModel).Assembly
            .GetType("MysteryBoxStore.Vulnerable.Models.ViewModels.ProfileViewModel");

        Assert.NotNull(modelType);
        var model = Activator.CreateInstance(modelType)!;
        SetProperty(model, "FullName", "Test User");
        SetProperty(model, "Email", "test@example.com");
        SetProperty(model, "Phone", "0123456789");
        SetProperty(model, "Address", "123 Example Street");
        return model;
    }

    private static void SetProperty(object model, string propertyName, string value)
    {
        var property = model.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);

        Assert.NotNull(property);
        property.SetValue(model, value);
    }
}
