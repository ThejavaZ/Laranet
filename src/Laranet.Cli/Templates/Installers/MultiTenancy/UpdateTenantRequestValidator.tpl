using {{Namespace}}.App.Http.Requests;
using FluentValidation;

namespace {{Namespace}}.App.Http.Validations;

/// <summary>Validates tenant update payloads.</summary>
public sealed class UpdateTenantRequestValidator : AbstractValidator<UpdateTenantRequest>
{
    public UpdateTenantRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(request => request.Slug)
            .MaximumLength(100);
    }
}
