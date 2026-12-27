@model UiTable
<div class="table-wrap">
    <table class="data-table">
        <thead>
            <tr>
                @foreach (var column in Model.Columns)
                {
                    <th scope="col">@column.Label</th>
                }
            </tr>
        </thead>
        <tbody>
            @foreach (var row in Model.Rows)
            {
                <tr>
                    @foreach (var column in Model.Columns)
                    {
                        <td data-label="@column.Label">
                            @(row.TryGetValue(column.Key, out var value) ? value : "—")
                        </td>
                    }
                </tr>
            }
        </tbody>
    </table>
</div>
