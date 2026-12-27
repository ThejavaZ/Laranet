using {{Namespace}}.App.Http.Requests;
using FluentValidation;

namespace {{Namespace}}.App.Http.Validations;

/// <summary>Rules for editing a permission.</summary>
public sealed class UpdatePermissionRequestValidator : AbstractValidator<UpdatePermissionRequest>
{
    public UpdatePermissionRequestValidator()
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
