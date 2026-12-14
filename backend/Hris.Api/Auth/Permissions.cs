namespace Hris.Api.Auth;

public static class Permissions
{
    public const string CompanyView = "company.view";
    public const string CompanyManage = "company.manage";

    public const string BranchView = "branch.view";
    public const string BranchManage = "branch.manage";

    public const string DepartmentView = "department.view";
    public const string DepartmentManage = "department.manage";

    public const string EmployeeView = "employee.view";
    public const string EmployeeManage = "employee.manage";
    public const string EmployeeViewOwn = "employee.view-own";
    public const string EmployeeUpdateOwn = "employee.update-own";

    public const string LeaveApply = "leave.apply";
    public const string LeaveApprove = "leave.approve";
    public const string LeaveViewAll = "leave.view-all";

    public const string AttendanceView = "attendance.view";
    public const string AttendanceViewOwn = "attendance.view-own";

    public const string PayrollView = "payroll.view";
    public const string PayrollViewOwn = "payroll.view-own";

    public const string UserView = "user.view";
    public const string UserManage = "user.manage";
    public const string RoleAssign = "role.assign";

    public const string AuditView = "audit.view";
}
