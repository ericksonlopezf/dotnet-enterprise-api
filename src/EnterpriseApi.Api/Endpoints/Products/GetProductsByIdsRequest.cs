// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;

namespace EnterpriseApi.Api.Endpoints.Products;

/// <summary>
/// Represents an HTTP request payload for retrieving multiple products by identifier via vectorized PostgreSQL <c>UNNEST</c> lookup.
/// </summary>
/// <param name="Ids">The ordered list of product identifiers to query (1 to 1,000 identifiers).</param>
public sealed record GetProductsByIdsRequest(IReadOnlyList<Guid> Ids);
