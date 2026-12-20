using {{RequestNamespace}};
using FluentValidation;

namespace {{Namespace}};

/// <summary>
/// STUB — replace with the rules your request needs. Runs before the controller
/// through the FluentValidation action filter.
/// </summary>
public sealed class {{Name}}RequestValidator : AbstractValidator<{{Name}}Request>
{
    public {{Name}}RequestValidator()
    {
{{Rules}}
    }
}
