using {{Namespace}}.App.Http.Requests;
using FluentValidation;

namespace {{Namespace}}.App.Http.Validations;

/// <summary>
/// Rules for creating a role. Runs before the controller through the FluentValidation
/// action filter, so the service only ever sees a valid request.
/// </summary>
/// <remarks>
/// Uniqueness is deliberately not checked here: it is a database rule and checking it
/// in memory would race under concurrency. Identity enforces it.
/// </remarks>
public sealed class StoreRoleRequestValidator : AbstractValidator<StoreRoleRequest>
{
    public StoreRoleRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(100);
    }
}
