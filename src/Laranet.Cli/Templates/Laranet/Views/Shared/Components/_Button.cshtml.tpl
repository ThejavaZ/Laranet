@model UiButton
@{
    var css = $"btn btn-{Model.Variant}";
}
@if (Model.Href is not null)
{
    <a class="@css" href="@Model.Href">@Model.Label</a>
}
else
{
    <button class="@css" type="@(Model.Type ?? "button")"
            disabled="@(Model.Disabled ? "disabled" : null)">@Model.Label</button>
}
