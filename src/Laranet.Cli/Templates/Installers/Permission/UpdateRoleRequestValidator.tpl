using {{Namespace}}.App.Http.Requests;
using FluentValidation;

namespace {{Namespace}}.App.Http.Validations;

/// <summary>Rules for renaming a role.</summary>
public sealed class UpdateRoleRequestValidator : AbstractValidator<UpdateRoleRequest>
{
    public UpdateRoleRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(100);
    }
}
