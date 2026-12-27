@{
    var status = TempData["Status"] as string;
    var error = TempData["Error"] as string;
}
@if (status is not null)
{
    <div class="toast-stack" role="status" aria-live="polite">
        <div class="toast toast-success" data-toast>@status</div>
    </div>
}
@if (error is not null)
{
    <div class="toast-stack" role="alert" aria-live="assertive">
        <div class="toast toast-error" data-toast>@error</div>
    </div>
}
