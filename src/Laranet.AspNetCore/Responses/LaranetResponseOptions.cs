using Microsoft.AspNetCore.Http;

namespace Laranet.AspNetCore.Responses;

/// <summary>Options for the optional standardized response integration.</summary>
public sealed class LaranetResponseOptions
{
    /// <summary>
    /// Maps ASP.NET Core automatic `ValidationProblemDetails` 400 responses to
    /// <see cref="LaranetResponse.Validation"/> envelopes. Defaults to
    /// <see langword="false"/> so native 400 responses are preserved.
    /// </summary>
    public bool MapValidationErrors { get; set; }

    /// <summary>
    /// HTTP status code used when <see cref="MapValidationErrors"/> is enabled.
    /// Defaults to 422.
    /// </summary>
    public int ValidationStatusCode { get; set; } = StatusCodes.Status422UnprocessableEntity;
}
