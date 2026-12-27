@model UiOverlay
<div id="@Model.Id" class="ui-overlay @(Model.Visible ? "is-visible" : null)"
     data-overlay aria-hidden="@(!Model.Visible)">
    <div class="overlay-content" role="status" aria-live="polite">
        <span class="spinner" aria-hidden="true"></span>
        <span>@(Model.Label ?? "Loading…")</span>
    </div>
</div>
