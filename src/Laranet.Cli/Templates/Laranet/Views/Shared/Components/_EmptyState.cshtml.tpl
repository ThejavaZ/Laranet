@model UiEmptyState
<div class="empty-state">
    <h3>@Model.Title</h3>
    <p>@Model.Message</p>
    @if (Model.ActionHref is not null && Model.ActionLabel is not null)
    {
        @await Html.PartialAsync("Components/_Button", new UiButton(Model.ActionLabel, Model.ActionHref, "primary"))
    }
</div>
