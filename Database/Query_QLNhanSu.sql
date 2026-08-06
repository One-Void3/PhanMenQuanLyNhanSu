-- =========================================================
-- Quy ước chung
-- Tên bảng: viết liền, chữ thường
-- Tên cột: snake_case
-- =========================================================
--  Bảng mối quan hệ trong 
--department       1 ─────── n employee
--job_position     1 ─────── n employee
--employee         0..n ─────── 0..1 employee manager_id

--role             1 ─────── n account
--employee         1 ───── 0..1 account

--employee         1 ─────── n contract
--employee         1 ─────── n attendance
--employee         1 ─────── n leave_request
--employee         1 ─────── n salary (Lương được tính theo kỳ)
--employee         1 ─────── n reward_discipline

--salary           1 ─────── n reward_discipline  applied_salary_id


-- =========================================================
-- 1. PHÒNG BAN
-- =========================================================
BEGIN;
create table Department(
    department_id BIGINT GENERATED ALWAYS AS IDENTITY,

    department_code VARCHAR(20)  NOT NULL,
    department_name VARCHAR(100) NOT NULL,
    description     TEXT,

    manager_employee_id BIGINT,
    department_email VARCHAR(150),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,

    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_department
        PRIMARY KEY (department_id),

    CONSTRAINT uq_department_code
        UNIQUE (department_code),

    CONSTRAINT uq_department_name
        UNIQUE (department_name),

    CONSTRAINT ck_department_code_not_blank
        CHECK (BTRIM(department_code) <> ''),

    CONSTRAINT ck_department_name_not_blank
        CHECK (BTRIM(department_name) <> ''),

    CONSTRAINT ck_department_email_format
        CHECK (
            department_email IS NULL
            OR department_email ~*
               '^[A-Z0-9._%+\-]+@[A-Z0-9.\-]+\.[A-Z]{2,63}$'
        ),

    CONSTRAINT ck_department_code_format
        CHECK (
            department_code ~ '^[A-Z]{2,8} - [0-9]{6}$'
        )
);
-- =========================================================
-- 2. CHỨC VỤ
-- =========================================================
create table JobPosition(
    position_id BIGINT GENERATED ALWAYS AS IDENTITY,

    position_code VARCHAR(20)  NOT NULL,
    position_name VARCHAR(100) NOT NULL,
    description   TEXT,

    is_management BOOLEAN NOT NULL DEFAULT FALSE,
    is_active     BOOLEAN NOT NULL DEFAULT TRUE,

    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_job_position
        PRIMARY KEY (position_id),

    CONSTRAINT uq_job_position_code
        UNIQUE (position_code),

    CONSTRAINT uq_job_position_name
        UNIQUE (position_name),

    CONSTRAINT ck_job_position_code_not_blank
        CHECK (BTRIM(position_code) <> ''),

    CONSTRAINT ck_job_position_name_not_blank
        CHECK (BTRIM(position_name) <> '')
);
-- =========================================================
-- 3. VAI TRÒ TRONG HỆ THỐNG.
-- =========================================================
create table AppRole(
    role_id BIGINT GENERATED ALWAYS AS IDENTITY,

    role_code  VARCHAR(30)  NOT NULL,
    role_name  VARCHAR(100) NOT NULL,
    description TEXT,

    is_active BOOLEAN NOT NULL DEFAULT TRUE,

    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_app_role
        PRIMARY KEY (role_id),

    CONSTRAINT uq_app_role_code
        UNIQUE (role_code),

    CONSTRAINT uq_app_role_name
        UNIQUE (role_name),

    CONSTRAINT ck_app_role_code_not_blank
        CHECK (BTRIM(role_code) <> ''),

    -- Role là mã kỹ thuật ổn định như ADMIN, HR, MANAGER, EMPLOYEE.
    CONSTRAINT ck_app_role_code_format
        CHECK (role_code ~ '^[A-Z][A-Z0-9_]{1,29}$'),

    CONSTRAINT ck_app_role_name_not_blank
        CHECK (BTRIM(role_name) <> '')

    -- Bắt buộc mã và tên phải khớp với nhau.
    CONSTRAINT ck_app_role_valid_pair
        CHECK
        ((role_code = 'ADMIN' AND role_name = 'Quản trị viên')
            OR (role_code = 'HR' AND role_name = 'Nhân sự')
            OR (role_code = 'MANAGER' AND role_name = 'Quản lý')
            OR (role_code = 'EMPLOYEE' AND role_name = 'Nhân viên')
        ),

    -- Không được vô hiệu hóa vai trò Admin.
    CONSTRAINT ck_app_role_admin_active
        CHECK
        (
            role_code <> 'ADMIN'
            OR is_active = TRUE
        )
);
-- =========================================================
-- 4. NHÂN VIÊN
-- =========================================================
create table Employee(
    employee_id BIGINT GENERATED ALWAYS AS IDENTITY,

    employee_code VARCHAR(20)  NOT NULL,
    full_name     VARCHAR(150) NOT NULL,

    gender       VARCHAR(10) NOT NULL,
    date_of_birth DATE        NOT NULL,

    phone      VARCHAR(20)  NOT NULL,
    email      VARCHAR(150) NOT NULL,
    citizen_id VARCHAR(12) NOT NULL, -- căn cước công dân

    address     TEXT NOT NULL,
    avatar_path VARCHAR(500),

    hire_date        DATE NOT NULL, -- ngày nhân viên bắt đầu làm việc
    termination_date DATE, -- ngày nghỉ việc

    employment_status VARCHAR(30) NOT NULL DEFAULT 'WORKING', -- trạng thái: làm việc, thử việc, tạm nghỉ, đã nghỉ việc

    department_id BIGINT NOT NULL,
    position_id   BIGINT NOT NULL,
    manager_id    BIGINT,

    tax_code VARCHAR(12), -- mã số thuế
    social_insurance_number VARCHAR(12), -- mã BHXH

    bank_account_number VARCHAR(30), -- số tài khoản ngân hàng
    bank_name VARCHAR(100),
    work_location   VARCHAR(255), -- địa điểm làm việc hiện tại của nhân viên

    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_employee
        PRIMARY KEY (employee_id),

    CONSTRAINT uq_employee_code
        UNIQUE (employee_code),

    CONSTRAINT uq_employee_phone
        UNIQUE (phone),

    CONSTRAINT uq_employee_email
        UNIQUE (email),

    CONSTRAINT uq_employee_citizen_id
        UNIQUE (citizen_id),

    CONSTRAINT uq_employee_tax_code
        UNIQUE (tax_code),

    CONSTRAINT uq_employee_bank_account
        UNIQUE (bank_name, bank_account_number),

	CONSTRAINT uq_employee_social_insurance_number
    	UNIQUE (social_insurance_number),

    --"Tạo một khóa ngoại tên là fk_employee_department, liên kết cột department_id của bảng Employee đến cột department_id của bảng Department. Ràng buộc này chặn thao tác xóa bản ghi phòng ban trong bảng Department nếu phòng ban đó đang chứa nhân viên."
    CONSTRAINT fk_employee_department
        FOREIGN KEY (department_id)
        REFERENCES Department (department_id)
        ON DELETE RESTRICT, 

    CONSTRAINT fk_employee_position
        FOREIGN KEY (position_id)
        REFERENCES JobPosition (position_id)
        ON DELETE RESTRICT,

    CONSTRAINT fk_employee_manager
        FOREIGN KEY (manager_id)
        REFERENCES employee (employee_id)
        ON DELETE SET NULL,

    CONSTRAINT ck_employee_phone_format
        CHECK (
            phone ~ '^0[35789][0-9]{8}$'
        ),

    CONSTRAINT ck_employee_bank_information
        CHECK (
            (
                bank_name IS NULL
                AND bank_account_number IS NULL
            )
            OR
            (
                bank_name IS NOT NULL
                AND BTRIM(bank_name) <> ''
                AND bank_account_number IS NOT NULL
                AND BTRIM(bank_account_number) <> ''
            )
        ),

    CONSTRAINT ck_employee_bank_account_number_format
        CHECK (
            bank_account_number IS NULL
            OR bank_account_number ~ '^[0-9]{6,20}$'
        ),

    CONSTRAINT ck_employee_not_own_manager
        CHECK (manager_id IS NULL OR manager_id <> employee_id),

    CONSTRAINT ck_employee_code_not_blank
        CHECK (BTRIM(employee_code) <> ''),

    CONSTRAINT ck_employee_full_name_not_blank
        CHECK (BTRIM(full_name) <> ''),

    CONSTRAINT ck_employee_phone_not_blank
        CHECK (BTRIM(phone) <> ''),

    CONSTRAINT ck_employee_email_not_blank
        CHECK (BTRIM(email) <> ''),

    CONSTRAINT ck_employee_citizen_id_not_blank
        CHECK (BTRIM(citizen_id) <> ''),

    CONSTRAINT ck_employee_gender
        CHECK (
            gender IN ('MALE', 'FEMALE')
        ),

    CONSTRAINT ck_employee_status
        CHECK (
            employment_status IN (
                'PROBATION', -- thử việc
                'WORKING', -- đang làm việc
                'ON_LEAVE', -- nghỉ phép
                'RESIGNED' -- đã nghỉ làm việc 
            )
        ),

    CONSTRAINT ck_employee_hire_after_birth
        CHECK (hire_date > date_of_birth),

    CONSTRAINT ck_employee_termination_date
        CHECK (
            termination_date IS NULL
            OR termination_date >= hire_date
        ),
    CONSTRAINT ck_employee_email_format
        CHECK (
            email ~*
            '^[A-Z0-9._%+\-]+@[A-Z0-9.\-]+\.[A-Z]{2,63}$'
        ),
    CONSTRAINT ck_employee_citizen_id_format
        CHECK (
            citizen_id ~ '^[0-9]{12}$'
        ),
    CONSTRAINT ck_employee_tax_code_format
        CHECK (
            tax_code IS NULL
            OR tax_code ~ '^[0-9]{10}$'
            OR tax_code = citizen_id
        ),
    CONSTRAINT ck_employee_social_insurance_number_format
        CHECK (
            social_insurance_number IS NULL
            OR social_insurance_number ~ '^[0-9]{10}$'
            OR social_insurance_number = citizen_id
        ),
    CONSTRAINT ck_employee_avatar_path_format
        CHECK (
            avatar_path IS NULL
            OR avatar_path ~*
               '^avatars/([a-z0-9_-]+/)*[a-z0-9_-]+\.(jpg|jpeg|png|webp)$'
        )
);

-- =========================================================
-- 5. TÀI KHOẢN ĐĂNG NHẬP
-- Một nhân viên có tối đa một tài khoản.
-- =========================================================
create table Account(
    account_id BIGINT GENERATED ALWAYS AS IDENTITY,

    employee_id BIGINT NOT NULL,
    role_id     BIGINT NOT NULL,

    username      VARCHAR(50) NOT NULL,
    password_hash VARCHAR(500) NOT NULL,

	two_factor_enabled BOOLEAN NOT NULL DEFAULT FALSE, -- xác thực bước 2

    is_active          BOOLEAN NOT NULL DEFAULT TRUE, -- cấp phép cho tài khoản đăng nhập
    failed_login_count INTEGER NOT NULL DEFAULT 0, -- đếm số lần đăng nhập sai

    locked_until TIMESTAMPTZ, -- khóa quyền đăng nhập của tài khoản đó trong một khoản thời gian cụ thể
    last_login_at TIMESTAMPTZ, -- thời điểm đăng nhập thành công gần nhất

    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_account
        PRIMARY KEY (account_id),

    CONSTRAINT uq_account_employee
        UNIQUE (employee_id),

    CONSTRAINT uq_account_username
        UNIQUE (username),

    CONSTRAINT fk_account_employee
        FOREIGN KEY (employee_id)
        REFERENCES employee (employee_id)
        ON DELETE RESTRICT,

    CONSTRAINT fk_account_role
        FOREIGN KEY (role_id)
        REFERENCES AppRole (role_id)
        ON DELETE RESTRICT,

    CONSTRAINT ck_account_username_not_blank
        CHECK (BTRIM(username) <> ''),

    CONSTRAINT ck_account_password_hash_format
	    CHECK (
	        CHAR_LENGTH(password_hash) BETWEEN 60 AND 500
	        AND password_hash !~ '[[:space:]]'
	    ),

    CONSTRAINT ck_account_failed_login_count
        CHECK (failed_login_count >= 0)
);

-- =========================================================
-- 6. HỢP ĐỒNG LAO ĐỘNG
-- Một nhân viên có thể có nhiều hợp đồng theo thời gian.
-- =========================================================
create table Contract(
    contract_id BIGINT GENERATED ALWAYS AS IDENTITY,

    contract_code VARCHAR(30) NOT NULL,
    employee_id   BIGINT      NOT NULL, -- nhân viên sở hữu hợp đồng

    contract_type VARCHAR(30) NOT NULL, -- loại hợp đồng

    signed_date DATE , -- ngày 2 bên ký hợp động
    start_date  DATE NOT NULL, -- ngày bắt đầu có hiệu lực
    end_date    DATE, -- ngày hết hạn

	signed_by_employee_id BIGINT,-- đại diện công ty ký duyệt hợp đồng, cho phép NULL khi hợp đồng còn ở trạng thái DRAFT.

	position_id BIGINT NOT NULL, -- chức vụ của người lao động tại thời điểm ký hợp đồng
    basic_salary NUMERIC(15, 2) NOT NULL, -- lương thỏa thuận
	probation_salary_rate NUMERIC(5, 2), -- tỷ lệ phần trăm hưởng lương thử việc của nhân viên so với mức lương cơ sở (basic_salary) ghi trên hợp đồng

	working_location VARCHAR(255) NOT NULL, -- địa điểm làm việc được thỏa thuận trong hợp đồng
	contract_status VARCHAR(20) NOT NULL DEFAULT 'DRAFT',

    file_path TEXT, -- đường dẫn pdf của hợp đồng lao động
    note TEXT,
	
	termination_date DATE, -- ngày chấm dứt hợp đồng
	termination_reason TEXT, -- lý do chấm dứt

    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_contract
        PRIMARY KEY (contract_id),

    CONSTRAINT uq_contract_code
        UNIQUE (contract_code),

	CONSTRAINT fk_contract_position
	    FOREIGN KEY (position_id)
	    REFERENCES jobposition(position_id)
	    ON DELETE RESTRICT,

	CONSTRAINT fk_contract_signed_by_employee
	    FOREIGN KEY (signed_by_employee_id)
	    REFERENCES employee(employee_id)
	    ON DELETE RESTRICT,

    CONSTRAINT fk_contract_employee
        FOREIGN KEY (employee_id)
        REFERENCES employee (employee_id)
        ON DELETE RESTRICT,

    CONSTRAINT ck_contract_code_not_blank
        CHECK (BTRIM(contract_code) <> ''),

	CONSTRAINT ck_contract_signer_not_employee
	    CHECK (
	        signed_by_employee_id IS NULL
	        OR signed_by_employee_id <> employee_id
	    ),

	CONSTRAINT ck_contract_working_location_not_blank
	    CHECK (
	        BTRIM(working_location) <> ''
	    ),

	CONSTRAINT ck_contract_termination_information
	    CHECK (
	        (
	            contract_status = 'TERMINATED'
	            AND termination_date IS NOT NULL
	            AND termination_reason IS NOT NULL
	            AND BTRIM(termination_reason) <> ''
	        )
	        OR
	        (
	            contract_status <> 'TERMINATED'
	            AND termination_date IS NULL
	            AND termination_reason IS NULL
	        )
	    ),

	CONSTRAINT ck_contract_signing_information
	    CHECK (
	        (
	            signed_date IS NULL
	            AND signed_by_employee_id IS NULL
	        )
	        OR
	        (
	            signed_date IS NOT NULL
	            AND signed_by_employee_id IS NOT NULL
	        )
	    ),

	CONSTRAINT ck_contract_probation_salary_rate
	    CHECK (
	        (
	            contract_type = 'PROBATION'
	            AND probation_salary_rate IS NOT NULL
	            AND probation_salary_rate > 0
	            AND probation_salary_rate <= 100
	        )
	        OR
	        (
	            contract_type <> 'PROBATION'
	            AND probation_salary_rate IS NULL
	        )
	    ),

	CONSTRAINT ck_contract_termination_date_range
	    CHECK (
	        termination_date IS NULL
	        OR
	        (
	            termination_date >= start_date
	            AND
	            (
	                end_date IS NULL
	                OR termination_date <= end_date
	            )
	        )
	    ),
	
	CONSTRAINT ck_contract_signed_status
	    CHECK (
	        contract_status NOT IN (
	            'ACTIVE',
	            'EXPIRED',
	            'TERMINATED'
	        )
	        OR
	        (
	            signed_date IS NOT NULL
	            AND signed_by_employee_id IS NOT NULL
	        )
	    ),
		
    CONSTRAINT ck_contract_type
        CHECK (
            contract_type IN (
                'PROBATION', -- thử việc
                'FIXED_TERM', -- có thời hạn
                'INDEFINITE' -- vô thời hạn
            )
        ),

    CONSTRAINT ck_contract_status
        CHECK (
            contract_status IN (
                'DRAFT',       -- Dự thảo
                'ACTIVE',      -- Đang hiệu lực
                'EXPIRED',     -- Hết hạn
                'TERMINATED',  -- Chấm dứt trước hạn
                'CANCELLED'    -- Hủy bỏ
            )
        ),

    CONSTRAINT ck_contract_basic_salary
        CHECK (basic_salary > 0),

    CONSTRAINT ck_contract_date_range
        CHECK (
            end_date IS NULL
            OR end_date >= start_date
        ),

    CONSTRAINT ck_contract_end_date_by_type
	    CHECK (
	        (
	            contract_type = 'INDEFINITE'
	            AND end_date IS NULL
	        )
	        OR
	        (
	            contract_type IN ('PROBATION', 'FIXED_TERM')
	            AND end_date IS NOT NULL
	        )
	    )
);

-- =========================================================
-- 7. CHẤM CÔNG
-- Một nhân viên chỉ có một bản tổng hợp chấm công mỗi ngày.
-- =========================================================
create table Attendance(
    attendance_id BIGINT GENERATED ALWAYS AS IDENTITY,

    employee_id BIGINT NOT NULL,
    work_date   DATE   NOT NULL, -- Xác định ca làm việc đó tính cho ngày công nào trong tháng để tính lương.

    check_in_at  TIMESTAMPTZ, -- Ghi lại chính xác thời điểm nhân viên quẹt thẻ/điểm danh
    check_out_at TIMESTAMPTZ, -- Ghi lại thời điểm nhân viên kết thúc làm việc trong ngày

    working_minutes     INTEGER NOT NULL DEFAULT 0, -- tổng số phút làm việc
    late_minutes        INTEGER NOT NULL DEFAULT 0, -- số phút đi muộn
    early_leave_minutes INTEGER NOT NULL DEFAULT 0, -- số phút về sớm
    overtime_minutes    INTEGER NOT NULL DEFAULT 0, -- số phút tăng ca

    attendance_status VARCHAR(20) NOT NULL DEFAULT 'PRESENT',

    note TEXT,

    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_attendance
        PRIMARY KEY (attendance_id),

    CONSTRAINT uq_attendance_employee_date
        UNIQUE (employee_id, work_date),

    CONSTRAINT fk_attendance_employee
        FOREIGN KEY (employee_id)
        REFERENCES employee (employee_id)
        ON DELETE RESTRICT,

    CONSTRAINT ck_attendance_status
        CHECK (
            attendance_status IN (
                'PRESENT', -- có mặt
                'ABSENT', -- vằng mặt
                'LATE', -- đến muộn
                'LEAVE', -- nghỉ phép
                'HOLIDAY', -- nghỉ lễ
                'REMOTE' -- làm việc từ xa
            )
        ),

    CONSTRAINT ck_attendance_time_range
        CHECK (
            check_out_at IS NULL
            OR (
                check_in_at IS NOT NULL
                AND check_out_at >= check_in_at
            )
        ),

    CONSTRAINT ck_attendance_working_minutes
        CHECK (working_minutes >= 0),

    CONSTRAINT ck_attendance_late_minutes
        CHECK (late_minutes >= 0),

    CONSTRAINT ck_attendance_early_leave_minutes
        CHECK (early_leave_minutes >= 0),

    CONSTRAINT ck_attendance_overtime_minutes
        CHECK (overtime_minutes >= 0)
);

-- =========================================================
-- 8. ĐƠN NGHỈ PHÉP
-- employee_id: người tạo đơn
-- reviewed_by: người duyệt đơn
-- =========================================================
create table LeaveRequest(
    leave_request_id BIGINT GENERATED ALWAYS AS IDENTITY,

    employee_id BIGINT NOT NULL,

    leave_type VARCHAR(30) NOT NULL,

    start_date DATE NOT NULL,
    end_date   DATE NOT NULL,

    requested_days NUMERIC(5, 2) NOT NULL, -- số ngày nhân viên đề nghị nghỉ
	approved_days  NUMERIC(5, 2), -- số ngày người duyệt thực tế chấp nhận

    reason TEXT NOT NULL,

    leave_request_status VARCHAR(20) NOT NULL DEFAULT 'PENDING',

    reviewed_by BIGINT, -- người xử lý 
    reviewed_at TIMESTAMPTZ,

    rejection_reason TEXT, -- lý do từ chối
	cancelled_at TIMESTAMPTZ, -- thời điểm nhân viên hủy đơn nghỉ phép

    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_leave_request
        PRIMARY KEY (leave_request_id),

    CONSTRAINT fk_leave_request_employee
        FOREIGN KEY (employee_id)
        REFERENCES employee (employee_id)
        ON DELETE RESTRICT,

    CONSTRAINT fk_leave_request_reviewer
        FOREIGN KEY (reviewed_by)
        REFERENCES employee (employee_id)
        ON DELETE RESTRICT,

    CONSTRAINT ck_leave_request_type
        CHECK (
            leave_type IN (
                'ANNUAL', -- nghỉ hằng năm (vẫn tính lương)
                'SICK', -- nghỉ bệnh dùng để nhận tiền BHXH
                'UNPAID', -- nghỉ không lương
                'PERSONAL' -- nghỉ vì lý do cá nhân
            )
        ),

    CONSTRAINT ck_leave_request_status
        CHECK (
            leave_request_status IN (
                'PENDING', -- chờ xử lý
                'APPROVED', -- duyệt nghỉ
                'REJECTED', -- từ chối
                'CANCELLED' -- đã hủy
            )
        ),

    CONSTRAINT ck_leave_request_date_range
        CHECK (end_date >= start_date),

    CONSTRAINT ck_leave_request_requested_days
	    CHECK (
	        requested_days > 0
	        AND requested_days <= (end_date - start_date + 1)
	    ),

    CONSTRAINT ck_leave_request_reason_not_blank
        CHECK (BTRIM(reason) <> ''),

    CONSTRAINT ck_leave_request_status_information
	    CHECK (
	        -- Đơn đang chờ xử lý.
	        (
	            leave_request_status = 'PENDING'
	            AND reviewed_by IS NULL
	            AND reviewed_at IS NULL
	            AND approved_days IS NULL
	            AND rejection_reason IS NULL
	            AND cancelled_at IS NULL
	        )
	
	        OR
	
	        -- Đơn đã được duyệt.
	        (
	            leave_request_status = 'APPROVED'
	            AND reviewed_by IS NOT NULL
	            AND reviewed_at IS NOT NULL
	            AND approved_days IS NOT NULL
	            AND rejection_reason IS NULL
	            AND cancelled_at IS NULL
	        )
	
	        OR
	
	        -- Đơn bị từ chối.
	        (
	            leave_request_status = 'REJECTED'
	            AND reviewed_by IS NOT NULL
	            AND reviewed_at IS NOT NULL
	            AND approved_days IS NULL
	            AND rejection_reason IS NOT NULL
	            AND BTRIM(rejection_reason) <> ''
	            AND cancelled_at IS NULL
	        )
	
	        OR
	
	        -- Đơn bị hủy.
	        (
	            leave_request_status = 'CANCELLED'
	            AND cancelled_at IS NOT NULL
	            AND rejection_reason IS NULL
	            AND (
	                -- Hủy trước khi được duyệt.
	                (
	                    reviewed_by IS NULL
	                    AND reviewed_at IS NULL
	                    AND approved_days IS NULL
	                )
	
	                OR
	
	                -- Hủy sau khi đã được duyệt.
	                (
	                    reviewed_by IS NOT NULL
	                    AND reviewed_at IS NOT NULL
	                    AND approved_days IS NOT NULL
	                )
	            )
	        )
	    ),

	CONSTRAINT ck_leave_request_approved_days
	    CHECK (
	        approved_days IS NULL
	        OR (
	            approved_days > 0
	            AND approved_days <= requested_days
	        )
	    ),
	
	CONSTRAINT ck_leave_request_reviewed_at
	    CHECK (
	        reviewed_at IS NULL
	        OR reviewed_at >= created_at
	    ),

	CONSTRAINT ck_leave_request_cancelled_at
	    CHECK (
	        cancelled_at IS NULL
	        OR cancelled_at >= created_at
	    ),
	-- người tạo không tự duyệt đơn của chính mình
	CONSTRAINT ck_leave_request_reviewer_not_employee
	    CHECK (
	        reviewed_by IS NULL
	        OR reviewed_by <> employee_id
	    )
);
-- =========================================================
-- 9. BẢNG LƯƠNG
-- Một nhân viên chỉ có một bảng lương trong một kỳ.
-- salary_period lưu ngày đầu tiên của tháng.
-- Ví dụ: 2026-07-01 đại diện tháng 07/2026.
-- =========================================================
create table Salary(
    salary_id BIGINT GENERATED ALWAYS AS IDENTITY,

    employee_id  BIGINT NOT NULL,
    salary_period DATE   NOT NULL, -- kỳ trả lương
	
	standard_work_days NUMERIC(5, 2) NOT NULL,-- Số ngày công chuẩn trong kỳ lương.
	actual_work_days NUMERIC(5, 2) NOT NULL DEFAULT 0,-- Số ngày nhân viên thực tế làm việc.
	paid_leave_days NUMERIC(5, 2) NOT NULL DEFAULT 0,-- Số ngày nghỉ vẫn được hưởng lương.

    basic_salary     NUMERIC(15, 2) NOT NULL,
    allowance_amount NUMERIC(15, 2) NOT NULL DEFAULT 0, -- tổng tiền phụ cấp
    overtime_pay     NUMERIC(15, 2) NOT NULL DEFAULT 0, -- tiền tăng ca
    
	reward_amount NUMERIC(15, 2) NOT NULL DEFAULT 0,-- tổng tiền thưởng được cộng
	discipline_deduction NUMERIC(15, 2) NOT NULL DEFAULT 0, -- tổng tiền kỷ luật được khấu trừ khỏi bảng lương
		  
    insurance_deduction  NUMERIC(15, 2) NOT NULL DEFAULT 0, -- khấu trừ tiền bảo hiểm
    tax_deduction        NUMERIC(15, 2) NOT NULL DEFAULT 0, -- thuế thu nhập cá nhân
    other_deduction      NUMERIC(15, 2) NOT NULL DEFAULT 0, -- các khoản khấu trừ khác

	gross_salary NUMERIC(15, 2) -- tổng thu nhập trước khấu trừ
	    GENERATED ALWAYS AS
	    (
	        ROUND(
	            basic_salary
	            * (actual_work_days + paid_leave_days)
	            / NULLIF(standard_work_days, 0),
	            2
	        )
	        + allowance_amount
	        + overtime_pay
	        + reward_amount
	    ) STORED,

	net_salary NUMERIC(15, 2) -- lương thực nhận được sau khi khấu trừ
	    GENERATED ALWAYS AS
	    (
	        ROUND(
	            basic_salary
	            * (actual_work_days + paid_leave_days)
	            / NULLIF(standard_work_days, 0),
	            2
	        )
	        + allowance_amount
	        + overtime_pay
	        + reward_amount
	        - discipline_deduction
	        - insurance_deduction
	        - tax_deduction
	        - other_deduction
	    ) STORED,

	
	approved_by BIGINT, -- Nhân viên duyệt bảng lương.	
	approved_at TIMESTAMPTZ, -- Thời điểm duyệt bảng lương.
	payment_method VARCHAR(20), -- Phương thức thanh toán thực tế.
	
	payment_reference VARCHAR(100),-- Mã giao dịch, dùng khi chuyển khoản.
    salary_status VARCHAR(20) NOT NULL DEFAULT 'DRAFT',

    payment_date DATE, -- ngày thanh toán lương 
    note         TEXT,

    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_salary
        PRIMARY KEY (salary_id),

    CONSTRAINT uq_salary_employee_period
        UNIQUE (employee_id, salary_period),

    CONSTRAINT fk_salary_employee
        FOREIGN KEY (employee_id)
        REFERENCES employee (employee_id)
        ON DELETE RESTRICT,

	CONSTRAINT fk_salary_approved_by
	    FOREIGN KEY (approved_by)
	    REFERENCES employee(employee_id)
	    ON DELETE RESTRICT,

    CONSTRAINT ck_salary_period_first_day
        CHECK (
            EXTRACT(DAY FROM salary_period) = 1
        ),

    CONSTRAINT ck_salary_status
        CHECK (
            salary_status IN (
                'DRAFT', -- Dự thảo
                'APPROVED', -- Đã duyệt
                'PAID', -- Đã thanh toán
                'CANCELLED' -- Đã hủy
            )
        ),

    CONSTRAINT ck_salary_basic_salary
        CHECK (basic_salary >= 0),

    CONSTRAINT ck_salary_allowance
        CHECK (allowance_amount >= 0),

    CONSTRAINT ck_salary_overtime_pay
        CHECK (overtime_pay >= 0),

    CONSTRAINT ck_salary_reward
        CHECK (reward_amount >= 0),

    CONSTRAINT ck_salary_discipline
        CHECK (discipline_deduction >= 0),

    CONSTRAINT ck_salary_insurance
        CHECK (insurance_deduction >= 0),

    CONSTRAINT ck_salary_tax
        CHECK (tax_deduction >= 0),

    CONSTRAINT ck_salary_other_deduction
        CHECK (other_deduction >= 0),

    CONSTRAINT ck_salary_net_nonnegative
	    CHECK (
	        ROUND(
	            basic_salary
	            * (actual_work_days + paid_leave_days)
	            / NULLIF(standard_work_days, 0),
	            2
	        )
	        + allowance_amount
	        + overtime_pay
	        + reward_amount
	        >=
	        discipline_deduction
	        + insurance_deduction
	        + tax_deduction
	        + other_deduction
	    ),

	-- Nhân viên không được tự duyệt bảng lương của chính mình.
	CONSTRAINT ck_salary_approver_not_employee
	    CHECK (
	        approved_by IS NULL
	        OR approved_by <> employee_id
	    ),

	CONSTRAINT ck_salary_standard_work_days
	    CHECK (
	        standard_work_days > 0
	        AND standard_work_days <= 31
	    ),
	
	CONSTRAINT ck_salary_actual_work_days
	    CHECK (
	        actual_work_days >= 0
	    ),
	
	CONSTRAINT ck_salary_paid_leave_days
	    CHECK (
	        paid_leave_days >= 0
	    ),
	
	CONSTRAINT ck_salary_total_payable_days
	    CHECK (
	        actual_work_days + paid_leave_days
	        <= standard_work_days
	    ),

	CONSTRAINT ck_salary_approval_pair
	    CHECK (
	        (
	            approved_by IS NULL
	            AND approved_at IS NULL
	        )
	        OR
	        (
	            approved_by IS NOT NULL
	            AND approved_at IS NOT NULL
	        )
	    ),

	CONSTRAINT ck_salary_approval_status
	    CHECK (
	        -- Bản nháp chưa được duyệt.
	        (
	            salary_status = 'DRAFT'
	            AND approved_by IS NULL
	            AND approved_at IS NULL
	        )
	
	        OR
	
	        -- Đã duyệt hoặc đã trả lương phải có người duyệt.
	        (
	            salary_status IN ('APPROVED', 'PAID')
	            AND approved_by IS NOT NULL
	            AND approved_at IS NOT NULL
	        )
	
	        OR
	
	        -- Bảng lương có thể bị hủy trước hoặc sau khi duyệt.
	        (
	            salary_status = 'CANCELLED'
	        )
	    ),

	CONSTRAINT ck_salary_approved_at
	    CHECK (
	        approved_at IS NULL
	        OR approved_at >= created_at
	    ),

	CONSTRAINT ck_salary_payment_method
	    CHECK (
	        payment_method IS NULL
	        OR payment_method IN (
	            'CASH',
	            'BANK_TRANSFER'
	        )
	    ),

	CONSTRAINT ck_salary_payment_information
	    CHECK (
	        (
	            salary_status = 'PAID'
	            AND payment_date IS NOT NULL
	            AND payment_method IS NOT NULL
	        )
	        OR
	        (
	            salary_status <> 'PAID'
	            AND payment_date IS NULL
	            AND payment_method IS NULL
	            AND payment_reference IS NULL
	        )
	    ),

	CONSTRAINT ck_salary_payment_reference
	    CHECK (
	        (
	            payment_method IS NULL
	            AND payment_reference IS NULL
	        )
	        OR
	        (
	            payment_method = 'CASH'
	            AND payment_reference IS NULL
	        )
	        OR
	        (
	            payment_method = 'BANK_TRANSFER'
	            AND payment_reference IS NOT NULL
	            AND BTRIM(payment_reference) <> ''
	        )
	    ),

	CONSTRAINT ck_salary_payment_date_order
	    CHECK (
	        payment_date IS NULL
	        OR (
	            payment_date >= salary_period
	            AND approved_at IS NOT NULL
	            AND payment_date >= approved_at::DATE
	        )
	    )
);
-- =========================================================
-- 10. KHEN THƯỞNG / KỶ LUẬT
-- amount luôn là số dương.
-- record_type quyết định cộng hay trừ khi tính lương.
-- =========================================================
create table RewardDiscipline(
    reward_discipline_id BIGINT GENERATED ALWAYS AS IDENTITY,

    employee_id BIGINT NOT NULL,

    record_type  VARCHAR(20) NOT NULL, -- loại : thường hoặc kỷ luật
    decision_code VARCHAR(30) NOT NULL, -- số quyết định, phục vụ in và tìm kiếm.

    title  VARCHAR(150) NOT NULL, -- tiêu đề quyết định
    reason TEXT         NOT NULL, -- lý do thưởng hoặc phạt
	applied_salary_id BIGINT, -- xác định kỳ lương

   	amount NUMERIC(15, 2) NOT NULL, -- tiền thưởng hoặc tiền kỷ luật

    decision_date DATE NOT NULL, -- ngày ban hành quyết định
    effective_date DATE NOT NULL, -- ngày hiệu lực

    reward_discipline_status VARCHAR(20) NOT NULL DEFAULT 'DRAFT',

    approved_by BIGINT, -- người kiểm duyệt
    approved_at TIMESTAMPTZ, -- thời điểm duyệt

    note TEXT,

    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT pk_reward_discipline
        PRIMARY KEY (reward_discipline_id),

    CONSTRAINT uq_reward_discipline_decision_code
        UNIQUE (decision_code),

    CONSTRAINT fk_reward_discipline_employee
        FOREIGN KEY (employee_id)
        REFERENCES employee (employee_id)
        ON DELETE RESTRICT,

    CONSTRAINT fk_reward_discipline_approver
	    FOREIGN KEY (approved_by)
	    REFERENCES employee(employee_id)
	    ON DELETE RESTRICT,

	CONSTRAINT fk_reward_discipline_applied_salary
	    FOREIGN KEY (applied_salary_id)
	    REFERENCES salary(salary_id)
	    ON DELETE RESTRICT,

    CONSTRAINT ck_reward_discipline_type
        CHECK (
            record_type IN ('REWARD', 'DISCIPLINE')
        ),

    CONSTRAINT ck_reward_discipline_status
        CHECK (
            reward_discipline_status IN (
                'DRAFT',
                'APPROVED',
                'APPLIED',
                'CANCELLED'
            )
        ),

    CONSTRAINT ck_reward_discipline_decision_code
        CHECK (BTRIM(decision_code) <> ''),

    CONSTRAINT ck_reward_discipline_title
        CHECK (BTRIM(title) <> ''),

    CONSTRAINT ck_reward_discipline_reason
        CHECK (BTRIM(reason) <> ''),

    CONSTRAINT ck_reward_discipline_amount
        CHECK (amount > 0),

    CONSTRAINT ck_reward_discipline_effective_date
        CHECK (effective_date >= decision_date),

	CONSTRAINT ck_reward_discipline_approval_pair
	    CHECK (
	        (
	            approved_by IS NULL
	            AND approved_at IS NULL
	        )
	        OR
	        (
	            approved_by IS NOT NULL
	            AND approved_at IS NOT NULL
	        )
	    ),

	CONSTRAINT ck_reward_discipline_status_information
	    CHECK (
	        -- Bản nháp chưa được duyệt và chưa áp dụng.
	        (
	            reward_discipline_status = 'DRAFT'
	            AND approved_by IS NULL
	            AND approved_at IS NULL
	            AND applied_salary_id IS NULL
	        )
	
	        OR
	
	        -- Đã duyệt nhưng chưa đưa vào bảng lương.
	        (
	            reward_discipline_status = 'APPROVED'
	            AND approved_by IS NOT NULL
	            AND approved_at IS NOT NULL
	            AND applied_salary_id IS NULL
	        )
	
	        OR
	
	        -- Đã áp dụng vào bảng lương.
	        (
	            reward_discipline_status = 'APPLIED'
	            AND approved_by IS NOT NULL
	            AND approved_at IS NOT NULL
	            AND applied_salary_id IS NOT NULL
	        )
	
	        OR
	
	        -- Đã hủy trước khi áp dụng.
	        (
	            reward_discipline_status = 'CANCELLED'
	            AND applied_salary_id IS NULL
	        )
	    ),
		
	CONSTRAINT ck_reward_discipline_approver_not_employee
	    CHECK (
	        approved_by IS NULL
	        OR approved_by <> employee_id
	    ),
		
	CONSTRAINT ck_reward_discipline_approved_at
	    CHECK (
	        approved_at IS NULL
	        OR approved_at >= created_at
	    )
);
-- =========================================================
-- Nơi viết ALTER cho Table
-- =========================================================
-- Bổ sung khóa ngoại vòng sau khi employee đã được tạo.
ALTER TABLE Department
ADD CONSTRAINT fk_department_manager_employee
    FOREIGN KEY (manager_employee_id)
    REFERENCES employee (employee_id)
    ON DELETE SET NULL;

ALTER TABLE Approle
ADD CONSTRAINT ck_app_role_allowed_code
    CHECK (
        role_code IN (
            'ADMIN',
            'HR',
            'MANAGER',
            'EMPLOYEE'
        )
    );


-- =========================================================
-- TẠM THỜI CHO PHÉP LƯU MẬT KHẨU CHƯA BĂM
-- =========================================================
ALTER TABLE account
DROP CONSTRAINT IF EXISTS ck_account_password_hash_format;

ALTER TABLE account
DROP CONSTRAINT IF EXISTS ck_account_password_hash_not_blank;

ALTER TABLE account
ADD CONSTRAINT ck_account_password_hash_not_blank
CHECK (
    BTRIM(password_hash) <> ''
);

/*
ALTER TABLE account
DROP CONSTRAINT ck_account_password_hash_not_blank;

ALTER TABLE account
ADD CONSTRAINT ck_account_password_hash_format
CHECK (
    CHAR_LENGTH(password_hash) BETWEEN 60 AND 500
    AND password_hash !~ '[[:space:]]'
);*/

-- Chỉ khôi phục ràng buộc sau khi truy vấn trên trả về 0 dòng.
ALTER TABLE account
DROP CONSTRAINT IF EXISTS ck_account_password_hash_format;

ALTER TABLE account
ADD CONSTRAINT ck_account_password_hash_format
CHECK
(
    CHAR_LENGTH(password_hash) BETWEEN 60 AND 500
    AND password_hash !~ '[[:space:]]'
);
COMMIT;


SELECT
    account_id,
    username,
    CHAR_LENGTH(password_hash) AS password_length,
    password_hash ~ '[[:space:]]' AS contains_whitespace,
    CASE
        WHEN password_hash LIKE 'PBKDF2-SHA256$%'
            THEN 'PBKDF2'
        ELSE 'Dữ liệu cũ/chưa băm'
    END AS password_format
FROM account
WHERE CHAR_LENGTH(password_hash) NOT BETWEEN 60 AND 500
   OR password_hash ~ '[[:space:]]'
ORDER BY account_id;

SELECT
    account_id,
    username,
    CHAR_LENGTH(password_hash) AS password_length,
    CASE
        WHEN password_hash LIKE 'PBKDF2-SHA256$%'
            THEN 'Đã chuyển'
        ELSE 'Chưa chuyển'
    END AS migration_status
FROM account
ORDER BY account_id;