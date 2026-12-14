using Hris.Api.Auth;
using Hris.Api.Models;
using Hris.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Hris.Api.Controllers;

[ApiController]
[Route("api/employees")]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _service;

    public EmployeesController(IEmployeeService service) => _service = service;

    [HttpGet]
    [HasPermission(Permissions.EmployeeView)]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> List() =>
        Ok(await _service.ListAsync());

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.EmployeeView)]
    public async Task<ActionResult> Get(Guid id) =>
        this.ToActionResult(await _service.GetAsync(id));

    [HttpGet("me")]
    [HasPermission(Permissions.EmployeeViewOwn)]
    public async Task<ActionResult> Me() =>
        this.ToActionResult(await _service.GetMineAsync());

    [HttpPut("me")]
    [HasPermission(Permissions.EmployeeUpdateOwn)]
    public async Task<ActionResult> UpdateMe([FromBody] UpdateOwnEmployeeDto dto) =>
        this.ToActionResult(await _service.UpdateMineAsync(dto));

    [HttpPost]
    [HasPermission(Permissions.EmployeeManage)]
    public async Task<ActionResult> Create([FromBody] CreateEmployeeDto dto) =>
        this.ToActionResult(await _service.CreateAsync(dto));

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.EmployeeManage)]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpdateEmployeeDto dto) =>
        this.ToActionResult(await _service.UpdateAsync(id, dto));

    [HttpDelete("{id:guid}")]
    [HasPermission(Permissions.EmployeeManage)]
    public async Task<ActionResult> Disable(Guid id) =>
        this.ToActionResult(await _service.DisableAsync(id));
}
