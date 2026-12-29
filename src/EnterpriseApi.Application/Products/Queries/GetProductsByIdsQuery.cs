// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

namespace EnterpriseApi.Application.Products.Queries;

/// <summary>
/// Represents a CQRS query to retrieve multiple products by identifier in a single vectorized PostgreSQL <c>UNNEST</c> lookup.
/// </summary>
/// <param name="Ids">The ordered collection of product identifiers to retrieve (1 to 1,000 identifiers).</param>
public sealed record GetProductsByIdsQuery(
    IReadOnlyList<Guid> Ids) : IQuery<Result<IReadOnlyList<ProductDto>>>;
