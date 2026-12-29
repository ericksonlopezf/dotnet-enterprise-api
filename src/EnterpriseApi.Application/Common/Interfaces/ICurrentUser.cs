// Copyright © Erickson Lopez. MIT License.
using System;

namespace EnterpriseApi.Application.Common.Interfaces;

/// <summary>
/// Defines access to context information for the currently authenticated user.
/// </summary>
public interface ICurrentUser
{
    /// <summary>
    /// Gets the unique identifier of the current user, or <see langword="null"/> if not authenticated.
    /// </summary>
    Guid? UserId { get; }

    /// <summary>
    /// Gets the email address of the current user, or <see langword="null"/> if not available.
    /// </summary>
    string? Email { get; }

    /// <summary>
    /// Gets a value indicating whether the current request is associated with an authenticated user.
    /// </summary>
    bool IsAuthenticated { get; }
}
