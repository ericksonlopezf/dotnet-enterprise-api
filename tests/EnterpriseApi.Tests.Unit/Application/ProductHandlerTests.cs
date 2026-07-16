using AwesomeAssertions;
using EnterpriseApi.Application.Common.Interfaces;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Domain.Products;
using NSubstitute;

namespace EnterpriseApi.Tests.Unit.Application;

public sealed class CreateProductHandlerTests
{
    private readonly IProductRepository _repository = Substitute.For<IProductRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private CreateProductHandler CreateSut() => new(_repository, _unitOfWork);

    [Fact]
    public async Task Handle_WithValidCommand_ShouldAddProductAndReturnId()
    {
        var command = new CreateProductCommand("Widget", "A widget", 9.99m, 50);

        var result = await CreateSut().Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
        await _repository.Received(1).AddAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithNegativePrice_ShouldReturnFailure_WithoutCallingRepository()
    {
        var command = new CreateProductCommand("Widget", "Desc", -1m, 0);

        var result = await CreateSut().Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        await _repository.DidNotReceive().AddAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}

public sealed class UpdateProductHandlerTests
{
    private readonly IProductRepository _repository = Substitute.For<IProductRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    [Fact]
    public async Task Handle_WhenProductNotFound_ShouldReturnNotFoundError()
    {
        _repository.FindAsync(Arg.Any<Guid>()).Returns((Product?)null);
        var handler = new UpdateProductHandler(_repository, _unitOfWork);

        var result = await handler.Handle(
            new UpdateProductCommand(Guid.NewGuid(), "Updated", "New desc", 15m),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.NotFound");
    }

    [Fact]
    public async Task Handle_WhenProductExists_ShouldUpdateAndSave()
    {
        var product = Product.Create("Original", "Desc", 10m, 0).Value;
        _repository.FindAsync(product.Id).Returns(product);
        var handler = new UpdateProductHandler(_repository, _unitOfWork);

        var result = await handler.Handle(
            new UpdateProductCommand(product.Id, "Updated Name", "New desc", 20m),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        product.Name.Should().Be("Updated Name");
        await _repository.Received(1).UpdateAsync(product, Arg.Any<CancellationToken>());
    }
}
