@model IReadOnlyList<SecurityController.LoginRow>
@{
    ViewData["Title"] = "External logins";
    ViewData["ActiveNav"] = "logins";
}
<div class="card-header">
    <h1>External logins</h1>
    @await Html.PartialAsync("Components/_Badge", new UiBadge("Read only", "neutral"))
</div>
<p>External login registrations are visible for audit. Provider keys are partially masked.</p>
<div class="table-wrap">
    <table class="data-table">
        <thead><tr><th>User</th><th>Provider</th><th>Display name</th><th>Provider key</th></tr></thead>
        <tbody>
            @foreach (var login in Model)
            {
                <tr>
                    <td data-label="User"><code>@login.UserId</code></td>
                    <td data-label="Provider">@login.LoginProvider</td>
                    <td data-label="Display name">@(login.ProviderDisplayName ?? "—")</td>
                    <td data-label="Provider key"><code>@login.ProviderKey</code></td>
                </tr>
            }
        </tbody>
    </table>
</div>
