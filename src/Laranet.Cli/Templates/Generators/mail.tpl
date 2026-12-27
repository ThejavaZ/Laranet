using Laranet.Mail;

namespace {{Namespace}};

/// <summary>
/// STUB — customize the subject and bodies for your application.
/// </summary>
public sealed record {{Name}}(string To{{Parameters}}) : IMailable
{
    public string Subject => "{{Subject}}";

    public string TextBody => {{TextBody}};

    public string? HtmlBody => {{HtmlBody}};
{{ViewName}}
}
