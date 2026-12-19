using {{RootNamespace}}.App.Http.Requests;
using FluentValidation;

namespace {{RootNamespace}}.App.Http.Validations;

/// <summary>
/// Rules for updating a user. Mirrors <see cref="StoreUserRequestValidator"/> except
/// for the password, which this request does not carry.
/// </summary>
/// <remarks>STUB — replace with the rules of your requests.</remarks>
public sealed class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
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
