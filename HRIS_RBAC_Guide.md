# HRIS RBAC — Step-by-Step Guide
**Stack:** Angular + .NET (ASP.NET Core Web API) + PostgreSQL
**Domain:** Company → Branches → Departments → Employees
**Roles (only 5):** Super Admin · Company Admin · Branch Admin · Department Manager · Employee

> Goal: anyone who opens your app or code should understand RBAC in 10 minutes.

---

## PART 1 — Understand RBAC (Simple Explanation)

### 1.1 Role vs Permission (the one idea you must get)

| | **Permission** | **Role** |
|---|---|---|
| Meaning | One single action you are *allowed to do* | A *job title / hat* that holds many permissions |
| Example | `employee.create`, `leave.approve` | `Branch Admin`, `Employee` |
| Think of it as | A **key** | A **keyring** |
| Who changes it | Developer (permissions are fixed in code) | Admin can group permissions into roles |
| Assigned to | Roles (never directly to users) | Users |

**Real-life analogy (office building):**
- Permission = a single key: "Open HR room", "Open Cash room", "Open Server room".
- Role = a keyring: "Security Guard" keyring has 3 keys, "Cleaner" keyring has 1 key.
- User = a person who is given a keyring.

> **Rule:** Code checks **permissions** (`employee.create`). Humans are given **roles** (`Branch Admin`). Never write `if (role == "Admin")` in your code.

### 1.2 The third piece: SCOPE (this is what makes multi-branch work)

Role + Permission answers **"WHAT can you do?"**
Scope answers **"WHERE can you do it?"**

A Branch Admin has `employee.create` — but only **in his own branch**. A Company Admin has the same permission — but across **all branches of his company**.

```
RBAC for multi-branch = ROLE (what) + SCOPE (where)
```

| Role | Scope level | Meaning |
|---|---|---|
| Super Admin | **Global** | All companies (platform owner) |
| Company Admin | **Company** | Everything inside one company |
| Branch Admin | **Branch** | Everything inside one branch |
| Department Manager | **Department** | Only one department (his team) |
| Employee | **Self** | Only his own data |

### 1.3 Hierarchy picture

```
                    ┌────────────────┐
                    │  SUPER ADMIN   │  Global
                    └───────┬────────┘
                            │ creates companies
                    ┌───────▼────────┐
                    │ COMPANY ADMIN  │  Company scope
                    └───────┬────────┘
                ┌───────────┼───────────┐
          ┌─────▼─────┐             ┌───▼───────┐
          │ BRANCH A  │             │ BRANCH B  │   ← BRANCH ADMIN (Branch scope)
          └─────┬─────┘             └───────────┘
        ┌───────┴───────┐
   ┌────▼────┐     ┌────▼────┐
   │ HR Dept │     │ IT Dept │       ← DEPARTMENT MANAGER (Dept scope)
   └────┬────┘     └─────────┘
        │
   ┌────▼─────┐
   │ EMPLOYEE │                       ← EMPLOYEE (Self scope)
   └──────────┘
```

### 1.4 The 5 roles — clear separation

| # | Role | Scope | Can do (simple words) | Cannot do |
|---|---|---|---|---|
| 1 | **Super Admin** | Global | Create/disable companies, create first Company Admin, view audit log | Does not do day-to-day HR work |
| 2 | **Company Admin** | Company | Manage branches, departments, all employees, assign roles inside company, see payroll | Cannot see other companies |
| 3 | **Branch Admin** | Branch | Manage departments & employees of own branch, approve leave, assign Dept Manager / Employee roles in own branch | Cannot create branches, cannot touch other branches |
| 4 | **Department Manager** | Department | View team, approve team leave, view team attendance | Cannot create employees, cannot see payroll |
| 5 | **Employee** | Self | View/edit own profile, apply leave, see own attendance & payslip | Cannot see anyone else's data |

---

## PART 2 — Permission List and Role Matrix

### 2.1 Permissions (keep naming: `module.action`)

| Module | Permission keys |
|---|---|
| Company | `company.view`, `company.manage` |
| Branch | `branch.view`, `branch.manage` |
| Department | `department.view`, `department.manage` |
| Employee | `employee.view`, `employee.manage`, `employee.view-own`, `employee.update-own` |
| Leave | `leave.apply`, `leave.approve`, `leave.view-all` |
| Attendance | `attendance.view`, `attendance.view-own` |
| Payroll | `payroll.view`, `payroll.view-own` |
| Users & Roles | `user.view`, `user.manage`, `role.assign` |
| Audit | `audit.view` |

> `manage` = create + update + delete. Keep it simple for learning; split later if needed.

### 2.2 Role × Permission matrix (✅ = granted)

| Permission | Super Admin | Company Admin | Branch Admin | Dept Manager | Employee |
|---|:-:|:-:|:-:|:-:|:-:|
| company.view | ✅ | ✅ | | | |
| company.manage | ✅ | | | | |
| branch.view | ✅ | ✅ | ✅ | | |
| branch.manage | | ✅ | | | |
| department.view | ✅ | ✅ | ✅ | ✅ | |
| department.manage | | ✅ | ✅ | | |
| employee.view | ✅ | ✅ | ✅ | ✅ | |
| employee.manage | | ✅ | ✅ | | |
| employee.view-own | | | | ✅ | ✅ |
| employee.update-own | | | | ✅ | ✅ |
| leave.apply | | | ✅ | ✅ | ✅ |
| leave.approve | | ✅ | ✅ | ✅ | |
| leave.view-all | | ✅ | ✅ | ✅ | |
| attendance.view | | ✅ | ✅ | ✅ | |
| attendance.view-own | | | ✅ | ✅ | ✅ |
| payroll.view | | ✅ | ✅ | | |
| payroll.view-own | | | ✅ | ✅ | ✅ |
| user.view | ✅ | ✅ | ✅ | | |
| user.manage | ✅ | ✅ | ✅ | | |
| role.assign | ✅ | ✅ | ✅ | | |
| audit.view | ✅ | ✅ | | | |

Note how **Employee-level "own" permissions** (`*-own`) are separate from "all" permissions. That keeps the Employee role very clear.

---

## PART 3 — Database Design (PostgreSQL)

### 3.1 ER overview

```
companies 1───* branches 1───* departments 1───* employees
                                                    │ 1
                                                    │
                                                    │ 0..1
                                                  users 1───* user_roles *───1 roles 1───* role_permissions *───1 permissions
                                                              (company_id / branch_id / department_id = SCOPE)
```

### 3.2 Master tables (business data)

```sql
CREATE TABLE companies (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name        VARCHAR(150) NOT NULL,
    code        VARCHAR(30)  NOT NULL UNIQUE,
    is_active   BOOLEAN NOT NULL DEFAULT TRUE,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE TABLE branches (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    company_id  UUID NOT NULL REFERENCES companies(id),
    name        VARCHAR(150) NOT NULL,
    city        VARCHAR(100),
    is_active   BOOLEAN NOT NULL DEFAULT TRUE,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now(),
    UNIQUE (company_id, name)
);

CREATE TABLE departments (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    branch_id   UUID NOT NULL REFERENCES branches(id),
    name        VARCHAR(150) NOT NULL,
    is_active   BOOLEAN NOT NULL DEFAULT TRUE,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now(),
    UNIQUE (branch_id, name)
);

CREATE TABLE employees (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    company_id    UUID NOT NULL REFERENCES companies(id),   -- denormalized for fast filtering
    branch_id     UUID NOT NULL REFERENCES branches(id),    -- denormalized for fast filtering
    department_id UUID NOT NULL REFERENCES departments(id),
    employee_code VARCHAR(30) NOT NULL,
    full_name     VARCHAR(150) NOT NULL,
    email         VARCHAR(150) NOT NULL,
    designation   VARCHAR(100),
    join_date     DATE,
    is_active     BOOLEAN NOT NULL DEFAULT TRUE,
    created_at    TIMESTAMPTZ NOT NULL DEFAULT now(),
    UNIQUE (company_id, employee_code)
);
```

> Why `company_id` and `branch_id` inside `employees`? So scope filters are a simple `WHERE branch_id = ...` with no joins.

### 3.3 RBAC tables

```sql
-- Login accounts. Super Admin has no employee record -> employee_id nullable.
CREATE TABLE users (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    employee_id   UUID NULL REFERENCES employees(id),
    email         VARCHAR(150) NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,
    is_active     BOOLEAN NOT NULL DEFAULT TRUE,
    created_at    TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE TABLE roles (
    id          SMALLINT PRIMARY KEY,
    name        VARCHAR(50) NOT NULL UNIQUE,
    scope_level VARCHAR(20) NOT NULL
                CHECK (scope_level IN ('Global','Company','Branch','Department','Self')),
    description VARCHAR(250)
);

CREATE TABLE permissions (
    id          SMALLINT PRIMARY KEY,
    key         VARCHAR(60) NOT NULL UNIQUE,   -- 'employee.manage'
    module      VARCHAR(40) NOT NULL,
    description VARCHAR(250)
);

-- Role HAS permissions (the keyring)
CREATE TABLE role_permissions (
    role_id       SMALLINT NOT NULL REFERENCES roles(id),
    permission_id SMALLINT NOT NULL REFERENCES permissions(id),
    PRIMARY KEY (role_id, permission_id)
);

-- User HAS role AT a scope (who wears which hat, and where)
CREATE TABLE user_roles (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id       UUID NOT NULL REFERENCES users(id),
    role_id       SMALLINT NOT NULL REFERENCES roles(id),
    company_id    UUID NULL REFERENCES companies(id),
    branch_id     UUID NULL REFERENCES branches(id),
    department_id UUID NULL REFERENCES departments(id),
    assigned_by   UUID NULL REFERENCES users(id),
    assigned_at   TIMESTAMPTZ NOT NULL DEFAULT now(),
    -- scope columns must match role's scope level (enforced in API too)
    UNIQUE (user_id, role_id, company_id, branch_id, department_id)
);
CREATE INDEX ix_user_roles_user ON user_roles(user_id);
```

### 3.4 What a `user_roles` row looks like

| User | Role | company_id | branch_id | department_id |
|---|---|---|---|---|
| root@platform.com | Super Admin | NULL | NULL | NULL |
| ceo@acme.com | Company Admin | **ACME** | NULL | NULL |
| ravi@acme.com | Branch Admin | ACME | **Chennai** | NULL |
| priya@acme.com | Department Manager | ACME | Chennai | **IT** |
| arun@acme.com | Employee | ACME | Chennai | IT |

### 3.5 Seed data

```sql
INSERT INTO roles (id, name, scope_level, description) VALUES
 (1,'SuperAdmin','Global','Platform owner, manages companies'),
 (2,'CompanyAdmin','Company','Full control inside one company'),
 (3,'BranchAdmin','Branch','Full control inside one branch'),
 (4,'DepartmentManager','Department','Manages one department/team'),
 (5,'Employee','Self','Own data only');

INSERT INTO permissions (id, key, module) VALUES
 (1,'company.view','Company'),(2,'company.manage','Company'),
 (3,'branch.view','Branch'),(4,'branch.manage','Branch'),
 (5,'department.view','Department'),(6,'department.manage','Department'),
 (7,'employee.view','Employee'),(8,'employee.manage','Employee'),
 (9,'employee.view-own','Employee'),(10,'employee.update-own','Employee'),
 (11,'leave.apply','Leave'),(12,'leave.approve','Leave'),(13,'leave.view-all','Leave'),
 (14,'attendance.view','Attendance'),(15,'attendance.view-own','Attendance'),
 (16,'payroll.view','Payroll'),(17,'payroll.view-own','Payroll'),
 (18,'user.view','User'),(19,'user.manage','User'),(20,'role.assign','User'),
 (21,'audit.view','Audit');

-- Example mapping: Employee role
INSERT INTO role_permissions (role_id, permission_id) VALUES
 (5,9),(5,10),(5,11),(5,15),(5,17);
-- Repeat for other roles following the matrix in Part 2.2
```

---

## PART 4 — Backend (.NET) Step by Step

### Step 4.1 — Project folders

```
Hris.Api/
 ├─ Controllers/        AuthController, EmployeesController, UsersController, RolesController
 ├─ Auth/
 │   ├─ Permissions.cs              (constants)
 │   ├─ HasPermissionAttribute.cs
 │   ├─ PermissionPolicyProvider.cs
 │   ├─ PermissionHandler.cs
 │   ├─ CurrentUser.cs              (who is calling + scopes)
 │   └─ ScopeService.cs             (filters data by scope)
 ├─ Domain/             Entities
 ├─ Data/               AppDbContext
 └─ Services/           PermissionCache, RoleAssignmentService
```

### Step 4.2 — Permission constants (no magic strings)

```csharp
public static class Permissions
{
    public const string EmployeeView   = "employee.view";
    public const string EmployeeManage = "employee.manage";
    public const string EmployeeViewOwn= "employee.view-own";
    public const string LeaveApprove   = "leave.approve";
    public const string PayrollView    = "payroll.view";
    public const string UserManage     = "user.manage";
    public const string RoleAssign     = "role.assign";
    // ...add all keys from the table
}
```

### Step 4.3 — Login & JWT (keep token small)

Put **only identity** in the token. Permissions are loaded from DB/cache (so changing a role takes effect immediately without re-login).

```csharp
var claims = new[]
{
    new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
    new Claim(ClaimTypes.Email, user.Email)
};
```

### Step 4.4 — CurrentUser (loads roles + scopes once per request)

```csharp
public record UserScope(string Role, string ScopeLevel,
                        Guid? CompanyId, Guid? BranchId, Guid? DepartmentId);

public class CurrentUser
{
    public Guid UserId { get; init; }
    public Guid? EmployeeId { get; init; }
    public List<UserScope> Scopes { get; init; } = new();
    public HashSet<string> Permissions { get; init; } = new();

    public bool Has(string permission) => Permissions.Contains(permission);
}
```

Build it from DB (cache for 5 minutes per user, clear cache when roles change):

```sql
-- all permissions for a user
SELECT DISTINCT p.key
FROM user_roles ur
JOIN role_permissions rp ON rp.role_id = ur.role_id
JOIN permissions p       ON p.id = rp.permission_id
WHERE ur.user_id = @userId;
```

### Step 4.5 — `[HasPermission("...")]` attribute (policy-based)

```csharp
public class HasPermissionAttribute : AuthorizeAttribute
{
    public HasPermissionAttribute(string permission) => Policy = $"perm:{permission}";
}

public class PermissionRequirement : IAuthorizationRequirement
{
    public string Permission { get; }
    public PermissionRequirement(string p) => Permission = p;
}

public class PermissionPolicyProvider : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider _fallback;
    public PermissionPolicyProvider(IOptions<AuthorizationOptions> o)
        => _fallback = new DefaultAuthorizationPolicyProvider(o);

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => _fallback.GetDefaultPolicyAsync();
    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => _fallback.GetFallbackPolicyAsync();

    public Task<AuthorizationPolicy?> GetPolicyAsync(string name)
    {
        if (name.StartsWith("perm:"))
        {
            var policy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(name["perm:".Length..]))
                .Build();
            return Task.FromResult<AuthorizationPolicy?>(policy);
        }
        return _fallback.GetPolicyAsync(name);
    }
}

public class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly ICurrentUserAccessor _accessor;
    public PermissionHandler(ICurrentUserAccessor accessor) => _accessor = accessor;

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext ctx, PermissionRequirement req)
    {
        var user = await _accessor.GetAsync();      // loads from cache/DB
        if (user.Has(req.Permission)) ctx.Succeed(req);
    }
}
```

Register in `Program.cs`:

```csharp
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();
builder.Services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();
builder.Services.AddMemoryCache();
```

### Step 4.6 — Use it on controllers

```csharp
[ApiController, Route("api/employees")]
public class EmployeesController : ControllerBase
{
    [HttpGet, HasPermission(Permissions.EmployeeView)]
    public async Task<IActionResult> List() => Ok(await _svc.ListAsync());

    [HttpPost, HasPermission(Permissions.EmployeeManage)]
    public async Task<IActionResult> Create(CreateEmployeeDto dto) => Ok(await _svc.CreateAsync(dto));

    [HttpGet("me"), HasPermission(Permissions.EmployeeViewOwn)]
    public async Task<IActionResult> Me() => Ok(await _svc.GetMineAsync());
}
```

### Step 4.7 — Scope filtering (the multi-branch magic)

Permission passed ✅ → now **limit rows** to what the user's scope allows.

```csharp
public static class ScopeExtensions
{
    public static IQueryable<Employee> ApplyScope(this IQueryable<Employee> q, CurrentUser u)
    {
        if (u.Scopes.Any(s => s.ScopeLevel == "Global")) return q;

        var companyIds = u.Scopes.Where(s => s.ScopeLevel == "Company").Select(s => s.CompanyId).ToList();
        var branchIds  = u.Scopes.Where(s => s.ScopeLevel == "Branch").Select(s => s.BranchId).ToList();
        var deptIds    = u.Scopes.Where(s => s.ScopeLevel == "Department").Select(s => s.DepartmentId).ToList();
        var selfId     = u.EmployeeId;

        return q.Where(e =>
            companyIds.Contains(e.CompanyId) ||
            branchIds.Contains(e.BranchId)   ||
            deptIds.Contains(e.DepartmentId) ||
            e.Id == selfId);
    }
}

// usage
var data = await _db.Employees.ApplyScope(currentUser).ToListAsync();
```

For single-record actions (update/delete) also check:

```csharp
if (!await _scope.CanAccessEmployeeAsync(currentUser, employeeId))
    return Forbid();   // 403 — right permission, wrong branch
```

> **Two gates, always:**
> 1. **Permission gate** → "Do you have `employee.manage` at all?" (attribute)
> 2. **Scope gate** → "Is *this* employee inside *your* branch?" (query filter / check)

### Step 4.8 — `/api/auth/me` (feeds Angular)

```json
{
  "userId": "…",
  "email": "ravi@acme.com",
  "fullName": "Ravi Kumar",
  "roles": [
    { "role": "BranchAdmin", "scopeLevel": "Branch",
      "companyId": "…", "branchId": "…", "branchName": "Chennai" }
  ],
  "permissions": ["employee.view","employee.manage","leave.approve","payroll.view", "..."]
}
```

### Step 4.9 — Role assignment rules (very important for safety)

When someone assigns a role to a user, API must check:

| Rule | Example |
|---|---|
| Caller must have `role.assign` | Employee gets 403 |
| Caller can assign only roles **lower** than own | Branch Admin cannot create Company Admin |
| Scope of new role must be **inside** caller's scope | Branch Admin (Chennai) cannot assign someone to Mumbai |
| Scope fields must match role's `scope_level` | Branch role needs `branch_id`; Company role needs only `company_id` |
| Only Super Admin creates Company Admin / Super Admin | |
| Cannot remove your own last admin role | Avoids lock-out |

```csharp
static readonly Dictionary<string,int> Rank = new()
{ ["SuperAdmin"]=5, ["CompanyAdmin"]=4, ["BranchAdmin"]=3, ["DepartmentManager"]=2, ["Employee"]=1 };

bool CanAssign(string callerRole, string targetRole) => Rank[callerRole] > Rank[targetRole];
```

**Assign endpoint:**

```csharp
[HttpPost("api/users/{userId}/roles"), HasPermission(Permissions.RoleAssign)]
public async Task<IActionResult> Assign(Guid userId, AssignRoleDto dto)
{
    // 1. rank check  2. scope inside caller scope  3. scope fields match scope_level
    // 4. insert into user_roles  5. clear permission cache for userId  6. write audit log
}
```

---

## PART 5 — Frontend (Angular) Step by Step

### Step 5.1 — Golden rule

> **Angular hides things for good UX. .NET enforces for security.**
> Hiding a button is NOT security. Anyone can call your API with Postman. The API always re-checks.

### Step 5.2 — Folder structure

```
src/app/
 ├─ core/
 │   ├─ auth/ auth.service.ts, auth.interceptor.ts
 │   ├─ guards/ permission.guard.ts
 │   └─ directives/ has-permission.directive.ts
 ├─ features/
 │   ├─ employees/
 │   ├─ branches/
 │   ├─ departments/
 │   ├─ users/            ← assign roles to users here
 │   └─ roles/            ← view role → permission matrix here
 └─ layout/ sidebar.component.ts
```

### Step 5.3 — AuthService (stores permissions)

```ts
@Injectable({ providedIn: 'root' })
export class AuthService {
  private _me = signal<Me | null>(null);
  me = this._me.asReadonly();

  load() {
    return this.http.get<Me>('/api/auth/me').pipe(tap(m => this._me.set(m)));
  }

  has(permission: string): boolean {
    return this._me()?.permissions.includes(permission) ?? false;
  }

  hasAny(perms: string[]): boolean { return perms.some(p => this.has(p)); }
}
```

Load once at startup:

```ts
// app.config.ts
{ provide: APP_INITIALIZER, multi: true,
  useFactory: (a: AuthService) => () => firstValueFrom(a.load()), deps: [AuthService] }
```

### Step 5.4 — Route guard

```ts
export const permissionGuard = (perm: string): CanActivateFn => () => {
  const auth = inject(AuthService);
  return auth.has(perm) ? true : inject(Router).createUrlTree(['/forbidden']);
};

// routes
{ path: 'employees', canActivate: [permissionGuard('employee.view')], loadComponent: ... },
{ path: 'branches',  canActivate: [permissionGuard('branch.view')],   loadComponent: ... },
{ path: 'users',     canActivate: [permissionGuard('user.view')],     loadComponent: ... },
```

### Step 5.5 — `*hasPermission` directive

```ts
@Directive({ selector: '[hasPermission]', standalone: true })
export class HasPermissionDirective {
  private auth = inject(AuthService);
  private tpl  = inject(TemplateRef<any>);
  private vcr  = inject(ViewContainerRef);

  @Input() set hasPermission(p: string) {
    this.vcr.clear();
    if (this.auth.has(p)) this.vcr.createEmbeddedView(this.tpl);
  }
}
```

```html
<button *hasPermission="'employee.manage'" (click)="add()">+ Add Employee</button>
<button *hasPermission="'leave.approve'"   (click)="approve(l)">Approve</button>
```

### Step 5.6 — Sidebar menu driven by permissions

```ts
menu = [
  { label: 'Dashboard',   link: '/',            perm: null },
  { label: 'My Profile',  link: '/me',          perm: 'employee.view-own' },
  { label: 'Employees',   link: '/employees',   perm: 'employee.view' },
  { label: 'Departments', link: '/departments', perm: 'department.view' },
  { label: 'Branches',    link: '/branches',    perm: 'branch.view' },
  { label: 'Leave',       link: '/leave',       perm: 'leave.apply' },
  { label: 'Payroll',     link: '/payroll',     perm: 'payroll.view' },
  { label: 'Users & Roles', link: '/users',     perm: 'user.view' },
];
visibleMenu = computed(() => this.menu.filter(m => !m.perm || this.auth.has(m.perm)));
```

### Step 5.7 — Interceptor (handle 401 / 403)

```ts
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = inject(TokenStore).get();
  const r = token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;
  return next(r).pipe(catchError(err => {
    if (err.status === 401) inject(Router).navigate(['/login']);
    if (err.status === 403) inject(Toast).error('You do not have access to this.');
    return throwError(() => err);
  }));
};
```

---

## PART 6 — UI: How to Assign Roles (Clear Difference in the UI)

Use **two different screens** so users never confuse Role and Permission:

| Screen | Question it answers | Who sees it | Editable? |
|---|---|---|---|
| **Roles page** | "What can each role do?" (Role → Permissions) | Super Admin / Company Admin | View-only for learning (permissions are fixed); optional checkbox edit for Super Admin |
| **Users page → Assign Role** | "Who is which role, and where?" (User → Role + Scope) | Admin roles with `role.assign` | Yes |

### 6.1 Roles page (Role ↔ Permission) — read-only matrix

```
┌───────────────────────────────────────────────────────────────────────┐
│ ROLES & PERMISSIONS                                                   │
├───────────────────┬────────┬─────────┬────────┬────────┬─────────────┤
│ Permission        │ Super  │ Company │ Branch │ Dept   │ Employee    │
│                   │ Admin  │ Admin   │ Admin  │ Mgr    │             │
├───────────────────┼────────┼─────────┼────────┼────────┼─────────────┤
│ Employee ▸ view   │   ✔    │   ✔     │   ✔    │   ✔    │     –       │
│ Employee ▸ manage │   –    │   ✔     │   ✔    │   –    │     –       │
│ Leave ▸ approve   │   –    │   ✔     │   ✔    │   ✔    │     –       │
│ Payroll ▸ view    │   –    │   ✔     │   ✔    │   –    │     –       │
└───────────────────┴────────┴─────────┴────────┴────────┴─────────────┘
 Banner: "Permissions = actions. Roles = group of permissions."
```

### 6.2 Users page (User ↔ Role + Scope)

```
┌──────────────────────────────────────────────────────────────────────┐
│ USERS                                                [ + New User ]  │
├─────────────┬───────────────────┬──────────────┬──────────┬──────────┤
│ Name        │ Role              │ Scope        │ Status   │ Action   │
├─────────────┼───────────────────┼──────────────┼──────────┼──────────┤
│ Ravi Kumar  │ [Branch Admin]    │ 📍 Chennai   │ Active   │ Assign ▾ │
│ Priya S     │ [Dept Manager]    │ 🏢 IT, Chennai│ Active  │ Assign ▾ │
│ Arun M      │ [Employee]        │ 👤 Self      │ Active   │ Assign ▾ │
└─────────────┴───────────────────┴──────────────┴──────────┴──────────┘
```

### 6.3 Assign Role dialog (scope fields change by role)

```
┌──────────── Assign Role to Priya S ────────────┐
│ 1. Role        [ Department Manager      ▾ ]   │   ← only roles caller can assign
│                                                │
│ 2. Scope  (changes based on role)              │
│    Branch      [ Chennai                 ▾ ]   │   ← shown for Branch & Dept roles
│    Department  [ IT                      ▾ ]   │   ← shown for Dept role only
│                                                │
│ ℹ This role can: view team, approve leave,     │   ← live preview of permissions
│   view team attendance.                        │
│                                                │
│                     [ Cancel ]  [ Assign ]     │
└────────────────────────────────────────────────┘
```

**Dynamic scope fields:**

| Selected role | Show dropdowns |
|---|---|
| Super Admin | none |
| Company Admin | Company |
| Branch Admin | Branch |
| Department Manager | Branch → Department |
| Employee | none (auto = self) |

```ts
scopeFields = computed(() => {
  switch (this.form.value.role) {
    case 'CompanyAdmin':       return ['company'];
    case 'BranchAdmin':        return ['branch'];
    case 'DepartmentManager':  return ['branch', 'department'];
    default:                   return [];
  }
});
```

**Which roles appear in the dropdown?** Backend endpoint `GET /api/roles/assignable` returns only roles lower than the caller:

| Caller | Dropdown shows |
|---|---|
| Super Admin | Company Admin, Branch Admin, Dept Manager, Employee |
| Company Admin | Branch Admin, Dept Manager, Employee |
| Branch Admin | Dept Manager, Employee |
| Dept Manager / Employee | (no Users page at all) |

**Branch/Department dropdown options** also come from API already filtered by caller scope (Branch Admin sees only his branch).

---

## PART 7 — Master Entity Screens: who sees what

| Master | Super Admin | Company Admin | Branch Admin | Dept Manager | Employee |
|---|---|---|---|---|---|
| **Company** | All companies (CRUD) | Own company (view) | – | – | – |
| **Branch** | – | CRUD own company | View own branch | – | – |
| **Department** | – | CRUD all in company | CRUD in own branch | View own dept | – |
| **Employee** | – | CRUD all in company | CRUD in own branch | View own dept | Own profile only |

---

## PART 8 — End-to-End Example (follow one request)

**Scenario:** Ravi (Branch Admin, Chennai) opens the Employees page.

1. Angular: menu shows "Employees" because `auth.has('employee.view')` ✅
2. Angular calls `GET /api/employees` with JWT.
3. .NET: `[HasPermission("employee.view")]` → handler loads Ravi's permissions → ✅ passes.
4. .NET: `ApplyScope()` → `WHERE branch_id = 'Chennai'`.
5. Response has only Chennai employees. Mumbai employees are **never sent**.
6. Ravi tries `PUT /api/employees/{mumbaiEmployeeId}` via Postman → permission ✅, scope ❌ → **403**.

---

## PART 9 — Implementation Order (checklist for your agent)

Do these in order. Each step should compile and be testable.

- [ ] **1. DB:** Create master tables (Part 3.2) and RBAC tables (3.3). Run seed (3.5) — fill `role_permissions` from matrix 2.2.
- [ ] **2. Seed demo data:** 1 company, 2 branches, 2 departments each, ~3 employees each, 1 user per role.
- [ ] **3. API – Auth:** Login endpoint + JWT. Password hashing (ASP.NET `PasswordHasher`).
- [ ] **4. API – CurrentUser:** Load roles + scopes + permissions, cache per user.
- [ ] **5. API – Permission attribute/handler/policy provider** (4.5).
- [ ] **6. API – `/auth/me`** (4.8).
- [ ] **7. API – CRUD** for Company, Branch, Department, Employee with `[HasPermission]` + `ApplyScope`.
- [ ] **8. API – Users & Roles:** list users (scoped), `GET roles`, `GET roles/assignable`, `POST users/{id}/roles`, `DELETE users/{id}/roles/{userRoleId}` with rules from 4.9.
- [ ] **9. API – Audit log** for every role assignment/removal.
- [ ] **10. Angular – Auth:** login page, token store, interceptor, `AuthService.load()`.
- [ ] **11. Angular – Guard + directive + permission-driven sidebar** (5.4–5.6).
- [ ] **12. Angular – Master screens:** Branches, Departments, Employees.
- [ ] **13. Angular – Roles page** (read-only matrix, 6.1).
- [ ] **14. Angular – Users page + Assign Role dialog** (6.2, 6.3).
- [ ] **15. Test with the checklist in Part 10.**

### Prompt you can give your coding agent

```
Implement RBAC for my HRIS app using Angular, ASP.NET Core Web API and PostgreSQL.
Follow HRIS_RBAC_Guide.md exactly, step by step, from Part 9.
- 5 roles only: SuperAdmin, CompanyAdmin, BranchAdmin, DepartmentManager, Employee
- Roles have permissions (role_permissions). Users get roles at a scope (user_roles).
- Code must check permissions only, never role names.
- Always enforce scope on the backend (company / branch / department / self).
Do one step at a time, show me the files changed, and wait for my confirmation.
```

---

## PART 10 — Test Checklist (proves RBAC works)

| # | Login as | Action | Expected |
|---|---|---|---|
| 1 | Employee | Open `/employees` URL manually | Redirect to Forbidden |
| 2 | Employee | `GET /api/employees` in Postman | **403** |
| 3 | Employee | `GET /api/employees/me` | 200, own data only |
| 4 | Dept Manager (IT) | List employees | Only IT department |
| 5 | Dept Manager | Create employee | **403** (no `employee.manage`) |
| 6 | Branch Admin (Chennai) | List employees | Only Chennai |
| 7 | Branch Admin (Chennai) | Edit Mumbai employee | **403** (scope) |
| 8 | Branch Admin | Assign Company Admin role | **403** (rank) |
| 9 | Branch Admin | Assign Dept Manager in Mumbai | **403** (scope) |
| 10 | Company Admin | See both branches | ✅ |
| 11 | Company Admin | See another company's data | Nothing returned |
| 12 | Super Admin | Create company + first Company Admin | ✅ |
| 13 | Any admin | Change a user's role → user refreshes | New menu appears (cache cleared) |

---

## PART 11 — Common Mistakes to Avoid

1. ❌ `if (user.Role == "Admin")` in code → ✅ check **permission keys**.
2. ❌ Only hiding buttons in Angular → ✅ always enforce in .NET.
3. ❌ Checking permission but forgetting scope → user reads other branches' data (the #1 multi-branch bug).
4. ❌ Putting all permissions in the JWT → token gets big and stale. Use `/auth/me` + server cache.
5. ❌ Assigning permissions directly to users → keeps things confusing. Always **User → Role → Permission**.
6. ❌ Creating too many roles → stay with the 5. Need something new? Add a **permission** first.
7. ❌ Letting an admin assign a role equal/higher than their own.

---

## One-Minute Summary (memorize this)

```
PERMISSION = one action          (employee.manage)
ROLE       = group of permissions (Branch Admin)
SCOPE      = where it applies     (Chennai branch)
USER       = person given Role + Scope

Backend:  [HasPermission]  → can you do this action?
          ApplyScope()      → on which rows?
Frontend: guard + *hasPermission + menu → only for good UX
```
