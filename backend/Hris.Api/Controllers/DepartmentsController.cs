using Hris.Api.Auth;
using Hris.Api.Models;
using Hris.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Hris.Api.Controllers;

[ApiController]
[Route("api/departments")]
public class DepartmentsController : ControllerBase
{
    private readonly IDepartmentService _service;

    public DepartmentsController(IDepartmentService service) => _service = service;

    [HttpGet]
    [HasPermission(Permissions.DepartmentView)]
    public async Task<ActionResult<IReadOnlyList<DepartmentDto>>> List([FromQuery] Guid? branchId) =>
        Ok(await _service.ListAsync(branchId));

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.DepartmentView)]
    public async Task<ActionResult> Get(Guid id) =>
        this.ToActionResult(await _service.GetAsync(id));

    [HttpPost]
    [HasPermission(Permissions.DepartmentManage)]
    public async Task<ActionResult> Create([FromBody] CreateDepartmentDto dto) =>
        this.ToActionResult(await _service.CreateAsync(dto));

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.DepartmentManage)]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpdateDepartmentDto dto) =>
        this.ToActionResult(await _service.UpdateAsync(id, dto));

    [HttpDelete("{id:guid}")]
    [HasPermission(Permissions.DepartmentManage)]
    public async Task<ActionResult> Disable(Guid id) =>
        this.ToActionResult(await _service.DisableAsync(id));
}
