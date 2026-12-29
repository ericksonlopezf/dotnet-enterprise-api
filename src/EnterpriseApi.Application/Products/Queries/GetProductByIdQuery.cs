// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

namespace EnterpriseApi.Application.Products.Queries;

/// <summary>
/// Represents a query to retrieve a single product by its unique identifier.
/// </summary>
/// <param name="Id">The unique identifier of the product to retrieve.</param>
public sealed record GetProductByIdQuery(Guid Id) : IQuery<Result<ProductDto>>;
