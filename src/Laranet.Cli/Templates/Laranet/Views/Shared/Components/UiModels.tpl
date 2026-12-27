namespace {{RootNamespace}}.Views.Shared.Components;

/// <summary>Small view models shared by the Razor UI components.</summary>
public sealed record UiButton(
    string Label,
    string? Href = null,
    string Variant = "primary",
    string? Type = null,
    bool Disabled = false);

public sealed record UiBadge(string Text, string Variant = "neutral");

public sealed record UiAlert(string Message, string Variant = "info");

public sealed record UiField(
    string Name,
    string Label,
    string Type = "text",
    string? Value = null,
    string? Placeholder = null,
    bool Required = false,
    bool IsInvalid = false,
    string? Error = null,
    string? Autocomplete = null);

public sealed record UiEmptyState(
    string Title,
    string Message,
    string? ActionHref = null,
    string? ActionLabel = null);

public sealed record UiDialog(
    string Id,
    string Title,
    string Message,
    string ConfirmLabel = "Confirm",
    string CancelLabel = "Cancel",
    string Variant = "primary");

public sealed record UiSkeleton(
    string Width = "100%",
    string Height = "1rem",
    string? Label = null);

public sealed record UiOverlay(
    string Id,
    bool Visible = false,
    string? Label = null);

public sealed record UiAvatar(
    string Name,
    string? ImageUrl = null,
    string Size = "md");

public sealed record UiStat(
    string Label,
    string Value,
    string? Detail = null,
    string Variant = "default");

public sealed record UiTableColumn(string Key, string Label);

public sealed record UiTable(
    IReadOnlyList<UiTableColumn> Columns,
    IReadOnlyList<IReadOnlyDictionary<string, string>> Rows);
