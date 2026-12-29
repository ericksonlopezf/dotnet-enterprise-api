// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;

namespace EnterpriseApi.Application.Common.Interfaces;

/// <summary>
/// Defines operations for generating JSON Web Tokens (JWT) and refresh tokens for authentication and authorization.
/// </summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Generates a signed JWT access token for the specified user claims.
    /// </summary>
    /// <param name="userId">The unique identifier of the authenticated user.</param>
    /// <param name="email">The email address of the user.</param>
    /// <param name="roles">The collection of security roles assigned to the user.</param>
    /// <returns>The generated encoded JWT token string.</returns>
    string GenerateAccessToken(Guid userId, string email, IEnumerable<string> roles);

    /// <summary>
    /// Generates a cryptographically secure random refresh token.
    /// </summary>
    /// <returns>A cryptographically secure base64-encoded refresh token string.</returns>
    string GenerateRefreshToken();
}
