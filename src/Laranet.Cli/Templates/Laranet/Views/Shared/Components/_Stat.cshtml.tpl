@model UiStat
<div class="stat stat-@Model.Variant">
    <span class="stat-label">@Model.Label</span>
    <strong class="stat-value">@Model.Value</strong>
    @if (!string.IsNullOrWhiteSpace(Model.Detail))
    {
        <span class="stat-detail">@Model.Detail</span>
    }
</div>
