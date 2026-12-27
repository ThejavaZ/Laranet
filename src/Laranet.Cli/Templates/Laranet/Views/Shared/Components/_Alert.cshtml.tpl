@model UiAlert
<div class="alert alert-@Model.Variant" role="@(Model.Variant == "error" ? "alert" : "status")">
    <span>@Model.Message</span>
    <button type="button" class="alert-dismiss" data-dismiss-alert aria-label="Dismiss">&times;</button>
</div>
