// Copyright © Erickson Lopez. MIT License.
using System;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Result;
using EricksonLopez.Transaction;
using NSubstitute;
using Xunit;

namespace EnterpriseApi.Tests.Unit.Application;

public sealed class CreateProductHandlerTests
{
    private readonly IProductRepository _repository = Substitute.For<IProductRepository>();
    private readonly ITransactionManager _transactionManager = Substitute.For<ITransactionManager>();
    private readonly ITransaction _transaction = Substitute.For<ITransaction>();

    public CreateProductHandlerTests()
    {
        _transactionManager.BeginAsync(Arg.Any<TransactionOptions?>(), Arg.Any<CancellationToken>())
            .Returns(_transaction);
    }

    private CreateProductHandler CreateSut() => new(_repository, _transactionManager);

    [Fact]
    public async Task Handle_WithValidCommand_AddsProductAndReturnsId()
    {
        var command = new CreateProductCommand("Widget", "A widget", 9.99m, 50);

        var result = await CreateSut().Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
        await _repository.Received(1).AddAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
        await _transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithNegativePrice_ReturnsFailureWithoutCallingRepository()
    {
        var command = new CreateProductCommand("Widget", "Desc", -1m, 0);

        var result = await CreateSut().Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        await _repository.DidNotReceive().AddAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
        await _transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }
}

public sealed class UpdateProductHandlerTests
{
    private readonly IProductRepository _repository = Substitute.For<IProductRepository>();
    private readonly ITransactionManager _transactionManager = Substitute.For<ITransactionManager>();
    private readonly ITransaction _transaction = Substitute.For<ITransaction>();

    public UpdateProductHandlerTests()
    {
        _transactionManager.BeginAsync(Arg.Any<TransactionOptions?>(), Arg.Any<CancellationToken>())
            .Returns(_transaction);
    }

    [Fact]
    public async Task Handle_WhenProductNotFound_ReturnsNotFoundError()
    {
        _repository.FindAsync(Arg.Any<Guid>()).Returns((Product?)null);
        var handler = new UpdateProductHandler(_repository, _transactionManager);

        var result = await handler.Handle(
            new UpdateProductCommand(Guid.NewGuid(), "Updated", "New desc", 15m),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.NotFound");
    }

    [Fact]
    public async Task Handle_WhenProductExists_UpdatesAndSavesProduct()
    {
        var product = Product.Create("Original", "Desc", 10m, 0).Value;
        _repository.FindAsync(product.Id).Returns(product);
        var handler = new UpdateProductHandler(_repository, _transactionManager);

        var result = await handler.Handle(
            new UpdateProductCommand(product.Id, "Updated Name", "New desc", 20m),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        product.Name.Should().Be("Updated Name");
        await _repository.Received(1).UpdateAsync(product, Arg.Any<CancellationToken>());
        await _transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }
}

public sealed class AdjustStockHandlerTests
{
    private readonly IProductRepository _repository = Substitute.For<IProductRepository>();
    private readonly ITransactionManager _transactionManager = Substitute.For<ITransactionManager>();
    private readonly ITransaction _transaction = Substitute.For<ITransaction>();

    public AdjustStockHandlerTests()
    {
        _transactionManager.BeginAsync(Arg.Any<TransactionOptions?>(), Arg.Any<CancellationToken>())
            .Returns(_transaction);
    }

    private AdjustStockHandler CreateSut() => new(_repository, _transactionManager);

    [Fact]
    public async Task Handle_WithIntMinValueQuantity_ReturnsValidationFailureWithoutOverflow()
    {
        var product = Product.Create("Sensor", "Optical", 10m, 5).Value;
        _repository.FindAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        var result = await CreateSut().Handle(new AdjustStockCommand(product.Id, int.MinValue), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Product.InvalidQuantity");
        product.StockQuantity.Should().Be(5);
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
        await _transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithValidNegativeQuantity_DeductsStockAndCommits()
    {
        var product = Product.Create("Sensor", "Optical", 10m, 10).Value;
        _repository.FindAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        var result = await CreateSut().Handle(new AdjustStockCommand(product.Id, -4), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        product.StockQuantity.Should().Be(6);
        await _repository.Received(1).UpdateAsync(product, Arg.Any<CancellationToken>());
        await _transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }
}
