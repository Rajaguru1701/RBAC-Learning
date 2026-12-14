using Hris.Api.Auth;
using Hris.Api.Models;
using Hris.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Hris.Api.Controllers;

[ApiController]
[Route("api/companies")]
public class CompaniesController : ControllerBase
{
    private readonly ICompanyService _service;

    public CompaniesController(ICompanyService service) => _service = service;

    [HttpGet]
    [HasPermission(Permissions.CompanyView)]
    public async Task<ActionResult<IReadOnlyList<CompanyDto>>> List() =>
        Ok(await _service.ListAsync());

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.CompanyView)]
    public async Task<ActionResult> Get(Guid id) =>
        this.ToActionResult(await _service.GetAsync(id));

    [HttpPost]
    [HasPermission(Permissions.CompanyManage)]
    public async Task<ActionResult> Create([FromBody] CreateCompanyDto dto) =>
        this.ToActionResult(await _service.CreateAsync(dto));

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.CompanyManage)]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpdateCompanyDto dto) =>
        this.ToActionResult(await _service.UpdateAsync(id, dto));

    [HttpDelete("{id:guid}")]
    [HasPermission(Permissions.CompanyManage)]
    public async Task<ActionResult> Disable(Guid id) =>
        this.ToActionResult(await _service.DisableAsync(id));
}
