@model IReadOnlyList<SecurityController.TokenRow>
@{
    ViewData["Title"] = "Authentication tokens";
    ViewData["ActiveNav"] = "tokens";
}
<div class="card-header">
    <h1>Authentication tokens</h1>
    @await Html.PartialAsync("Components/_Badge", new UiBadge("Read only", "neutral"))
</div>
<p>Token metadata is visible for audit. Token values are never exposed or editable.</p>
<div class="table-wrap">
    <table class="data-table">
        <thead><tr><th>User</th><th>Provider</th><th>Name</th><th>Value</th></tr></thead>
        <tbody>
            @foreach (var token in Model)
            {
                <tr>
                    <td data-label="User"><code>@token.UserId</code></td>
                    <td data-label="Provider">@token.LoginProvider</td>
                    <td data-label="Name">@token.Name</td>
                    <td data-label="Value"><code>***</code></td>
                </tr>
            }
        </tbody>
    </table>
</div>
