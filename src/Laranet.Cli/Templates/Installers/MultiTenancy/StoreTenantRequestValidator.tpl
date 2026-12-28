using {{Namespace}}.App.Http.Requests;
using FluentValidation;

namespace {{Namespace}}.App.Http.Validations;

/// <summary>Validates tenant creation payloads.</summary>
public sealed class StoreTenantRequestValidator : AbstractValidator<StoreTenantRequest>
{
    public StoreTenantRequestValidator()
    {
        RuleFor(request => request.Id)
            .NotEmpty()
            .MaximumLength(100)
            .Matches("^[A-Za-z0-9_-]+$")
            .WithMessage("Use letters, digits, '-' or '_' for the tenant identifier.");

        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(request => request.Slug)
            .MaximumLength(100);
    }
}
