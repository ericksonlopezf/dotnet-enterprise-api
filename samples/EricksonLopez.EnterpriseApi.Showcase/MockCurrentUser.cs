// Copyright © Erickson Lopez. MIT License.
using System;
using EnterpriseApi.Application.Common.Interfaces;

namespace EricksonLopez.EnterpriseApi.Showcase;

/// <summary>
/// Provides a configurable mock implementation of <see cref="ICurrentUser"/>
/// for simulating authenticated contexts in showcase demonstrations.
/// </summary>
public sealed class MockCurrentUser : ICurrentUser
{
    /// <inheritdoc/>
    public Guid? UserId { get; set; } = Guid.Parse("11111111-2222-3333-4444-555555555555");

    /// <inheritdoc/>
    public string? Email { get; set; } = "showcase.user@ericksonlopez.dev";

    /// <inheritdoc/>
    public bool IsAuthenticated { get; set; } = true;
}
