@if (ViewData.ModelState.ErrorCount > 0)
{
    var message = string.Join(
        " ",
        ViewData.ModelState.Values
            .SelectMany(entry => entry.Errors)
            .Select(error => error.ErrorMessage));

    @await Html.PartialAsync("Components/_Alert", new UiAlert(message, "error"))
}
@if (TempData["Status"] is string status)
{
    @await Html.PartialAsync("Components/_Alert", new UiAlert(status, "success"))
}
