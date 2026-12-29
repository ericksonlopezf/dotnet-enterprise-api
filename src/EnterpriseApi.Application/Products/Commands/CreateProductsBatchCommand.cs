// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

namespace EnterpriseApi.Application.Products.Commands;

/// <summary>
/// Represents a CQRS command to create and persist multiple products atomically in a single PostgreSQL <c>UNNEST</c> batch.
/// </summary>
/// <param name="Items">The ordered collection of product specifications to validate and insert (1 to 1,000 items).</param>
public sealed record CreateProductsBatchCommand(
    IReadOnlyList<CreateProductBatchItem> Items) : ICommand<Result<IReadOnlyList<Guid>>>;
