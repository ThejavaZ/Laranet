using System.ComponentModel.DataAnnotations;
{{CommonUsing}}using Laranet.EntityFrameworkCore.Conventions;

namespace {{Namespace}};

/// <summary>
/// Persisted object. The Laranet auditing and soft-delete conventions maintain the
/// timestamp and deletion flags when the entity implements their interfaces.
/// </summary>
public sealed class {{Name}}{{BaseClass}}
{
{{BaseProperties}}{{Properties}}
}
