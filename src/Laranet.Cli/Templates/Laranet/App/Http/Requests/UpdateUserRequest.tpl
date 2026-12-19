using System.ComponentModel.DataAnnotations;

namespace {{RootNamespace}}.App.Http.Requests;

/// <summary>
/// Payload for updating a user. The password is absent on purpose: changing it is a
/// dedicated operation, not a side effect of editing a profile.
/// </summary>
/// <remarks>STUB — replace with the request shapes of your endpoints.</remarks>
public sealed record UpdateUserRequest
{
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; init; } = string.Empty;

    public bool Status { get; init; } = true;
}
