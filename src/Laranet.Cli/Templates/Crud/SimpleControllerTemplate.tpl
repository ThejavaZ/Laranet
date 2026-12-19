{{Usings}}namespace {{Namespace}};

[ApiController]
[Route("api/{{Route}}")]
public sealed class {{Controller}}({{Context}} db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<{{Response}}>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await db.Set<{{Entity}}>()
            .AsNoTracking()
            .Select({{EntityVariable}} => new {{Response}}({{ResponseArguments}}))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("{id:{{IdRoute}}}")]
    public async Task<ActionResult<{{Response}}>> GetById({{KeyType}} id, CancellationToken cancellationToken)
    {
        var {{EntityVariable}} = await db.Set<{{Entity}}>()
            .AsNoTracking()
            .Where({{EntityVariable}} => {{EntityVariable}}.{{KeyName}} == id)
            .Select({{EntityVariable}} => new {{Response}}({{ResponseArguments}}))
            .SingleOrDefaultAsync(cancellationToken);

        if ({{EntityVariable}} is null)
        {
            return NotFound();
        }

        return Ok({{EntityVariable}});
    }

    [HttpPost]
    public async Task<ActionResult<{{Response}}>> Create({{Request}} request, CancellationToken cancellationToken)
    {
        var {{EntityVariable}} = new {{Entity}}
        {
{{Initializers}}
        };

        db.Set<{{Entity}}>().Add({{EntityVariable}});
        await db.SaveChangesAsync(cancellationToken);

        var response = new {{Response}}({{ResponseArguments}});

        return CreatedAtAction(nameof(GetById), new { id = {{EntityVariable}}.{{KeyName}} }, response);
    }

    [HttpPut("{id:{{IdRoute}}}")]
    public async Task<IActionResult> Update({{KeyType}} id, {{Request}} request, CancellationToken cancellationToken)
    {
        var {{EntityVariable}} = await db.Set<{{Entity}}>()
            .SingleOrDefaultAsync({{EntityVariable}} => {{EntityVariable}}.{{KeyName}} == id, cancellationToken);

        if ({{EntityVariable}} is null)
        {
            return NotFound();
        }

{{Assignments}}
        await db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:{{IdRoute}}}")]
    public async Task<IActionResult> Delete({{KeyType}} id, CancellationToken cancellationToken)
    {
        var {{EntityVariable}} = await db.Set<{{Entity}}>()
            .SingleOrDefaultAsync({{EntityVariable}} => {{EntityVariable}}.{{KeyName}} == id, cancellationToken);

        if ({{EntityVariable}} is null)
        {
            return NotFound();
        }

        {{DeleteOperation}}
        await db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }
}
