-- HRIS RBAC PostgreSQL Schema (PostgreSQL 15+ / 18)
-- Matches HRIS_RBAC_Guide.md Part 3 + audit_logs for Part 9 Step 9

CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- 1. Master Tables
CREATE TABLE IF NOT EXISTS companies (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name        VARCHAR(150) NOT NULL,
    code        VARCHAR(30)  NOT NULL UNIQUE,
    is_active   BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at  TIMESTAMPTZ  NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS branches (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    company_id  UUID         NOT NULL REFERENCES companies(id),
    name        VARCHAR(150) NOT NULL,
    city        VARCHAR(100),
    is_active   BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at  TIMESTAMPTZ  NOT NULL DEFAULT now(),
    UNIQUE (company_id, name)
);

CREATE TABLE IF NOT EXISTS departments (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    branch_id   UUID         NOT NULL REFERENCES branches(id),
    name        VARCHAR(150) NOT NULL,
    is_active   BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at  TIMESTAMPTZ  NOT NULL DEFAULT now(),
    UNIQUE (branch_id, name)
);

CREATE TABLE IF NOT EXISTS employees (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    company_id    UUID         NOT NULL REFERENCES companies(id),
    branch_id     UUID         NOT NULL REFERENCES branches(id),
    department_id UUID         NOT NULL REFERENCES departments(id),
    employee_code VARCHAR(30)  NOT NULL,
    full_name     VARCHAR(150) NOT NULL,
    email         VARCHAR(150) NOT NULL,
    designation   VARCHAR(100),
    join_date     DATE,
    is_active     BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT now(),
    UNIQUE (company_id, employee_code)
);

-- 2. RBAC Tables
CREATE TABLE IF NOT EXISTS users (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    employee_id   UUID         NULL REFERENCES employees(id),
    email         VARCHAR(150) NOT NULL UNIQUE,
    full_name     VARCHAR(150) NOT NULL DEFAULT '',
    password_hash TEXT         NOT NULL,
    is_active     BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS roles (
    id          SMALLINT     PRIMARY KEY,
    name        VARCHAR(50)  NOT NULL UNIQUE,
    scope_level VARCHAR(20)  NOT NULL
                CHECK (scope_level IN ('Global', 'Company', 'Branch', 'Department', 'Self')),
    description VARCHAR(250)
);

CREATE TABLE IF NOT EXISTS permissions (
    id          SMALLINT     PRIMARY KEY,
    key         VARCHAR(60)  NOT NULL UNIQUE,
    module      VARCHAR(40)  NOT NULL,
    description VARCHAR(250)
);

CREATE TABLE IF NOT EXISTS role_permissions (
    role_id       SMALLINT NOT NULL REFERENCES roles(id),
    permission_id SMALLINT NOT NULL REFERENCES permissions(id),
    PRIMARY KEY (role_id, permission_id)
);

CREATE TABLE IF NOT EXISTS user_roles (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id       UUID        NOT NULL REFERENCES users(id),
    role_id       SMALLINT    NOT NULL REFERENCES roles(id),
    company_id    UUID        NULL REFERENCES companies(id),
    branch_id     UUID        NULL REFERENCES branches(id),
    department_id UUID        NULL REFERENCES departments(id),
    assigned_by   UUID        NULL REFERENCES users(id),
    assigned_at   TIMESTAMPTZ NOT NULL DEFAULT now(),
    UNIQUE NULLS NOT DISTINCT (user_id, role_id, company_id, branch_id, department_id)
);

CREATE INDEX IF NOT EXISTS ix_user_roles_user ON user_roles(user_id);

-- 3. Audit Log Table (Part 9 Step 9)
CREATE TABLE IF NOT EXISTS audit_logs (
    id             UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    actor_user_id  UUID        NOT NULL REFERENCES users(id),
    target_user_id UUID        NOT NULL REFERENCES users(id),
    action         VARCHAR(50) NOT NULL,
    role_id        SMALLINT    NOT NULL REFERENCES roles(id),
    company_id     UUID        NULL REFERENCES companies(id),
    branch_id      UUID        NULL REFERENCES branches(id),
    department_id  UUID        NULL REFERENCES departments(id),
    details        TEXT        NULL,
    created_at     TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS ix_audit_logs_created_at ON audit_logs(created_at DESC);

-- 4. Seed Roles (UPPER_SNAKE_CASE) & Permissions
INSERT INTO roles (id, name, scope_level, description) VALUES
    (1, 'SUPER_ADMIN',        'Global',     'Platform owner, manages companies'),
    (2, 'COMPANY_ADMIN',      'Company',    'Full control inside one company'),
    (3, 'BRANCH_ADMIN',       'Branch',     'Full control inside one branch'),
    (4, 'DEPARTMENT_MANAGER', 'Department', 'Manages one department/team'),
    (5, 'EMPLOYEE',           'Self',       'Own data only')
ON CONFLICT (id) DO UPDATE
SET name = EXCLUDED.name,
    scope_level = EXCLUDED.scope_level,
    description = EXCLUDED.description;

INSERT INTO permissions (id, key, module, description) VALUES
    (1,  'company.view',        'Company',    'View companies'),
    (2,  'company.manage',      'Company',    'Create, update, disable companies'),
    (3,  'branch.view',         'Branch',     'View branches'),
    (4,  'branch.manage',       'Branch',     'Create, update, disable branches'),
    (5,  'department.view',     'Department', 'View departments'),
    (6,  'department.manage',   'Department', 'Create, update, disable departments'),
    (7,  'employee.view',       'Employee',   'View employees in scope'),
    (8,  'employee.manage',     'Employee',   'Create, update, disable employees in scope'),
    (9,  'employee.view-own',   'Employee',   'View own employee profile'),
    (10, 'employee.update-own', 'Employee',   'Update own employee profile'),
    (11, 'leave.apply',         'Leave',      'Apply for leave'),
    (12, 'leave.approve',       'Leave',      'Approve team/branch leave'),
    (13, 'leave.view-all',      'Leave',      'View all leave requests in scope'),
    (14, 'attendance.view',     'Attendance', 'View team/branch attendance'),
    (15, 'attendance.view-own', 'Attendance', 'View own attendance'),
    (16, 'payroll.view',        'Payroll',    'View payroll in scope'),
    (17, 'payroll.view-own',    'Payroll',    'View own payslip'),
    (18, 'user.view',           'User',       'View users in scope'),
    (19, 'user.manage',         'User',       'Create and manage users in scope'),
    (20, 'role.assign',         'User',       'Assign or remove roles in scope'),
    (21, 'audit.view',          'Audit',      'View RBAC audit logs')
ON CONFLICT (id) DO UPDATE
SET key = EXCLUDED.key,
    module = EXCLUDED.module,
    description = EXCLUDED.description;

-- 5. Seed Role -> Permission Matrix (Part 2.2)
INSERT INTO role_permissions (role_id, permission_id) VALUES
    -- 1: SUPER_ADMIN
    (1,1),(1,2),(1,3),(1,5),(1,7),(1,18),(1,19),(1,20),(1,21),
    -- 2: COMPANY_ADMIN
    (2,1),(2,3),(2,4),(2,5),(2,6),(2,7),(2,8),(2,12),(2,13),(2,14),(2,16),(2,18),(2,19),(2,20),(2,21),
    -- 3: BRANCH_ADMIN
    (3,3),(3,5),(3,6),(3,7),(3,8),(3,11),(3,12),(3,13),(3,14),(3,15),(3,16),(3,17),(3,18),(3,19),(3,20),
    -- 4: DEPARTMENT_MANAGER
    (4,5),(4,7),(4,9),(4,10),(4,11),(4,12),(4,13),(4,14),(4,15),(4,17),
    -- 5: EMPLOYEE
    (5,9),(5,10),(5,11),(5,15),(5,17)
ON CONFLICT (role_id, permission_id) DO NOTHING;
