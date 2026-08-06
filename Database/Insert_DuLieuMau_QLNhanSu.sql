BEGIN;

-- insert bảng department
INSERT INTO department
(
    department_code,
    department_name,
    description,
    manager_employee_id,
    department_email,
    is_active,
    created_at,
    updated_at
)
VALUES
(
    'GD - 000001',
    'Ban Giám đốc',
    'Điều hành, quản lý và định hướng hoạt động của doanh nghiệp.',
    NULL,
    'bangiamdoc@hrm-demo.vn',
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'NS - 000002',
    'Phòng Nhân sự',
    'Quản lý tuyển dụng, hồ sơ nhân viên, hợp đồng và chính sách nhân sự.',
    NULL,
    'nhansu@hrm-demo.vn',
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'CNTT - 000003',
    'Phòng Công nghệ thông tin',
    'Phát triển, quản trị và vận hành các hệ thống công nghệ thông tin.',
    NULL,
    'congnghethongtin@hrm-demo.vn',
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'TCKT - 000004',
    'Phòng Tài chính Kế toán',
    'Quản lý tài chính, kế toán, chi phí và hoạt động thanh toán lương.',
    NULL,
    'taichinhketoan@hrm-demo.vn',
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'KD - 000005',
    'Phòng Kinh doanh',
    'Phụ trách bán hàng, chăm sóc khách hàng và phát triển thị trường.',
    NULL,
    'kinhdoanh@hrm-demo.vn',
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
);

-- insert bảng jobposition
INSERT INTO jobposition
(
    position_code,
    position_name,
    description,
    is_management,
    is_active,
    created_at,
    updated_at
)
VALUES
(
    'CEO',
    'Tổng Giám đốc',
    'Điều hành và chịu trách nhiệm cao nhất đối với hoạt động của doanh nghiệp.',
    TRUE,
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'HR_MANAGER',
    'Trưởng phòng Nhân sự',
    'Quản lý hoạt động tuyển dụng, hồ sơ, hợp đồng, nghỉ phép và chính sách nhân sự.',
    TRUE,
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'HR_SPECIALIST',
    'Chuyên viên Nhân sự',
    'Thực hiện tuyển dụng, quản lý hồ sơ nhân viên và hỗ trợ các nghiệp vụ nhân sự.',
    FALSE,
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'IT_MANAGER',
    'Trưởng phòng Công nghệ thông tin',
    'Quản lý đội ngũ kỹ thuật, dự án phần mềm và hạ tầng công nghệ thông tin.',
    TRUE,
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'DEVELOPER',
    'Lập trình viên',
    'Phân tích, phát triển, kiểm thử và bảo trì các hệ thống phần mềm.',
    FALSE,
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'SYSTEM_ADMIN',
    'Quản trị hệ thống',
    'Quản trị máy chủ, mạng nội bộ, cơ sở dữ liệu và các hệ thống công nghệ.',
    FALSE,
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'ACC_MANAGER',
    'Trưởng phòng Tài chính Kế toán',
    'Quản lý hoạt động tài chính, kế toán, chi phí, thuế và thanh toán lương.',
    TRUE,
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'ACCOUNTANT',
    'Kế toán viên',
    'Thực hiện hạch toán, quản lý chứng từ, theo dõi chi phí và hỗ trợ tính lương.',
    FALSE,
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'SALES_MANAGER',
    'Trưởng phòng Kinh doanh',
    'Quản lý hoạt động bán hàng, khách hàng, doanh số và đội ngũ kinh doanh.',
    TRUE,
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'SALES_EXECUTIVE',
    'Nhân viên Kinh doanh',
    'Tìm kiếm khách hàng, tư vấn sản phẩm và thực hiện các hoạt động bán hàng.',
    FALSE,
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
);

-- insert bảng approle
INSERT INTO approle
(
    role_code,
    role_name,
    description,
    is_active,
    created_at,
    updated_at
)
VALUES
(
    'ADMIN',
    'Quản trị viên',
    'Có toàn quyền quản trị tài khoản, vai trò, dữ liệu và cấu hình của hệ thống.',
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'HR',
    'Nhân sự',
    'Quản lý phòng ban, chức vụ, nhân viên, hợp đồng, chấm công, nghỉ phép, bảng lương và nghiệp vụ nhân sự.',
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'MANAGER',
    'Quản lý',
    'Theo dõi nhân viên thuộc phạm vi phụ trách, duyệt đơn nghỉ và xem các báo cáo của phòng ban.',
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'EMPLOYEE',
    'Nhân viên',
    'Sử dụng các chức năng cá nhân như xem hồ sơ, chấm công, tạo đơn nghỉ phép và xem phiếu lương.',
    TRUE,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
);

-- insert bảng employee


-- =========================================================
-- BƯỚC 1: NHÂN VIÊN CẤP CAO NHẤT
-- manager_id = NULL vì không có quản lý trực tiếp.
-- =========================================================
INSERT INTO employee
(
    employee_code,
    full_name,
    gender,
    date_of_birth,
    phone,
    email,
    citizen_id,
    address,
    avatar_path,
    hire_date,
    termination_date,
    employment_status,
    department_id,
    position_id,
    manager_id,
    tax_code,
    social_insurance_number,
    bank_account_number,
    bank_name,
    work_location,
    created_at,
    updated_at
)
VALUES
(
    'NV0001',
    'Nguyễn Minh Anh',
    'MALE',
    DATE '1982-04-15',
    '0901000001',
    'minhanh.nguyen@hrm-demo.vn',
    '079082000001',
    '12 Nguyễn Huệ, Phường Sài Gòn, Thành phố Hồ Chí Minh',
    NULL,
    DATE '2015-01-05',
    NULL,
    'WORKING',

    (
        SELECT department_id
        FROM department
        WHERE department_code = 'GD - 000001'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'CEO'
    ),

    NULL,

    '0310000001',
    '7900000001',
    '100000000001',
    'VIETCOMBANK',
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
);

-- =========================================================
-- BƯỚC 2: CÁC TRƯỞNG PHÒNG
-- NV0001 đã tồn tại nên có thể dùng làm manager_id.
-- =========================================================
INSERT INTO employee
(
    employee_code,
    full_name,
    gender,
    date_of_birth,
    phone,
    email,
    citizen_id,
    address,
    avatar_path,
    hire_date,
    termination_date,
    employment_status,
    department_id,
    position_id,
    manager_id,
    tax_code,
    social_insurance_number,
    bank_account_number,
    bank_name,
    work_location,
    created_at,
    updated_at
)
VALUES
(
    'NV0002',
    'Trần Thu Hà',
    'FEMALE',
    DATE '1988-09-20',
    '0901000002',
    'thuha.tran@hrm-demo.vn',
    '079188000002',
    '25 Cách Mạng Tháng Tám, Quận 3, Thành phố Hồ Chí Minh',
    'avatars/employees/nv0002.jpg',
    DATE '2017-03-01',
    NULL,
    'WORKING',

    (
        SELECT department_id
        FROM department
        WHERE department_code = 'NS - 000002'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'HR_MANAGER'
    ),

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0001'
    ),

    '0310000002',
    '7900000002',
    '100000000002',
    'TECHCOMBANK',
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'NV0003',
    'Lê Quốc Bảo',
    'MALE',
    DATE '1986-07-11',
    '0901000003',
    'quocbao.le@hrm-demo.vn',
    '079086000003',
    '81 Lê Văn Sỹ, Quận 3, Thành phố Hồ Chí Minh',
    'avatars/employees/nv0003.jpg',
    DATE '2016-06-15',
    NULL,
    'WORKING',

    (
        SELECT department_id
        FROM department
        WHERE department_code = 'CNTT - 000003'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'IT_MANAGER'
    ),

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0001'
    ),

    '0310000003',
    '7900000003',
    '100000000003',
    'VIETCOMBANK',
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'NV0004',
    'Phạm Ngọc Lan',
    'FEMALE',
    DATE '1987-12-05',
    '0901000004',
    'ngoclan.pham@hrm-demo.vn',
    '079187000004',
    '36 Phan Xích Long, Quận Phú Nhuận, Thành phố Hồ Chí Minh',
    'avatars/employees/nv0004.jpg',
    DATE '2018-01-10',
    NULL,
    'WORKING',

    (
        SELECT department_id
        FROM department
        WHERE department_code = 'TCKT - 000004'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'ACC_MANAGER'
    ),

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0001'
    ),

    '0310000004',
    '7900000004',
    '100000000004',
    'ACB',
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'NV0005',
    'Hoàng Gia Huy',
    'MALE',
    DATE '1989-02-17',
    '0901000005',
    'giahuy.hoang@hrm-demo.vn',
    '079089000005',
    '92 Nguyễn Thị Minh Khai, Quận 1, Thành phố Hồ Chí Minh',
    'avatars/employees/nv0005.jpg',
    DATE '2018-08-20',
    NULL,
    'WORKING',

    (
        SELECT department_id
        FROM department
        WHERE department_code = 'KD - 000005'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'SALES_MANAGER'
    ),

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0001'
    ),

    '0310000005',
    '7900000005',
    '100000000005',
    'MB',
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
);

-- =========================================================
-- BƯỚC 3: NHÂN VIÊN CHUYÊN MÔN
-- =========================================================
INSERT INTO employee
(
    employee_code,
    full_name,
    gender,
    date_of_birth,
    phone,
    email,
    citizen_id,
    address,
    avatar_path,
    hire_date,
    termination_date,
    employment_status,
    department_id,
    position_id,
    manager_id,
    tax_code,
    social_insurance_number,
    bank_account_number,
    bank_name,
    work_location,
    created_at,
    updated_at
)
VALUES
(
    'NV0006',
    'Đỗ Mai Phương',
    'FEMALE',
    DATE '1995-03-12',
    '0901000006',
    'maiphuong.do@hrm-demo.vn',
    '079195000006',
    '15 Hoàng Văn Thụ, Quận Tân Bình, Thành phố Hồ Chí Minh',
    'avatars/employees/nv0006.jpg',
    DATE '2021-04-05',
    NULL,
    'WORKING',

    (
        SELECT department_id
        FROM department
        WHERE department_code = 'NS - 000002'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'HR_SPECIALIST'
    ),

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0002'
    ),

    '0310000006',
    '7900000006',
    '100000000006',
    'TECHCOMBANK',
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'NV0007',
    'Nguyễn Văn Nam',
    'MALE',
    DATE '1997-06-23',
    '0901000007',
    'vannam.nguyen@hrm-demo.vn',
    '079097000007',
    '48 Tô Ký, Quận 12, Thành phố Hồ Chí Minh',
    'avatars/employees/nv0007.jpg',
    DATE '2022-02-14',
    NULL,
    'WORKING',

    (
        SELECT department_id
        FROM department
        WHERE department_code = 'CNTT - 000003'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'DEVELOPER'
    ),

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0003'
    ),

    '0310000007',
    '7900000007',
    '100000000007',
    'VIETCOMBANK',
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'NV0008',
    'Võ Thu Trang',
    'FEMALE',
    DATE '1996-10-08',
    '0901000008',
    'thutrang.vo@hrm-demo.vn',
    '079196000008',
    '67 Quang Trung, Quận Gò Vấp, Thành phố Hồ Chí Minh',
    'avatars/employees/nv0008.jpg',
    DATE '2021-11-01',
    NULL,
    'WORKING',

    (
        SELECT department_id
        FROM department
        WHERE department_code = 'CNTT - 000003'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'SYSTEM_ADMIN'
    ),

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0003'
    ),

    '0310000008',
    '7900000008',
    '100000000008',
    'ACB',
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'NV0009',
    'Bùi Minh Khang',
    'MALE',
    DATE '1994-01-19',
    '0901000009',
    'minhkhang.bui@hrm-demo.vn',
    '079094000009',
    '120 Lý Thường Kiệt, Quận 10, Thành phố Hồ Chí Minh',
    'avatars/employees/nv0009.jpg',
    DATE '2020-09-07',
    NULL,
    'WORKING',

    (
        SELECT department_id
        FROM department
        WHERE department_code = 'TCKT - 000004'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'ACCOUNTANT'
    ),

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0004'
    ),

    '0310000009',
    '7900000009',
    '100000000009',
    'MB',
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'NV0010',
    'Trương Khánh Linh',
    'FEMALE',
    DATE '1998-08-14',
    '0901000010',
    'khanhlinh.truong@hrm-demo.vn',
    '079198000010',
    '52 Võ Văn Ngân, Thành phố Thủ Đức, Thành phố Hồ Chí Minh',
    'avatars/employees/nv0010.jpg',
    DATE '2023-01-09',
    NULL,
    'WORKING',

    (
        SELECT department_id
        FROM department
        WHERE department_code = 'KD - 000005'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'SALES_EXECUTIVE'
    ),

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0005'
    ),

    '0310000010',
    '7900000010',
    '100000000010',
    'TECHCOMBANK',
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    'NV0011',
    'Ngô Thanh Sơn',
    'MALE',
    DATE '2001-05-27',
    '0901000011',
    'thanhson.ngo@hrm-demo.vn',
    '079001000011',
    '31 Nguyễn Văn Quá, Quận 12, Thành phố Hồ Chí Minh',
    'avatars/employees/nv0011.jpg',
    DATE '2026-07-01',
    NULL,
    'PROBATION',

    (
        SELECT department_id
        FROM department
        WHERE department_code = 'CNTT - 000003'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'DEVELOPER'
    ),

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0003'
    ),

    '0310000011',
    '7900000011',
    '100000000011',
    'VIETCOMBANK',
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
);
-- =========================================================
-- BƯỚC 4: GÁN NGƯỜI QUẢN LÝ CHO TỪNG PHÒNG BAN
-- =========================================================
UPDATE department AS d
SET
    manager_employee_id = e.employee_id,
    updated_at = CURRENT_TIMESTAMP
FROM employee AS e
WHERE
    (
        d.department_code = 'GD - 000001'
        AND e.employee_code = 'NV0001'
    )
    OR
    (
        d.department_code = 'NS - 000002'
        AND e.employee_code = 'NV0002'
    )
    OR
    (
        d.department_code = 'CNTT - 000003'
        AND e.employee_code = 'NV0003'
    )
    OR
    (
        d.department_code = 'TCKT - 000004'
        AND e.employee_code = 'NV0004'
    )
    OR
    (
        d.department_code = 'KD - 000005'
        AND e.employee_code = 'NV0005'
    );

-- insert bảng account
-- =========================================================
-- INSERT TÀI KHOẢN
--
-- LƯU Ý:
-- password_hash hiện đang tạm chứa mật khẩu thuần.
-- is_active = FALSE cho đến khi WPF băm mật khẩu.
-- =========================================================
INSERT INTO account
(
    employee_id,
    role_id,
    username,
    password_hash,
    two_factor_enabled,
    is_active,
    failed_login_count,
    locked_until,
    last_login_at,
    created_at,
    updated_at
)
VALUES
-- =========================================================
-- 1. QUẢN TRỊ VIÊN
-- =========================================================
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0001'
    ),
    (
        SELECT role_id
        FROM approle
        WHERE role_code = 'ADMIN'
    ),
    'admin.minhanh',
    'Admin@123',
    FALSE,
    FALSE,
    0,
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),

-- =========================================================
-- 2. NHÂN SỰ
-- =========================================================
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0002'
    ),
    (
        SELECT role_id
        FROM approle
        WHERE role_code = 'HR'
    ),
    'hr.thuha',
    'Hr@123',
    FALSE,
    FALSE,
    0,
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0006'
    ),
    (
        SELECT role_id
        FROM approle
        WHERE role_code = 'HR'
    ),
    'hr.maiphuong',
    'Hr@123',
    FALSE,
    FALSE,
    0,
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),

-- =========================================================
-- 3. QUẢN LÝ
-- =========================================================
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0003'
    ),
    (
        SELECT role_id
        FROM approle
        WHERE role_code = 'MANAGER'
    ),
    'manager.quocbao',
    'Manager@123',
    FALSE,
    FALSE,
    0,
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0004'
    ),
    (
        SELECT role_id
        FROM approle
        WHERE role_code = 'MANAGER'
    ),
    'manager.ngoclan',
    'Manager@123',
    FALSE,
    FALSE,
    0,
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0005'
    ),
    (
        SELECT role_id
        FROM approle
        WHERE role_code = 'MANAGER'
    ),
    'manager.giahuy',
    'Manager@123',
    FALSE,
    FALSE,
    0,
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),

-- =========================================================
-- 4. NHÂN VIÊN
-- =========================================================
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0007'
    ),
    (
        SELECT role_id
        FROM approle
        WHERE role_code = 'EMPLOYEE'
    ),
    'employee.vannam',
    'Employee@123',
    FALSE,
    FALSE,
    0,
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0008'
    ),
    (
        SELECT role_id
        FROM approle
        WHERE role_code = 'EMPLOYEE'
    ),
    'employee.thutrang',
    'Employee@123',
    FALSE,
    FALSE,
    0,
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0009'
    ),
    (
        SELECT role_id
        FROM approle
        WHERE role_code = 'EMPLOYEE'
    ),
    'employee.minhkhang',
    'Employee@123',
    FALSE,
    FALSE,
    0,
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0010'
    ),
    (
        SELECT role_id
        FROM approle
        WHERE role_code = 'EMPLOYEE'
    ),
    'employee.khanhlinh',
    'Employee@123',
    FALSE,
    FALSE,
    0,
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0011'
    ),
    (
        SELECT role_id
        FROM approle
        WHERE role_code = 'EMPLOYEE'
    ),
    'employee.thanhson',
    'Employee@123',
    FALSE,
    FALSE,
    0,
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
);

-- insert bảng contract


INSERT INTO contract
(
    contract_code,
    employee_id,
    contract_type,
    signed_date,
    start_date,
    end_date,
    signed_by_employee_id,
    position_id,
    basic_salary,
    probation_salary_rate,
    working_location,
    contract_status,
    file_path,
    note,
    termination_date,
    termination_reason,
    created_at,
    updated_at
)
VALUES

-- =========================================================
-- 1. TỔNG GIÁM ĐỐC
-- Hợp đồng vô thời hạn
-- Người ký: Trưởng phòng Nhân sự NV0002
-- =========================================================
(
    'HDLD-2015-0001',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0001'
    ),

    'INDEFINITE',
    DATE '2014-12-20',
    DATE '2015-01-05',
    NULL,

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0002'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'CEO'
    ),

    70000000.00,
    NULL,
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    'ACTIVE',
    NULL,
    'Hợp đồng lao động vô thời hạn dành cho Tổng Giám đốc.',
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),

-- =========================================================
-- 2. TRƯỞNG PHÒNG NHÂN SỰ
-- Người ký: Tổng Giám đốc NV0001
-- =========================================================
(
    'HDLD-2017-0002',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0002'
    ),

    'INDEFINITE',
    DATE '2017-02-20',
    DATE '2017-03-01',
    NULL,

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0001'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'HR_MANAGER'
    ),

    35000000.00,
    NULL,
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    'ACTIVE',
    NULL,
    'Hợp đồng lao động vô thời hạn dành cho Trưởng phòng Nhân sự.',
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),

-- =========================================================
-- 3. TRƯỞNG PHÒNG CÔNG NGHỆ THÔNG TIN
-- =========================================================
(
    'HDLD-2016-0003',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0003'
    ),

    'INDEFINITE',
    DATE '2016-06-01',
    DATE '2016-06-15',
    NULL,

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0001'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'IT_MANAGER'
    ),

    40000000.00,
    NULL,
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    'ACTIVE',
    NULL,
    'Hợp đồng lao động vô thời hạn dành cho Trưởng phòng Công nghệ thông tin.',
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),

-- =========================================================
-- 4. TRƯỞNG PHÒNG TÀI CHÍNH KẾ TOÁN
-- =========================================================
(
    'HDLD-2018-0004',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0004'
    ),

    'INDEFINITE',
    DATE '2017-12-20',
    DATE '2018-01-10',
    NULL,

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0001'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'ACC_MANAGER'
    ),

    35000000.00,
    NULL,
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    'ACTIVE',
    NULL,
    'Hợp đồng lao động vô thời hạn dành cho Trưởng phòng Tài chính Kế toán.',
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),

-- =========================================================
-- 5. TRƯỞNG PHÒNG KINH DOANH
-- =========================================================
(
    'HDLD-2018-0005',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0005'
    ),

    'INDEFINITE',
    DATE '2018-08-10',
    DATE '2018-08-20',
    NULL,

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0001'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'SALES_MANAGER'
    ),

    35000000.00,
    NULL,
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    'ACTIVE',
    NULL,
    'Hợp đồng lao động vô thời hạn dành cho Trưởng phòng Kinh doanh.',
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),

-- =========================================================
-- 6. CHUYÊN VIÊN NHÂN SỰ
-- Hợp đồng có thời hạn 2 năm
-- Người ký: Trưởng phòng Nhân sự NV0002
-- =========================================================
(
    'HDLD-2026-0006',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0006'
    ),

    'FIXED_TERM',
    DATE '2025-12-20',
    DATE '2026-01-01',
    DATE '2027-12-31',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0002'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'HR_SPECIALIST'
    ),

    18000000.00,
    NULL,
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    'ACTIVE',
    NULL,
    'Hợp đồng lao động có thời hạn 24 tháng.',
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),

-- =========================================================
-- 7. LẬP TRÌNH VIÊN
-- =========================================================
(
    'HDLD-2026-0007',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0007'
    ),

    'FIXED_TERM',
    DATE '2025-12-20',
    DATE '2026-01-01',
    DATE '2027-12-31',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0002'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'DEVELOPER'
    ),

    22000000.00,
    NULL,
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    'ACTIVE',
    NULL,
    'Hợp đồng lao động có thời hạn 24 tháng.',
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),

-- =========================================================
-- 8. QUẢN TRỊ HỆ THỐNG
-- =========================================================
(
    'HDLD-2026-0008',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0008'
    ),

    'FIXED_TERM',
    DATE '2025-12-20',
    DATE '2026-01-01',
    DATE '2027-12-31',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0002'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'SYSTEM_ADMIN'
    ),

    20000000.00,
    NULL,
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    'ACTIVE',
    NULL,
    'Hợp đồng lao động có thời hạn 24 tháng.',
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),

-- =========================================================
-- 9. KẾ TOÁN VIÊN
-- =========================================================
(
    'HDLD-2026-0009',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0009'
    ),

    'FIXED_TERM',
    DATE '2025-12-20',
    DATE '2026-01-01',
    DATE '2027-12-31',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0002'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'ACCOUNTANT'
    ),

    18000000.00,
    NULL,
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    'ACTIVE',
    NULL,
    'Hợp đồng lao động có thời hạn 24 tháng.',
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),

-- =========================================================
-- 10. NHÂN VIÊN KINH DOANH
-- =========================================================
(
    'HDLD-2026-0010',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0010'
    ),

    'FIXED_TERM',
    DATE '2025-12-20',
    DATE '2026-01-01',
    DATE '2027-12-31',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0002'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'SALES_EXECUTIVE'
    ),

    16000000.00,
    NULL,
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    'ACTIVE',
    NULL,
    'Hợp đồng lao động có thời hạn 24 tháng.',
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
),

-- =========================================================
-- 11. NHÂN VIÊN THỬ VIỆC
-- Hưởng 85% mức lương cơ sở trong hợp đồng
-- =========================================================
(
    'HDTV-2026-0011',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0011'
    ),

    'PROBATION',
    DATE '2026-06-25',
    DATE '2026-07-01',
    DATE '2026-08-31',

    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0002'
    ),

    (
        SELECT position_id
        FROM jobposition
        WHERE position_code = 'DEVELOPER'
    ),

    14000000.00,
    85.00,
    'Trụ sở chính - Thành phố Hồ Chí Minh',
    'ACTIVE',
    NULL,
    'Hợp đồng thử việc trong thời hạn 2 tháng.',
    NULL,
    NULL,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
);

-- insert bảng attendance



WITH attendance_data
(
    employee_code,
    work_date,
    check_in_at,
    check_out_at,
    working_minutes,
    late_minutes,
    early_leave_minutes,
    overtime_minutes,
    attendance_status,
    note
)
AS
(
    VALUES

    -- =====================================================
    -- NGÀY 01/07/2026
    -- =====================================================

    -- Tổng Giám đốc: đi làm bình thường
    (
        'NV0001',
        DATE '2026-07-01',
        TIMESTAMPTZ '2026-07-01 08:00:00+07',
        TIMESTAMPTZ '2026-07-01 17:00:00+07',
        480,
        0,
        0,
        0,
        'PRESENT',
        'Chấm công bình thường.'
    ),

    -- Trưởng phòng Nhân sự
    (
        'NV0002',
        DATE '2026-07-01',
        TIMESTAMPTZ '2026-07-01 08:00:00+07',
        TIMESTAMPTZ '2026-07-01 17:00:00+07',
        480,
        0,
        0,
        0,
        'PRESENT',
        'Chấm công bình thường.'
    ),

    -- Trưởng phòng CNTT: đi muộn 15 phút
    (
        'NV0003',
        DATE '2026-07-01',
        TIMESTAMPTZ '2026-07-01 08:15:00+07',
        TIMESTAMPTZ '2026-07-01 17:00:00+07',
        465,
        15,
        0,
        0,
        'LATE',
        'Đi muộn 15 phút.'
    ),

    -- Trưởng phòng Tài chính Kế toán
    (
        'NV0004',
        DATE '2026-07-01',
        TIMESTAMPTZ '2026-07-01 08:00:00+07',
        TIMESTAMPTZ '2026-07-01 17:00:00+07',
        480,
        0,
        0,
        0,
        'PRESENT',
        'Chấm công bình thường.'
    ),

    -- Trưởng phòng Kinh doanh: tăng ca 60 phút
    (
        'NV0005',
        DATE '2026-07-01',
        TIMESTAMPTZ '2026-07-01 08:00:00+07',
        TIMESTAMPTZ '2026-07-01 18:00:00+07',
        540,
        0,
        0,
        60,
        'PRESENT',
        'Tăng ca thêm 60 phút.'
    ),

    -- Chuyên viên Nhân sự
    (
        'NV0006',
        DATE '2026-07-01',
        TIMESTAMPTZ '2026-07-01 08:00:00+07',
        TIMESTAMPTZ '2026-07-01 17:00:00+07',
        480,
        0,
        0,
        0,
        'PRESENT',
        'Chấm công bình thường.'
    ),

    -- Lập trình viên: làm việc từ xa
    (
        'NV0007',
        DATE '2026-07-01',
        TIMESTAMPTZ '2026-07-01 08:00:00+07',
        TIMESTAMPTZ '2026-07-01 17:00:00+07',
        480,
        0,
        0,
        0,
        'REMOTE',
        'Làm việc từ xa theo kế hoạch.'
    ),

    -- Quản trị hệ thống
    (
        'NV0008',
        DATE '2026-07-01',
        TIMESTAMPTZ '2026-07-01 08:00:00+07',
        TIMESTAMPTZ '2026-07-01 17:00:00+07',
        480,
        0,
        0,
        0,
        'PRESENT',
        'Chấm công bình thường.'
    ),

    -- Kế toán viên
    (
        'NV0009',
        DATE '2026-07-01',
        TIMESTAMPTZ '2026-07-01 08:00:00+07',
        TIMESTAMPTZ '2026-07-01 17:00:00+07',
        480,
        0,
        0,
        0,
        'PRESENT',
        'Chấm công bình thường.'
    ),

    -- Nhân viên Kinh doanh: đi muộn 10 phút
    (
        'NV0010',
        DATE '2026-07-01',
        TIMESTAMPTZ '2026-07-01 08:10:00+07',
        TIMESTAMPTZ '2026-07-01 17:00:00+07',
        470,
        10,
        0,
        0,
        'LATE',
        'Đi muộn 10 phút.'
    ),

    -- Nhân viên thử việc: ngày làm việc đầu tiên
    (
        'NV0011',
        DATE '2026-07-01',
        TIMESTAMPTZ '2026-07-01 08:00:00+07',
        TIMESTAMPTZ '2026-07-01 17:00:00+07',
        480,
        0,
        0,
        0,
        'PRESENT',
        'Ngày làm việc đầu tiên trong thời gian thử việc.'
    ),

    -- =====================================================
    -- NGÀY 02/07/2026
    -- =====================================================

    (
        'NV0001',
        DATE '2026-07-02',
        TIMESTAMPTZ '2026-07-02 08:00:00+07',
        TIMESTAMPTZ '2026-07-02 17:00:00+07',
        480,
        0,
        0,
        0,
        'PRESENT',
        'Chấm công bình thường.'
    ),

    (
        'NV0002',
        DATE '2026-07-02',
        TIMESTAMPTZ '2026-07-02 08:00:00+07',
        TIMESTAMPTZ '2026-07-02 17:00:00+07',
        480,
        0,
        0,
        0,
        'PRESENT',
        'Chấm công bình thường.'
    ),

    (
        'NV0003',
        DATE '2026-07-02',
        TIMESTAMPTZ '2026-07-02 08:00:00+07',
        TIMESTAMPTZ '2026-07-02 17:00:00+07',
        480,
        0,
        0,
        0,
        'PRESENT',
        'Chấm công bình thường.'
    ),

    -- Làm việc từ xa
    (
        'NV0004',
        DATE '2026-07-02',
        TIMESTAMPTZ '2026-07-02 08:00:00+07',
        TIMESTAMPTZ '2026-07-02 17:00:00+07',
        480,
        0,
        0,
        0,
        'REMOTE',
        'Làm việc từ xa.'
    ),

    -- Đi muộn 20 phút
    (
        'NV0005',
        DATE '2026-07-02',
        TIMESTAMPTZ '2026-07-02 08:20:00+07',
        TIMESTAMPTZ '2026-07-02 17:00:00+07',
        460,
        20,
        0,
        0,
        'LATE',
        'Đi muộn 20 phút.'
    ),

    -- Nghỉ phép: không có thời gian vào và ra
    (
        'NV0006',
        DATE '2026-07-02',
        NULL::TIMESTAMPTZ,
        NULL::TIMESTAMPTZ,
        0,
        0,
        0,
        0,
        'LEAVE',
        'Nghỉ phép hằng năm đã được phê duyệt.'
    ),

    -- Tăng ca 60 phút
    (
        'NV0007',
        DATE '2026-07-02',
        TIMESTAMPTZ '2026-07-02 08:00:00+07',
        TIMESTAMPTZ '2026-07-02 18:00:00+07',
        540,
        0,
        0,
        60,
        'PRESENT',
        'Tăng ca thêm 60 phút để hoàn thành công việc.'
    ),

    -- Vắng mặt
    (
        'NV0008',
        DATE '2026-07-02',
        NULL::TIMESTAMPTZ,
        NULL::TIMESTAMPTZ,
        0,
        0,
        0,
        0,
        'ABSENT',
        'Vắng mặt trong ngày.'
    ),

    -- Về sớm 30 phút
    (
        'NV0009',
        DATE '2026-07-02',
        TIMESTAMPTZ '2026-07-02 08:00:00+07',
        TIMESTAMPTZ '2026-07-02 16:30:00+07',
        450,
        0,
        30,
        0,
        'PRESENT',
        'Về sớm 30 phút.'
    ),

    (
        'NV0010',
        DATE '2026-07-02',
        TIMESTAMPTZ '2026-07-02 08:00:00+07',
        TIMESTAMPTZ '2026-07-02 17:00:00+07',
        480,
        0,
        0,
        0,
        'PRESENT',
        'Chấm công bình thường.'
    ),

    -- Nhân viên thử việc đi muộn 25 phút
    (
        'NV0011',
        DATE '2026-07-02',
        TIMESTAMPTZ '2026-07-02 08:25:00+07',
        TIMESTAMPTZ '2026-07-02 17:00:00+07',
        455,
        25,
        0,
        0,
        'LATE',
        'Đi muộn 25 phút.'
    )
)

INSERT INTO attendance
(
    employee_id,
    work_date,
    check_in_at,
    check_out_at,
    working_minutes,
    late_minutes,
    early_leave_minutes,
    overtime_minutes,
    attendance_status,
    note,
    created_at,
    updated_at
)
SELECT
    e.employee_id,
    a.work_date,
    a.check_in_at,
    a.check_out_at,
    a.working_minutes,
    a.late_minutes,
    a.early_leave_minutes,
    a.overtime_minutes,
    a.attendance_status,
    a.note,
    CURRENT_TIMESTAMP,
    CURRENT_TIMESTAMP
FROM attendance_data AS a
JOIN employee AS e
    ON e.employee_code = a.employee_code;

-- insert bảng leaverequest


INSERT INTO leaverequest
(
    employee_id,
    leave_type,
    start_date,
    end_date,
    requested_days,
    approved_days,
    reason,
    leave_request_status,
    reviewed_by,
    reviewed_at,
    rejection_reason,
    cancelled_at,
    created_at,
    updated_at
)
VALUES

-- =========================================================
-- 1. NV0006 - NGHỈ PHÉP HẰNG NĂM ĐÃ ĐƯỢC DUYỆT
-- Khớp với bản chấm công LEAVE ngày 02/07/2026.
-- Người duyệt: Trưởng phòng Nhân sự NV0002.
-- =========================================================
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0006'
    ),
    'ANNUAL',
    DATE '2026-07-02',
    DATE '2026-07-02',
    1.00,
    1.00,
    'Nghỉ phép để giải quyết công việc gia đình.',
    'APPROVED',
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0002'
    ),
    TIMESTAMPTZ '2026-06-29 10:00:00+07',
    NULL,
    NULL,
    TIMESTAMPTZ '2026-06-28 09:00:00+07',
    TIMESTAMPTZ '2026-06-29 10:00:00+07'
),

-- =========================================================
-- 2. NV0007 - NGHỈ BỆNH ĐÃ ĐƯỢC DUYỆT
-- Người duyệt: Trưởng phòng CNTT NV0003.
-- =========================================================
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0007'
    ),
    'SICK',
    DATE '2026-07-06',
    DATE '2026-07-07',
    2.00,
    2.00,
    'Nghỉ bệnh theo chỉ định của bác sĩ.',
    'APPROVED',
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0003'
    ),
    TIMESTAMPTZ '2026-07-04 10:00:00+07',
    NULL,
    NULL,
    TIMESTAMPTZ '2026-07-04 08:30:00+07',
    TIMESTAMPTZ '2026-07-04 10:00:00+07'
),

-- =========================================================
-- 3. NV0010 - ĐƠN NGHỈ CÁ NHÂN ĐANG CHỜ DUYỆT
-- Các thông tin xét duyệt bắt buộc phải là NULL.
-- =========================================================
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0010'
    ),
    'PERSONAL',
    DATE '2026-08-10',
    DATE '2026-08-10',
    1.00,
    NULL,
    'Nghỉ để giải quyết công việc cá nhân.',
    'PENDING',
    NULL,
    NULL,
    NULL,
    NULL,
    TIMESTAMPTZ '2026-08-03 09:00:00+07',
    TIMESTAMPTZ '2026-08-03 09:00:00+07'
),

-- =========================================================
-- 4. NV0008 - ĐƠN NGHỈ KHÔNG LƯƠNG BỊ TỪ CHỐI
-- Người duyệt: Trưởng phòng CNTT NV0003.
-- =========================================================
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0008'
    ),
    'UNPAID',
    DATE '2026-07-15',
    DATE '2026-07-16',
    2.00,
    NULL,
    'Nghỉ không lương để giải quyết việc riêng.',
    'REJECTED',
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0003'
    ),
    TIMESTAMPTZ '2026-07-11 09:00:00+07',
    'Phòng Công nghệ thông tin đang triển khai hệ thống quan trọng nên chưa thể bố trí nghỉ trong thời gian này.',
    NULL,
    TIMESTAMPTZ '2026-07-10 14:00:00+07',
    TIMESTAMPTZ '2026-07-11 09:00:00+07'
),

-- =========================================================
-- 5. NV0009 - ĐƠN BỊ HỦY TRƯỚC KHI DUYỆT
-- Không có người duyệt, thời điểm duyệt và số ngày được duyệt.
-- =========================================================
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0009'
    ),
    'ANNUAL',
    DATE '2026-07-20',
    DATE '2026-07-20',
    1.00,
    NULL,
    'Nghỉ phép để giải quyết công việc gia đình.',
    'CANCELLED',
    NULL,
    NULL,
    NULL,
    TIMESTAMPTZ '2026-07-16 08:00:00+07',
    TIMESTAMPTZ '2026-07-15 10:00:00+07',
    TIMESTAMPTZ '2026-07-16 08:00:00+07'
),

-- =========================================================
-- 6. NV0011 - ĐƠN BỊ HỦY SAU KHI ĐÃ ĐƯỢC DUYỆT
-- Người duyệt: Trưởng phòng CNTT NV0003.
-- =========================================================
(
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0011'
    ),
    'PERSONAL',
    DATE '2026-08-20',
    DATE '2026-08-21',
    2.00,
    2.00,
    'Nghỉ để giải quyết công việc cá nhân tại quê nhà.',
    'CANCELLED',
    (
        SELECT employee_id
        FROM employee
        WHERE employee_code = 'NV0003'
    ),
    TIMESTAMPTZ '2026-08-01 14:00:00+07',
    NULL,
    TIMESTAMPTZ '2026-08-02 09:30:00+07',
    TIMESTAMPTZ '2026-08-01 09:00:00+07',
    TIMESTAMPTZ '2026-08-02 09:30:00+07'
);

-- insert bảng salary

WITH salary_data
(
    employee_code,
    standard_work_days,
    actual_work_days,
    paid_leave_days,
    basic_salary,
    allowance_amount,
    overtime_pay,
    reward_amount,
    discipline_deduction,
    insurance_deduction,
    tax_deduction,
    other_deduction,
    note
)
AS
(
    VALUES

    -- =====================================================
    -- NV0001 - Tổng Giám đốc
    -- =====================================================
    (
        'NV0001',
        23.00,
        23.00,
        0.00,
        70000000.00,
        10000000.00,
        0.00,
        0.00,
        0.00,
        7350000.00,
        8000000.00,
        0.00,
        'Bảng lương tháng 07/2026 của Tổng Giám đốc.'
    ),

    -- =====================================================
    -- NV0002 - Trưởng phòng Nhân sự
    -- =====================================================
    (
        'NV0002',
        23.00,
        23.00,
        0.00,
        35000000.00,
        5000000.00,
        0.00,
        0.00,
        0.00,
        3675000.00,
        2500000.00,
        0.00,
        'Bảng lương tháng 07/2026 của Trưởng phòng Nhân sự.'
    ),

    -- =====================================================
    -- NV0003 - Trưởng phòng Công nghệ thông tin
    -- =====================================================
    (
        'NV0003',
        23.00,
        23.00,
        0.00,
        40000000.00,
        5000000.00,
        0.00,
        0.00,
        0.00,
        4200000.00,
        3000000.00,
        0.00,
        'Bảng lương tháng 07/2026 của Trưởng phòng Công nghệ thông tin.'
    ),

    -- =====================================================
    -- NV0004 - Trưởng phòng Tài chính Kế toán
    -- =====================================================
    (
        'NV0004',
        23.00,
        23.00,
        0.00,
        35000000.00,
        5000000.00,
        0.00,
        0.00,
        0.00,
        3675000.00,
        2500000.00,
        0.00,
        'Bảng lương tháng 07/2026 của Trưởng phòng Tài chính Kế toán.'
    ),

    -- =====================================================
    -- NV0005 - Trưởng phòng Kinh doanh
    -- Có 60 phút tăng ca trong dữ liệu mẫu.
    -- =====================================================
    (
        'NV0005',
        23.00,
        23.00,
        0.00,
        35000000.00,
        5000000.00,
        500000.00,
        0.00,
        0.00,
        3675000.00,
        2500000.00,
        0.00,
        'Có tiền tăng ca trong kỳ lương tháng 07/2026.'
    ),

    -- =====================================================
    -- NV0006 - Chuyên viên Nhân sự
    -- Có 1 ngày nghỉ phép ANNUAL đã được duyệt.
    -- 22 ngày làm việc + 1 ngày nghỉ hưởng lương = 23 ngày.
    -- =====================================================
    (
        'NV0006',
        23.00,
        22.00,
        1.00,
        18000000.00,
        2000000.00,
        0.00,
        0.00,
        0.00,
        1890000.00,
        300000.00,
        0.00,
        'Có 1 ngày nghỉ phép hằng năm vẫn được hưởng lương.'
    ),

    -- =====================================================
    -- NV0007 - Lập trình viên
    -- Có 2 ngày nghỉ bệnh và 60 phút tăng ca.
    -- Nghỉ bệnh không được đưa vào paid_leave_days trong dữ liệu mẫu.
    -- =====================================================
    (
        'NV0007',
        23.00,
        21.00,
        0.00,
        22000000.00,
        2000000.00,
        400000.00,
        0.00,
        0.00,
        2310000.00,
        500000.00,
        0.00,
        'Có 2 ngày nghỉ bệnh và tiền tăng ca trong tháng 07/2026.'
    ),

    -- =====================================================
    -- NV0008 - Quản trị hệ thống
    -- Có 1 ngày vắng mặt.
    -- =====================================================
    (
        'NV0008',
        23.00,
        22.00,
        0.00,
        20000000.00,
        2000000.00,
        0.00,
        0.00,
        0.00,
        2100000.00,
        350000.00,
        0.00,
        'Có 1 ngày vắng mặt trong kỳ lương tháng 07/2026.'
    ),

    -- =====================================================
    -- NV0009 - Kế toán viên
    -- =====================================================
    (
        'NV0009',
        23.00,
        23.00,
        0.00,
        18000000.00,
        2000000.00,
        0.00,
        0.00,
        0.00,
        1890000.00,
        300000.00,
        0.00,
        'Bảng lương tháng 07/2026 của Kế toán viên.'
    ),

    -- =====================================================
    -- NV0010 - Nhân viên Kinh doanh
    -- =====================================================
    (
        'NV0010',
        23.00,
        23.00,
        0.00,
        16000000.00,
        2000000.00,
        0.00,
        0.00,
        0.00,
        1680000.00,
        200000.00,
        0.00,
        'Bảng lương tháng 07/2026 của Nhân viên Kinh doanh.'
    ),

    -- =====================================================
    -- NV0011 - Nhân viên thử việc
    --
    -- Lương trong hợp đồng: 14.000.000
    -- Tỷ lệ thử việc: 85%
    -- Lương thực tế dùng tính lương:
    -- 14.000.000 × 85% = 11.900.000
    -- =====================================================
    (
        'NV0011',
        23.00,
        23.00,
        0.00,
        11900000.00,
        1000000.00,
        0.00,
        0.00,
        0.00,
        1249500.00,
        0.00,
        0.00,
        'Lương thử việc bằng 85% mức lương cơ sở trong hợp đồng.'
    )
)

INSERT INTO salary
(
    employee_id,
    salary_period,

    standard_work_days,
    actual_work_days,
    paid_leave_days,

    basic_salary,
    allowance_amount,
    overtime_pay,

    reward_amount,
    discipline_deduction,

    insurance_deduction,
    tax_deduction,
    other_deduction,

    approved_by,
    approved_at,

    payment_method,
    payment_reference,

    salary_status,
    payment_date,
    note,

    created_at,
    updated_at
)
SELECT
    e.employee_id,
    DATE '2026-07-01',

    s.standard_work_days,
    s.actual_work_days,
    s.paid_leave_days,

    s.basic_salary,
    s.allowance_amount,
    s.overtime_pay,

    s.reward_amount,
    s.discipline_deduction,

    s.insurance_deduction,
    s.tax_deduction,
    s.other_deduction,

    NULL::BIGINT,
    NULL::TIMESTAMPTZ,

    NULL::VARCHAR(20),
    NULL::VARCHAR(100),

    'DRAFT',
    NULL::DATE,
    s.note,

    TIMESTAMPTZ '2026-08-01 09:00:00+07',
    TIMESTAMPTZ '2026-08-01 09:00:00+07'
FROM salary_data AS s
JOIN employee AS e
    ON e.employee_code = s.employee_code;

-- insert bảng rewarddiscipline


WITH reward_discipline_data
(
    employee_code,
    record_type,
    decision_code,
    title,
    reason,
    applied_salary_period,
    amount,
    decision_date,
    effective_date,
    reward_discipline_status,
    approver_code,
    approved_at,
    note,
    created_at,
    updated_at
)
AS
(
    VALUES

    -- =====================================================
    -- 1. NV0007 - THƯỞNG ĐÃ ÁP DỤNG VÀO LƯƠNG THÁNG 07/2026
    -- Người duyệt: Trưởng phòng CNTT NV0003
    -- =====================================================
    (
        'NV0007',
        'REWARD',
        'QDKT-2026-0001',
        'Thưởng hoàn thành dự án',
        'Hoàn thành chức năng phần mềm đúng tiến độ và bảo đảm chất lượng.',
        DATE '2026-07-01',
        2000000.00,
        DATE '2026-07-30',
        DATE '2026-07-31',
        'APPLIED',
        'NV0003',
        TIMESTAMPTZ '2026-07-31 09:00:00+07',
        'Khoản thưởng đã được đưa vào bảng lương tháng 07/2026.',
        TIMESTAMPTZ '2026-07-30 10:00:00+07',
        TIMESTAMPTZ '2026-07-31 09:00:00+07'
    ),

    -- =====================================================
    -- 2. NV0010 - THƯỞNG KINH DOANH ĐÃ ÁP DỤNG
    -- Người duyệt: Trưởng phòng Kinh doanh NV0005
    -- =====================================================
    (
        'NV0010',
        'REWARD',
        'QDKT-2026-0002',
        'Thưởng hoàn thành chỉ tiêu kinh doanh',
        'Hoàn thành vượt mức chỉ tiêu doanh số trong tháng 07/2026.',
        DATE '2026-07-01',
        1500000.00,
        DATE '2026-07-31',
        DATE '2026-07-31',
        'APPLIED',
        'NV0005',
        TIMESTAMPTZ '2026-07-31 14:00:00+07',
        'Khoản thưởng đã được đưa vào bảng lương tháng 07/2026.',
        TIMESTAMPTZ '2026-07-31 11:00:00+07',
        TIMESTAMPTZ '2026-07-31 14:00:00+07'
    ),

    -- =====================================================
    -- 3. NV0008 - KỶ LUẬT ĐÃ ÁP DỤNG VÀO LƯƠNG
    -- Khớp với dữ liệu ABSENT ngày 02/07/2026
    -- Người duyệt: Trưởng phòng CNTT NV0003
    -- =====================================================
    (
        'NV0008',
        'DISCIPLINE',
        'QDKL-2026-0003',
        'Khấu trừ do vắng mặt không phép',
        'Nhân viên vắng mặt ngày 02/07/2026 mà không có đơn nghỉ phép được phê duyệt.',
        DATE '2026-07-01',
        500000.00,
        DATE '2026-07-03',
        DATE '2026-07-31',
        'APPLIED',
        'NV0003',
        TIMESTAMPTZ '2026-07-04 09:00:00+07',
        'Khoản khấu trừ đã được đưa vào bảng lương tháng 07/2026.',
        TIMESTAMPTZ '2026-07-03 10:00:00+07',
        TIMESTAMPTZ '2026-07-04 09:00:00+07'
    ),

    -- =====================================================
    -- 4. NV0006 - THƯỞNG ĐÃ DUYỆT NHƯNG CHƯA ÁP DỤNG
    -- applied_salary_id phải là NULL
    -- Người duyệt: Trưởng phòng Nhân sự NV0002
    -- =====================================================
    (
        'NV0006',
        'REWARD',
        'QDKT-2026-0004',
        'Thưởng hỗ trợ tuyển dụng',
        'Có thành tích tốt trong hoạt động tuyển dụng và tiếp nhận nhân viên mới.',
        NULL::DATE,
        1000000.00,
        DATE '2026-07-28',
        DATE '2026-08-01',
        'APPROVED',
        'NV0002',
        TIMESTAMPTZ '2026-07-29 15:00:00+07',
        'Đã duyệt nhưng chưa lựa chọn kỳ lương để áp dụng.',
        TIMESTAMPTZ '2026-07-28 09:00:00+07',
        TIMESTAMPTZ '2026-07-29 15:00:00+07'
    ),

    -- =====================================================
    -- 5. NV0011 - QUYẾT ĐỊNH KỶ LUẬT ĐANG LÀ BẢN NHÁP
    -- Chưa có người duyệt và chưa áp dụng vào lương
    -- =====================================================
    (
        'NV0011',
        'DISCIPLINE',
        'QDKL-2026-0005',
        'Nhắc nhở đi làm muộn',
        'Nhân viên đi làm muộn 25 phút vào ngày 02/07/2026 trong thời gian thử việc.',
        NULL::DATE,
        200000.00,
        DATE '2026-07-03',
        DATE '2026-07-05',
        'DRAFT',
        NULL::VARCHAR,
        NULL::TIMESTAMPTZ,
        'Quyết định đang chờ xem xét và chưa có hiệu lực khấu trừ lương.',
        TIMESTAMPTZ '2026-07-03 13:00:00+07',
        TIMESTAMPTZ '2026-07-03 13:00:00+07'
    ),

    -- =====================================================
    -- 6. NV0009 - QUYẾT ĐỊNH THƯỞNG ĐÃ HỦY
    -- Hủy trước khi duyệt
    -- =====================================================
    (
        'NV0009',
        'REWARD',
        'QDKT-2026-0006',
        'Đề xuất thưởng hoàn thành báo cáo',
        'Hoàn thành báo cáo tài chính đúng thời hạn.',
        NULL::DATE,
        800000.00,
        DATE '2026-07-25',
        DATE '2026-07-31',
        'CANCELLED',
        NULL::VARCHAR,
        NULL::TIMESTAMPTZ,
        'Hủy do nội dung đề xuất bị trùng với một đề xuất khác.',
        TIMESTAMPTZ '2026-07-25 09:00:00+07',
        TIMESTAMPTZ '2026-07-26 10:00:00+07'
    )
)

INSERT INTO rewarddiscipline
(
    employee_id,
    record_type,
    decision_code,
    title,
    reason,
    applied_salary_id,
    amount,
    decision_date,
    effective_date,
    reward_discipline_status,
    approved_by,
    approved_at,
    note,
    created_at,
    updated_at
)
SELECT
    employee.employee_id,
    data.record_type,
    data.decision_code,
    data.title,
    data.reason,
    salary.salary_id,
    data.amount,
    data.decision_date,
    data.effective_date,
    data.reward_discipline_status,
    approver.employee_id,
    data.approved_at,
    data.note,
    data.created_at,
    data.updated_at
FROM reward_discipline_data AS data

JOIN employee
    ON employee.employee_code = data.employee_code

LEFT JOIN employee AS approver
    ON approver.employee_code = data.approver_code

LEFT JOIN salary
    ON salary.employee_id = employee.employee_id
   AND salary.salary_period = data.applied_salary_period;

-- update lại tiền lương do cộng với tiền thường hoặc trừ khi bị phạt
UPDATE salary AS s
SET
    reward_amount =
        COALESCE
        (
            (
                SELECT SUM(rd.amount)
                FROM rewarddiscipline AS rd
                WHERE rd.applied_salary_id = s.salary_id
                  AND rd.record_type = 'REWARD'
                  AND rd.reward_discipline_status = 'APPLIED'
            ),
            0
        ),

    discipline_deduction =
        COALESCE
        (
            (
                SELECT SUM(rd.amount)
                FROM rewarddiscipline AS rd
                WHERE rd.applied_salary_id = s.salary_id
                  AND rd.record_type = 'DISCIPLINE'
                  AND rd.reward_discipline_status = 'APPLIED'
            ),
            0
        )
WHERE s.salary_period = DATE '2026-07-01';

COMMIT;

