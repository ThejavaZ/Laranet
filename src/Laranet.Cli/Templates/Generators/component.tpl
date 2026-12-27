@{
    var variant = ViewData["Variant"] as string ?? "default";
}
<section class="laranet-component" data-component="{{Name}}" data-variant="@variant">
    <h3>{{Name}}</h3>
    <p>STUB — replace this partial with reusable markup.</p>
</section>
