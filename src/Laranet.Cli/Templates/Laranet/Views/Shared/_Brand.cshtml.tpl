@{
    var subtitle = ViewData["BrandSubtitle"] as string;
}
<span class="brand">
    <img src="/img/laranet-app-icon.png" alt="" width="34" height="34" />
    <span>
        Laranet
        @if (!string.IsNullOrEmpty(subtitle))
        {
            <small>@subtitle</small>
        }
    </span>
</span>
