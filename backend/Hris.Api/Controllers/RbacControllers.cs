using Hris.Api.Auth;
using Hris.Api.Models;
using Hris.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Hris.Api.Controllers;

[ApiController]
[Route("api/roles")]
public class RolesController : ControllerBase
{
    private readonly IUserRoleService _service;

    public RolesController(IUserRoleService service) => _service = service;

    [HttpGet]
    [HasPermission(Permissions.UserView)]
    public async Task<ActionResult<RoleMatrixDto>> Matrix() =>
        Ok(await _service.GetRoleMatrixAsync());

    [HttpGet("assignable")]
    [HasPermission(Permissions.RoleAssign)]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> Assignable() =>
        Ok(await _service.GetAssignableRolesAsync());
}

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly IUserRoleService _service;

    public UsersController(IUserRoleService service) => _service = service;

    [HttpGet]
    [HasPermission(Permissions.UserView)]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> List() =>
        Ok(await _service.ListUsersAsync());

    [HttpPost]
    [HasPermission(Permissions.UserManage)]
    public async Task<ActionResult> Create([FromBody] CreateUserDto dto) =>
        this.ToActionResult(await _service.CreateUserAsync(dto));

    [HttpPost("{userId:guid}/roles")]
    [HasPermission(Permissions.RoleAssign)]
    public async Task<ActionResult> AssignRole(Guid userId, [FromBody] AssignRoleDto dto) =>
        this.ToActionResult(await _service.AssignRoleAsync(userId, dto));

    [HttpDelete("{userId:guid}/roles/{userRoleId:guid}")]
    [HasPermission(Permissions.RoleAssign)]
    public async Task<ActionResult> RemoveRole(Guid userId, Guid userRoleId) =>
        this.ToActionResult(await _service.RemoveRoleAsync(userId, userRoleId));
}

[ApiController]
[Route("api/audit-logs")]
public class AuditLogsController : ControllerBase
{
    private readonly IUserRoleService _service;

    public AuditLogsController(IUserRoleService service) => _service = service;

    [HttpGet]
    [HasPermission(Permissions.AuditView)]
    public async Task<ActionResult<IReadOnlyList<AuditLogDto>>> List() =>
        Ok(await _service.ListAuditLogsAsync());
}
