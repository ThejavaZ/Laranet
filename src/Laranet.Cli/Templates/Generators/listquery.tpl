{{Usings}}
namespace {{Namespace}};

/// <summary>
/// Paging, search, and filters for the {{Entity}} listing. Bound natively with
/// <c>[FromQuery]</c>: the model binder maps query-string parameters onto these
/// properties case-insensitively.
/// </summary>
/// <remarks>
/// STUB — replace with the filters your listing actually needs. Invalid page numbers
/// are rejected by <c>[ApiController]</c> validation before the action runs.
/// </remarks>
public class {{Name}}{{Inheritance}}
{
{{Body}}
}
