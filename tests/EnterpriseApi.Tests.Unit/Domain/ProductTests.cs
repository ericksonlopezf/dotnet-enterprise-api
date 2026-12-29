// Copyright © Erickson Lopez. MIT License.
using AwesomeAssertions;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Result;
using Xunit;

namespace EnterpriseApi.Tests.Unit.Domain;

public sealed class ProductTests
{
    [Fact]
    public void Create_WithValidData_ShouldSucceed()
    {
        var result = Product.Create("Widget Pro", "A professional widget", 29.99m, 100);

        result.IsSuccess.Should().BeTrue();
        result.Value.Name.Should().Be("Widget Pro");
        result.Value.Price.Should().Be(29.99m);
        result.Value.StockQuantity.Should().Be(100);
        result.Value.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Create_ShouldRaiseDomainEvent()
    {
        var result = Product.Create("Widget", "Description", 10m, 5);

        var events = result.Value.DrainDomainEvents();
        events.Should().HaveCount(1);
        events[0].Should().BeOfType<ProductCreatedEvent>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null!)]
    public void Create_WithEmptyName_ShouldFail(string? name)
    {
        var result = Product.Create(name!, "Description", 10m, 0);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.NameRequired");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-99.99)]
    public void Create_WithNonPositivePrice_ShouldFail(decimal price)
    {
        var result = Product.Create("Widget", "Description", price, 0);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.InvalidPrice");
    }

    [Fact]
    public void RemoveStock_BeyondAvailable_ShouldFail()
    {
        var product = Product.Create("Widget", "Desc", 10m, 5).Value;

        var result = product.RemoveStock(10);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.InsufficientStock");
        product.StockQuantity.Should().Be(5); // Unchanged
    }

    [Fact]
    public void AddStock_ShouldIncreaseQuantity()
    {
        var product = Product.Create("Widget", "Desc", 10m, 10).Value;

        var result = product.AddStock(5);

        result.IsSuccess.Should().BeTrue();
        product.StockQuantity.Should().Be(15);
    }

    [Fact]
    public void UpdateDetails_ShouldUpdateAndSetTimestamp()
    {
        var product = Product.Create("Widget", "Desc", 10m, 0).Value;

        var result = product.UpdateDetails("Updated Widget", "New description", 25m);

        result.IsSuccess.Should().BeTrue();
        product.Name.Should().Be("Updated Widget");
        product.Price.Should().Be(25m);
        product.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public void Deactivate_ShouldSetIsActiveFalse()
    {
        var product = Product.Create("Widget", "Desc", 10m, 0).Value;

        product.Deactivate();

        product.IsActive.Should().BeFalse();
    }
}

