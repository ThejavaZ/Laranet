@model UiField
@{
    var errorId = $"{Model.Name}-error";
}
<div class="form-field">
    <label class="form-label" for="@Model.Name">
        @Model.Label
        @if (Model.Required)
        {
            <span class="required" aria-hidden="true">*</span>
        }
    </label>
    <div class="@(Model.Type == "password" ? "password-wrap" : null)">
        <input class="form-input"
               id="@Model.Name"
               name="@Model.Name"
               type="@Model.Type"
               value="@Model.Value"
               placeholder="@Model.Placeholder"
               autocomplete="@Model.Autocomplete"
               required="@Model.Required"
               aria-invalid="@(Model.IsInvalid ? "true" : null)"
               aria-describedby="@(Model.IsInvalid ? errorId : null)" />
        @if (Model.Type == "password")
        {
            <button type="button" class="password-toggle"
                    data-password-toggle="@Model.Name"
                    aria-pressed="false">Show</button>
        }
    </div>
    @if (Model.IsInvalid && !string.IsNullOrEmpty(Model.Error))
    {
        <p class="form-error" id="@errorId">@Model.Error</p>
    }
</div>
