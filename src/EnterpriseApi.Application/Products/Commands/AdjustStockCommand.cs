// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.Mediator;
using EricksonLopez.Result;

namespace EnterpriseApi.Application.Products.Commands;

/// <summary>
/// Represents a command to adjust inventory levels for an existing product.
/// </summary>
/// <param name="ProductId">The unique identifier of the product whose stock is being adjusted.</param>
/// <param name="Quantity">The non-zero quantity delta to adjust (positive values add stock; negative values deduct stock).</param>
public sealed record AdjustStockCommand(Guid ProductId, int Quantity) : ICommand<Result>;
