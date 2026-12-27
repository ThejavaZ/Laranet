using {{Namespace}}.App.Http.Requests;
using FluentValidation;

namespace {{Namespace}}.App.Http.Validations;

/// <summary>
/// Rules for creating a permission. Permission names are the authorization contract,
/// so they are kept short, lowercase, and dot-separated by convention.
/// </summary>
public sealed class StorePermissionRequestValidator : AbstractValidator<StorePermissionRequest>
{
    public StorePermissionRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(200)
            .Matches("^[a-z0-9]+([._-][a-z0-9]+)*$")
            .WithMessage("Use lowercase letters, digits, dots, dashes, or underscores, for example 'students.view'.");

        RuleFor(request => request.Description)
            .MaximumLength(500);
    }
}
