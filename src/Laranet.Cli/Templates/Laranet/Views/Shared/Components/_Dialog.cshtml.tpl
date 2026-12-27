@model UiDialog
<dialog id="@Model.Id" class="dialog" aria-labelledby="@Model.Id-title">
    <div class="dialog-card" role="document">
        <div class="card-header">
            <h2 id="@Model.Id-title">@Model.Title</h2>
            <button type="button" class="dialog-close btn btn-ghost btn-sm"
                    data-dialog-close="@Model.Id" aria-label="Close">&times;</button>
        </div>
        <p>@Model.Message</p>
        <div class="btn-row dialog-actions">
            <button type="button" class="btn btn-outline" data-dialog-close="@Model.Id">
                @Model.CancelLabel
            </button>
            <button type="button" class="btn btn-@Model.Variant" data-dialog-confirm="@Model.Id">
                @Model.ConfirmLabel
            </button>
        </div>
    </div>
</dialog>
