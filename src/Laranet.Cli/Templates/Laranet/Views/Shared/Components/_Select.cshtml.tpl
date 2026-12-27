@model UiField
<div class="form-field">
    <label class="form-label" for="@Model.Name">
        @Model.Label
        @if (Model.Required)
        {
            <span class="required" aria-hidden="true">*</span>
        }
    </label>
    <select class="form-input" id="@Model.Name" name="@Model.Name"
            required="@Model.Required" aria-invalid="@(Model.IsInvalid ? "true" : null)">
        <option value="">Select an option</option>
    </select>
    @if (Model.IsInvalid && !string.IsNullOrWhiteSpace(Model.Error))
    {
        <p class="form-error">@Model.Error</p>
    }
</div>
