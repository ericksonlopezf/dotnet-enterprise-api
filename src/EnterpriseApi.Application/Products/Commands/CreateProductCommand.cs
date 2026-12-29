// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

namespace EnterpriseApi.Application.Products.Commands;

/// <summary>
/// Represents a command to create and persist a new product entity.
/// </summary>
/// <param name="Name">The display name of the new product.</param>
/// <param name="Description">The textual description of the product.</param>
/// <param name="Price">The retail unit price, which must be strictly greater than zero.</param>
/// <param name="InitialStock">The initial available inventory quantity, which must be non-negative.</param>
public sealed record CreateProductCommand(
    string Name,
    string Description,
    decimal Price,
    int InitialStock) : ICommand<Result<Guid>>;
