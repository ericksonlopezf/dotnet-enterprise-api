// Copyright © Erickson Lopez. MIT License.
using System;
using EricksonLopez.SharedKernel;

namespace EnterpriseApi.Domain.Products;

/// <summary>
/// Represents a domain event raised when a new product aggregate root is created.
/// </summary>
/// <param name="ProductId">The unique identifier of the newly created product.</param>
/// <param name="Name">The display name of the newly created product.</param>
/// <param name="Price">The retail unit price of the newly created product.</param>
public sealed record ProductCreatedEvent(
    Guid ProductId,
    string Name,
    decimal Price) : DomainEvent;
