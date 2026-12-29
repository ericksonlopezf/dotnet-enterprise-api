// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

namespace EnterpriseApi.Application.Products.Commands;

/// <summary>
/// Represents a command to update details of an existing product.
/// </summary>
/// <param name="Id">The unique identifier of the product to update.</param>
/// <param name="Name">The updated display name for the product.</param>
/// <param name="Description">The updated textual description for the product.</param>
/// <param name="Price">The updated unit price for the product.</param>
public sealed record UpdateProductCommand(
    Guid Id,
    string Name,
    string Description,
    decimal Price) : ICommand<Result>;
