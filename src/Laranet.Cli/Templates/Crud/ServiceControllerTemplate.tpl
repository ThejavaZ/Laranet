{{Usings}}namespace {{Namespace}};

[ApiController]
[Route("api/{{Route}}")]
public sealed class {{Controller}}({{Service}} service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<{{Response}}>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await service.GetAllAsync(cancellationToken));
    }

    [HttpGet("{id:{{IdRoute}}}")]
    public async Task<ActionResult<{{Response}}>> GetById({{KeyType}} id, CancellationToken cancellationToken)
    {
        var {{EntityVariable}} = await service.GetByIdAsync(id, cancellationToken);

        if ({{EntityVariable}} is null)
        {
            return NotFound();
        }

        return Ok({{EntityVariable}});
    }

    [HttpPost]
    public async Task<ActionResult<{{Response}}>> Create({{Request}} request, CancellationToken cancellationToken)
    {
        var {{EntityVariable}} = await service.CreateAsync(request, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = {{EntityVariable}}.{{KeyName}} }, {{EntityVariable}});
    }

    [HttpPut("{id:{{IdRoute}}}")]
    public async Task<IActionResult> Update({{KeyType}} id, {{Request}} request, CancellationToken cancellationToken)
    {
        if (await service.UpdateAsync(id, request, cancellationToken))
        {
            return NoContent();
        }

        return NotFound();
    }

    [HttpDelete("{id:{{IdRoute}}}")]
    public async Task<IActionResult> Delete({{KeyType}} id, CancellationToken cancellationToken)
    {
        if (await service.DeleteAsync(id, cancellationToken))
        {
            return NoContent();
        }

        return NotFound();
    }
}
