// Copyright © Erickson Lopez. MIT License.
using System;
using System.Security.Claims;
using EnterpriseApi.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace EnterpriseApi.Api.Extensions;

/// <summary>
/// Resolves current authenticated user context from the active <see cref="HttpContext"/>.
/// </summary>
/// <param name="accessor">The HTTP context accessor.</param>
internal sealed class HttpContextCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private readonly ClaimsPrincipal? _user = accessor.HttpContext?.User;

    /// <inheritdoc/>
    public Guid? UserId => _user?.FindFirst(ClaimTypes.NameIdentifier) is { } claim
        ? Guid.TryParse(claim.Value, out var id) ? id : null
        : null;

    /// <inheritdoc/>
    public string? Email => _user?.FindFirst(ClaimTypes.Email)?.Value;

    /// <inheritdoc/>
    public bool IsAuthenticated => _user?.Identity?.IsAuthenticated is true;
}
