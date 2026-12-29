// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Application.Products.Queries;
using EnterpriseApi.Domain.Products;
using EricksonLopez.Transaction;
using NSubstitute;
using Xunit;

namespace EnterpriseApi.Tests.Unit.Application;

public sealed class CreateProductsBatchHandlerTests
{
    private readonly IProductRepository _repository = Substitute.For<IProductRepository>();
    private readonly ITransactionManager _transactionManager = Substitute.For<ITransactionManager>();
    private readonly ITransaction _transaction = Substitute.For<ITransaction>();

    public CreateProductsBatchHandlerTests()
    {
        _transactionManager.BeginAsync(Arg.Any<TransactionOptions?>(), Arg.Any<CancellationToken>())
            .Returns(_transaction);
    }

    private CreateProductsBatchHandler CreateSut() => new(_repository, _transactionManager);

    [Fact]
    public async Task Handle_WithValidBatch_PersistsAtomicallyAndReturnsOrderedIds()
    {
        var command = new CreateProductsBatchCommand([
            new CreateProductBatchItem("Alpha Sensor", "Telemetry alpha", 19.99m, 10),
            new CreateProductBatchItem("Beta Sensor", "Telemetry beta", 29.99m, 25),
            new CreateProductBatchItem("Gamma Sensor", "Telemetry gamma", 39.99m, 0)
        ]);

        IReadOnlyList<Product>? capturedBatch = null;
        _repository.AddBatchAsync(
                Arg.Do<IReadOnlyList<Product>>(b => capturedBatch = b),
                Arg.Any<CancellationToken>())
            .Returns(3);

        var result = await CreateSut().Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(3);
        capturedBatch.Should().NotBeNull();
        capturedBatch!.Select(p => p.Id).Should().Equal(result.Value);
        capturedBatch.Select(p => p.Name).Should().Equal("Alpha Sensor", "Beta Sensor", "Gamma Sensor");
        await _repository.Received(1).AddBatchAsync(Arg.Any<IReadOnlyList<Product>>(), Arg.Any<CancellationToken>());
        await _transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithEmptyBatch_ReturnsValidationFailureWithoutStartingTransaction()
    {
        var command = new CreateProductsBatchCommand([]);

        var result = await CreateSut().Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.BatchEmpty");
        await _repository.DidNotReceive().AddBatchAsync(Arg.Any<IReadOnlyList<Product>>(), Arg.Any<CancellationToken>());
        await _transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenBatchExceedsMaxLimit_ReturnsBatchLimitExceededError()
    {
        var oversized = Enumerable.Range(0, CreateProductsBatchValidator.MaxBatchSize + 1)
            .Select(i => new CreateProductBatchItem($"Item {i}", "Desc", 10m, 1))
            .ToArray();

        var result = await CreateSut().Handle(new CreateProductsBatchCommand(oversized), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.BatchLimitExceeded");
        await _repository.DidNotReceive().AddBatchAsync(Arg.Any<IReadOnlyList<Product>>(), Arg.Any<CancellationToken>());
        await _transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenAnyItemViolatesDomainInvariant_RejectsEntireBatchBeforeOpeningTransaction()
    {
        var command = new CreateProductsBatchCommand([
            new CreateProductBatchItem("Valid Item", "Desc", 15m, 5),
            new CreateProductBatchItem("Invalid Price Item", "Desc", 0m, 5)
        ]);

        var result = await CreateSut().Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.InvalidPrice");
        await _transactionManager.DidNotReceive().BeginAsync(Arg.Any<TransactionOptions?>(), Arg.Any<CancellationToken>());
        await _repository.DidNotReceive().AddBatchAsync(Arg.Any<IReadOnlyList<Product>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Validate_EmptyOversizedNullAndInvalidChildItems_EnforcesAllRules()
    {
        var validator = new CreateProductsBatchValidator();

        validator.Validate(new CreateProductsBatchCommand([])).IsValid.Should().BeFalse();
        validator.Validate(new CreateProductsBatchCommand([null!])).IsValid.Should().BeFalse();

        var exactMax = Enumerable.Range(0, CreateProductsBatchValidator.MaxBatchSize)
            .Select(i => new CreateProductBatchItem($"Item {i}", "Desc", 10m, 1))
            .ToArray();
        validator.Validate(new CreateProductsBatchCommand(exactMax)).IsValid.Should().BeTrue();

        var oversized = Enumerable.Range(0, CreateProductsBatchValidator.MaxBatchSize + 1)
            .Select(i => new CreateProductBatchItem($"Item {i}", "Desc", 10m, 1))
            .ToArray();
        validator.Validate(new CreateProductsBatchCommand(oversized)).IsValid.Should().BeFalse();

        var invalidChild = new CreateProductsBatchCommand([
            new CreateProductBatchItem("", "", -1m, -5)
        ]);
        var childResult = validator.Validate(invalidChild);
        childResult.IsValid.Should().BeFalse();
        childResult.Errors.Should().HaveCountGreaterThanOrEqualTo(4);
    }
}

public sealed class GetProductsByIdsHandlerTests
{
    private readonly IProductRepository _repository = Substitute.For<IProductRepository>();

    private GetProductsByIdsHandler CreateSut() => new(_repository);

    [Fact]
    public async Task Handle_WithValidIds_ReturnsProjectedDtosInRepositoryOrder()
    {
        var p1 = Product.Create("First Requested", "Desc 1", 12.50m, 4).Value;
        var p2 = Product.Create("Second Requested", "Desc 2", 44.00m, 9).Value;
        IReadOnlyList<Guid> requestedIds = [p1.Id, p2.Id];
        _repository.FindManyByIdsAsync(requestedIds, Arg.Any<CancellationToken>())
            .Returns([p1, p2]);

        var result = await CreateSut().Handle(new GetProductsByIdsQuery(requestedIds), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(2);
        result.Value[0].Id.Should().Be(p1.Id);
        result.Value[0].Name.Should().Be("First Requested");
        result.Value[1].Id.Should().Be(p2.Id);
        result.Value[1].Price.Should().Be(44.00m);
    }

    [Fact]
    public async Task Handle_WithEmptyIds_ReturnsBatchEmptyValidationError()
    {
        var result = await CreateSut().Handle(new GetProductsByIdsQuery([]), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.BatchEmpty");
        await _repository.DidNotReceive().FindManyByIdsAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenIdsExceedMaxBatchSize_ReturnsBatchLimitExceededError()
    {
        var oversized = Enumerable.Range(0, CreateProductsBatchValidator.MaxBatchSize + 1)
            .Select(_ => Guid.NewGuid())
            .ToArray();

        var result = await CreateSut().Handle(new GetProductsByIdsQuery(oversized), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.BatchLimitExceeded");
        await _repository.DidNotReceive().FindManyByIdsAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Validate_EmptyExactMaxAndOversizedIdBatches_EnforcesBounds()
    {
        var validator = new GetProductsByIdsValidator();

        validator.Validate(new GetProductsByIdsQuery([])).IsValid.Should().BeFalse();

        var exactMax = Enumerable.Range(0, CreateProductsBatchValidator.MaxBatchSize)
            .Select(_ => Guid.NewGuid())
            .ToArray();
        validator.Validate(new GetProductsByIdsQuery(exactMax)).IsValid.Should().BeTrue();

        var oversized = Enumerable.Range(0, CreateProductsBatchValidator.MaxBatchSize + 1)
            .Select(_ => Guid.NewGuid())
            .ToArray();
        validator.Validate(new GetProductsByIdsQuery(oversized)).IsValid.Should().BeFalse();
    }
}
