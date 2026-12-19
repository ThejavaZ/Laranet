using {{RootNamespace}}.App.Http.Requests;
using FluentValidation;

namespace {{RootNamespace}}.App.Http.Validations;

/// <summary>
/// Rules for creating a user. Runs before the controller through the FluentValidation
/// action filter, so the service only ever sees a valid request.
/// </summary>
/// <remarks>
/// STUB — replace with the rules of your requests.
/// Uniqueness of the email is deliberately not checked here: it is a database rule and
/// checking it in memory would race under concurrency. Identity enforces it.
/// </remarks>
public sealed class StoreUserRequestValidator : AbstractValidator<StoreUserRequest>
{
    public StoreUserRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(request => request.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(255);
    }
}
