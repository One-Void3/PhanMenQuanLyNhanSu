-- ERD-only SQL Server DDL
-- Converted from Query_QLNhanSu_ERD_drawDB(1).sql
-- PostgreSQL VARCHAR/TEXT are converted to NVARCHAR/NVARCHAR(MAX) to preserve Unicode.
-- PostgreSQL TIMESTAMP is converted to DATETIME2.
-- Nullable UNIQUE columns use filtered unique indexes so that multiple NULL values remain allowed.

CREATE TABLE department (
    department_id BIGINT IDENTITY(1,1) NOT NULL,
    department_code NVARCHAR(20) NOT NULL,
    department_name NVARCHAR(100) NOT NULL,
    description NVARCHAR(MAX) NULL,
    manager_employee_id BIGINT NULL,
    department_email NVARCHAR(150) NULL,
    is_active BIT NOT NULL,
    created_at DATETIME2 NOT NULL,
    updated_at DATETIME2 NOT NULL,

    CONSTRAINT pk_department PRIMARY KEY (department_id),
    CONSTRAINT uq_department_code UNIQUE (department_code),
    CONSTRAINT uq_department_name UNIQUE (department_name)
);

CREATE TABLE jobposition (
    position_id BIGINT IDENTITY(1,1) NOT NULL,
    position_code NVARCHAR(20) NOT NULL,
    position_name NVARCHAR(100) NOT NULL,
    description NVARCHAR(MAX) NULL,
    is_management BIT NOT NULL,
    is_active BIT NOT NULL,
    created_at DATETIME2 NOT NULL,
    updated_at DATETIME2 NOT NULL,

    CONSTRAINT pk_job_position PRIMARY KEY (position_id),
    CONSTRAINT uq_job_position_code UNIQUE (position_code),
    CONSTRAINT uq_job_position_name UNIQUE (position_name)
);

CREATE TABLE approle (
    role_id BIGINT IDENTITY(1,1) NOT NULL,
    role_code NVARCHAR(30) NOT NULL,
    role_name NVARCHAR(100) NOT NULL,
    description NVARCHAR(MAX) NULL,
    is_active BIT NOT NULL,
    created_at DATETIME2 NOT NULL,
    updated_at DATETIME2 NOT NULL,

    CONSTRAINT pk_app_role PRIMARY KEY (role_id),
    CONSTRAINT uq_app_role_code UNIQUE (role_code),
    CONSTRAINT uq_app_role_name UNIQUE (role_name)
);

CREATE TABLE employee (
    employee_id BIGINT IDENTITY(1,1) NOT NULL,
    employee_code NVARCHAR(20) NOT NULL,
    full_name NVARCHAR(150) NOT NULL,
    gender NVARCHAR(10) NOT NULL,
    date_of_birth DATE NOT NULL,
    phone NVARCHAR(20) NOT NULL,
    email NVARCHAR(150) NOT NULL,
    citizen_id NVARCHAR(12) NOT NULL,
    address NVARCHAR(MAX) NOT NULL,
    avatar_path NVARCHAR(500) NULL,
    hire_date DATE NOT NULL,
    termination_date DATE NULL,
    employment_status NVARCHAR(30) NOT NULL,
    department_id BIGINT NOT NULL,
    position_id BIGINT NOT NULL,
    manager_id BIGINT NULL,
    tax_code NVARCHAR(12) NULL,
    social_insurance_number NVARCHAR(12) NULL,
    bank_account_number NVARCHAR(30) NULL,
    bank_name NVARCHAR(100) NULL,
    work_location NVARCHAR(255) NULL,
    created_at DATETIME2 NOT NULL,
    updated_at DATETIME2 NOT NULL,

    CONSTRAINT pk_employee PRIMARY KEY (employee_id),
    CONSTRAINT uq_employee_code UNIQUE (employee_code),
    CONSTRAINT uq_employee_phone UNIQUE (phone),
    CONSTRAINT uq_employee_email UNIQUE (email),
    CONSTRAINT uq_employee_citizen_id UNIQUE (citizen_id),
    CONSTRAINT fk_employee_department
        FOREIGN KEY (department_id) REFERENCES department (department_id),
    CONSTRAINT fk_employee_position
        FOREIGN KEY (position_id) REFERENCES jobposition (position_id),
    CONSTRAINT fk_employee_manager
        FOREIGN KEY (manager_id) REFERENCES employee (employee_id)
);

-- SQL Server UNIQUE constraints treat NULL differently from PostgreSQL.
-- Filtered indexes preserve PostgreSQL's behavior: only non-NULL values must be unique.
CREATE UNIQUE INDEX uq_employee_tax_code
    ON employee (tax_code)
    WHERE tax_code IS NOT NULL;

CREATE UNIQUE INDEX uq_employee_social_insurance_number
    ON employee (social_insurance_number)
    WHERE social_insurance_number IS NOT NULL;

CREATE UNIQUE INDEX uq_employee_bank_account
    ON employee (bank_name, bank_account_number)
    WHERE bank_name IS NOT NULL
      AND bank_account_number IS NOT NULL;

CREATE TABLE account (
    account_id BIGINT IDENTITY(1,1) NOT NULL,
    employee_id BIGINT NOT NULL,
    role_id BIGINT NOT NULL,
    username NVARCHAR(50) NOT NULL,
    password_hash NVARCHAR(500) NOT NULL,
    two_factor_enabled BIT NOT NULL,
    is_active BIT NOT NULL,
    failed_login_count INT NOT NULL,
    locked_until DATETIME2 NULL,
    last_login_at DATETIME2 NULL,
    created_at DATETIME2 NOT NULL,
    updated_at DATETIME2 NOT NULL,

    CONSTRAINT pk_account PRIMARY KEY (account_id),
    CONSTRAINT uq_account_employee UNIQUE (employee_id),
    CONSTRAINT uq_account_username UNIQUE (username),
    CONSTRAINT fk_account_employee
        FOREIGN KEY (employee_id) REFERENCES employee (employee_id),
    CONSTRAINT fk_account_role
        FOREIGN KEY (role_id) REFERENCES approle (role_id)
);

CREATE TABLE contract (
    contract_id BIGINT IDENTITY(1,1) NOT NULL,
    contract_code NVARCHAR(30) NOT NULL,
    employee_id BIGINT NOT NULL,
    contract_type NVARCHAR(30) NOT NULL,
    signed_date DATE NULL,
    start_date DATE NOT NULL,
    end_date DATE NULL,
    signed_by_employee_id BIGINT NULL,
    position_id BIGINT NOT NULL,
    basic_salary NUMERIC(15, 2) NOT NULL,
    probation_salary_rate NUMERIC(5, 2) NULL,
    working_location NVARCHAR(255) NOT NULL,
    contract_status NVARCHAR(20) NOT NULL,
    file_path NVARCHAR(MAX) NULL,
    note NVARCHAR(MAX) NULL,
    termination_date DATE NULL,
    termination_reason NVARCHAR(MAX) NULL,
    created_at DATETIME2 NOT NULL,
    updated_at DATETIME2 NOT NULL,

    CONSTRAINT pk_contract PRIMARY KEY (contract_id),
    CONSTRAINT uq_contract_code UNIQUE (contract_code),
    CONSTRAINT fk_contract_position
        FOREIGN KEY (position_id) REFERENCES jobposition (position_id),
    CONSTRAINT fk_contract_signed_by_employee
        FOREIGN KEY (signed_by_employee_id) REFERENCES employee (employee_id),
    CONSTRAINT fk_contract_employee
        FOREIGN KEY (employee_id) REFERENCES employee (employee_id)
);

CREATE TABLE attendance (
    attendance_id BIGINT IDENTITY(1,1) NOT NULL,
    employee_id BIGINT NOT NULL,
    work_date DATE NOT NULL,
    check_in_at DATETIME2 NULL,
    check_out_at DATETIME2 NULL,
    working_minutes INT NOT NULL,
    late_minutes INT NOT NULL,
    early_leave_minutes INT NOT NULL,
    overtime_minutes INT NOT NULL,
    attendance_status NVARCHAR(20) NOT NULL,
    note NVARCHAR(MAX) NULL,
    created_at DATETIME2 NOT NULL,
    updated_at DATETIME2 NOT NULL,

    CONSTRAINT pk_attendance PRIMARY KEY (attendance_id),
    CONSTRAINT uq_attendance_employee_date UNIQUE (employee_id, work_date),
    CONSTRAINT fk_attendance_employee
        FOREIGN KEY (employee_id) REFERENCES employee (employee_id)
);

CREATE TABLE leaverequest (
    leave_request_id BIGINT IDENTITY(1,1) NOT NULL,
    employee_id BIGINT NOT NULL,
    leave_type NVARCHAR(30) NOT NULL,
    start_date DATE NOT NULL,
    end_date DATE NOT NULL,
    requested_days NUMERIC(5, 2) NOT NULL,
    approved_days NUMERIC(5, 2) NULL,
    reason NVARCHAR(MAX) NOT NULL,
    leave_request_status NVARCHAR(20) NOT NULL,
    reviewed_by BIGINT NULL,
    reviewed_at DATETIME2 NULL,
    rejection_reason NVARCHAR(MAX) NULL,
    cancelled_at DATETIME2 NULL,
    created_at DATETIME2 NOT NULL,
    updated_at DATETIME2 NOT NULL,

    CONSTRAINT pk_leave_request PRIMARY KEY (leave_request_id),
    CONSTRAINT fk_leave_request_employee
        FOREIGN KEY (employee_id) REFERENCES employee (employee_id),
    CONSTRAINT fk_leave_request_reviewer
        FOREIGN KEY (reviewed_by) REFERENCES employee (employee_id)
);

CREATE TABLE salary (
    salary_id BIGINT IDENTITY(1,1) NOT NULL,
    employee_id BIGINT NOT NULL,
    salary_period DATE NOT NULL,
    standard_work_days NUMERIC(5, 2) NOT NULL,
    actual_work_days NUMERIC(5, 2) NOT NULL,
    paid_leave_days NUMERIC(5, 2) NOT NULL,
    basic_salary NUMERIC(15, 2) NOT NULL,
    allowance_amount NUMERIC(15, 2) NOT NULL,
    overtime_pay NUMERIC(15, 2) NOT NULL,
    reward_amount NUMERIC(15, 2) NOT NULL,
    discipline_deduction NUMERIC(15, 2) NOT NULL,
    insurance_deduction NUMERIC(15, 2) NOT NULL,
    tax_deduction NUMERIC(15, 2) NOT NULL,
    other_deduction NUMERIC(15, 2) NOT NULL,
    gross_salary NUMERIC(15, 2) NULL,
    net_salary NUMERIC(15, 2) NULL,
    approved_by BIGINT NULL,
    approved_at DATETIME2 NULL,
    payment_method NVARCHAR(20) NULL,
    payment_reference NVARCHAR(100) NULL,
    salary_status NVARCHAR(20) NOT NULL,
    payment_date DATE NULL,
    note NVARCHAR(MAX) NULL,
    created_at DATETIME2 NOT NULL,
    updated_at DATETIME2 NOT NULL,

    CONSTRAINT pk_salary PRIMARY KEY (salary_id),
    CONSTRAINT uq_salary_employee_period UNIQUE (employee_id, salary_period),
    CONSTRAINT fk_salary_employee
        FOREIGN KEY (employee_id) REFERENCES employee (employee_id),
    CONSTRAINT fk_salary_approved_by
        FOREIGN KEY (approved_by) REFERENCES employee (employee_id)
);

CREATE TABLE rewarddiscipline (
    reward_discipline_id BIGINT IDENTITY(1,1) NOT NULL,
    employee_id BIGINT NOT NULL,
    record_type NVARCHAR(20) NOT NULL,
    decision_code NVARCHAR(30) NOT NULL,
    title NVARCHAR(150) NOT NULL,
    reason NVARCHAR(MAX) NOT NULL,
    applied_salary_id BIGINT NULL,
    amount NUMERIC(15, 2) NOT NULL,
    decision_date DATE NOT NULL,
    effective_date DATE NOT NULL,
    reward_discipline_status NVARCHAR(20) NOT NULL,
    approved_by BIGINT NULL,
    approved_at DATETIME2 NULL,
    note NVARCHAR(MAX) NULL,
    created_at DATETIME2 NOT NULL,
    updated_at DATETIME2 NOT NULL,

    CONSTRAINT pk_reward_discipline PRIMARY KEY (reward_discipline_id),
    CONSTRAINT uq_reward_discipline_decision_code UNIQUE (decision_code),
    CONSTRAINT fk_reward_discipline_employee
        FOREIGN KEY (employee_id) REFERENCES employee (employee_id),
    CONSTRAINT fk_reward_discipline_approver
        FOREIGN KEY (approved_by) REFERENCES employee (employee_id),
    CONSTRAINT fk_reward_discipline_applied_salary
        FOREIGN KEY (applied_salary_id) REFERENCES salary (salary_id)
);

-- This foreign key is added last because department and employee reference each other.
ALTER TABLE department
ADD CONSTRAINT fk_department_manager_employee
    FOREIGN KEY (manager_employee_id)
    REFERENCES employee (employee_id);
