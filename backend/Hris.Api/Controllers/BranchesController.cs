using Hris.Api.Auth;
using Hris.Api.Models;
using Hris.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Hris.Api.Controllers;

[ApiController]
[Route("api/branches")]
public class BranchesController : ControllerBase
{
    private readonly IBranchService _service;

    public BranchesController(IBranchService service) => _service = service;

    [HttpGet]
    [HasPermission(Permissions.BranchView)]
    public async Task<ActionResult<IReadOnlyList<BranchDto>>> List([FromQuery] Guid? companyId) =>
        Ok(await _service.ListAsync(companyId));

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.BranchView)]
    public async Task<ActionResult> Get(Guid id) =>
        this.ToActionResult(await _service.GetAsync(id));

    [HttpPost]
    [HasPermission(Permissions.BranchManage)]
    public async Task<ActionResult> Create([FromBody] CreateBranchDto dto) =>
        this.ToActionResult(await _service.CreateAsync(dto));

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.BranchManage)]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpdateBranchDto dto) =>
        this.ToActionResult(await _service.UpdateAsync(id, dto));

    [HttpDelete("{id:guid}")]
    [HasPermission(Permissions.BranchManage)]
    public async Task<ActionResult> Disable(Guid id) =>
        this.ToActionResult(await _service.DisableAsync(id));
}
