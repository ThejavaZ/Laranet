using System.ComponentModel.DataAnnotations;

namespace {{RootNamespace}}.App.Http.Requests;

/// <summary>
/// Payload for creating a user.
/// </summary>
/// <remarks>
/// STUB — replace with the request shapes of your endpoints.
/// A request exists so the client cannot set fields the endpoint does not accept —
/// posting <c>Status</c>, <c>IsDeleted</c>, or the audit columns in the JSON changes
/// nothing here. There is no password on purpose: credentials are created through
/// <c>/api/Auth/register</c>, which is Identity's job, not this endpoint's.
/// </remarks>
public sealed record StoreUserRequest
{
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; init; } = string.Empty;
}
