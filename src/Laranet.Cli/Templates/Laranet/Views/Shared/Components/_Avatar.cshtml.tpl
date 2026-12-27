@model UiAvatar
@{
    var initials = string.Concat(
        Model.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(part => part[0])).ToUpperInvariant();
}
<span class="avatar avatar-@Model.Size" title="@Model.Name">
    @if (!string.IsNullOrWhiteSpace(Model.ImageUrl))
    {
        <img src="@Model.ImageUrl" alt="@Model.Name" />
    }
    else
    {
        <span aria-hidden="true">@initials</span>
    }
    <span class="sr-only">@Model.Name</span>
</span>
