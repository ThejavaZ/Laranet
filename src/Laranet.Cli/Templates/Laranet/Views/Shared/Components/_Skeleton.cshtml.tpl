@model UiSkeleton
<span class="skeleton" style="width: @Model.Width; height: @Model.Height;"
      role="status" aria-label="@(Model.Label ?? "Loading")"></span>
