// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using EnterpriseApi.Api.Endpoints.Products;
using EnterpriseApi.Application.Products.Commands;
using EnterpriseApi.Application.Products.Queries;

namespace EricksonLopez.EnterpriseApi.Showcase.Support;

/// <summary>
/// Source-generated <see cref="JsonSerializerContext"/> enabling Native AOT and trim-safe
/// serialization for all showcase command, request, and response DTO contracts.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = false)]
[JsonSerializable(typeof(ProductDto))]
[JsonSerializable(typeof(List<ProductDto>))]
[JsonSerializable(typeof(IReadOnlyList<ProductDto>))]
[JsonSerializable(typeof(IReadOnlyList<Guid>))]
[JsonSerializable(typeof(CreateProductCommand))]
[JsonSerializable(typeof(CreateProductBatchItem))]
[JsonSerializable(typeof(CreateProductsBatchCommand))]
[JsonSerializable(typeof(GetProductsByIdsQuery))]
[JsonSerializable(typeof(GetProductsByIdsRequest))]
[JsonSerializable(typeof(UpdateProductCommand))]
[JsonSerializable(typeof(AdjustStockCommand))]
[JsonSerializable(typeof(UpdateProductRequest))]
[JsonSerializable(typeof(AdjustStockRequest))]
public partial class ShowcaseJsonContext : JsonSerializerContext;
