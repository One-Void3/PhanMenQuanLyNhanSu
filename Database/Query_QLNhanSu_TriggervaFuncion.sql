-- =========================================================

BEGIN;

CREATE EXTENSION IF NOT EXISTS unaccent;

-- =========================================================
-- CHUẨN HÓA DỮ LIỆU NHÂN VIÊN TRƯỚC KHI LƯU
-- =========================================================
CREATE OR REPLACE FUNCTION fn_prepare_employee()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    -- Mã nhân viên: xóa khoảng trắng và chuyển thành chữ hoa.
    NEW.employee_code := UPPER(BTRIM(NEW.employee_code));

    -- Họ tên: xóa khoảng trắng đầu/cuối và gộp nhiều khoảng trắng.
    NEW.full_name :=
        REGEXP_REPLACE(
            BTRIM(NEW.full_name),
            '[[:space:]]+',
            ' ',
            'g'
        );

    -- Email: xóa khoảng trắng và chuyển thành chữ thường.
    NEW.email := LOWER(BTRIM(NEW.email));

    -- Số điện thoại:
    -- Loại bỏ khoảng trắng, dấu chấm, ngoặc và dấu gạch ngang.
    NEW.phone :=
        REGEXP_REPLACE(
            BTRIM(NEW.phone),
            '[[:space:]().-]+',
            '',
            'g'
        );

    -- +84912345678 -> 0912345678
    IF NEW.phone ~ '^\+84[35789][0-9]{8}$' THEN
        NEW.phone := '0' || SUBSTRING(NEW.phone FROM 4);

    -- 84912345678 -> 0912345678
    ELSIF NEW.phone ~ '^84[35789][0-9]{8}$' THEN
        NEW.phone := '0' || SUBSTRING(NEW.phone FROM 3);
    END IF;

    -- Căn cước: loại bỏ khoảng trắng, dấu chấm và gạch ngang.
    NEW.citizen_id :=
        REGEXP_REPLACE(
            BTRIM(NEW.citizen_id),
            '[[:space:].-]+',
            '',
            'g'
        );

    -- Mã số thuế.
    IF NEW.tax_code IS NOT NULL THEN
        NEW.tax_code :=
            REGEXP_REPLACE(
                BTRIM(NEW.tax_code),
                '[[:space:].-]+',
                '',
                'g'
            );

        IF NEW.tax_code = '' THEN
            NEW.tax_code := NULL;
        END IF;
    END IF;

    -- Mã bảo hiểm xã hội.
    IF NEW.social_insurance_number IS NOT NULL THEN
        NEW.social_insurance_number :=
            REGEXP_REPLACE(
                BTRIM(NEW.social_insurance_number),
                '[[:space:].-]+',
                '',
                'g'
            );

        IF NEW.social_insurance_number = '' THEN
            NEW.social_insurance_number := NULL;
        END IF;
    END IF;

    -- Đường dẫn ảnh đại diện.
    IF NEW.avatar_path IS NOT NULL THEN
        NEW.avatar_path :=
            REPLACE(
                BTRIM(NEW.avatar_path),
                CHR(92),
                '/'
            );

        IF NEW.avatar_path = '' THEN
            NEW.avatar_path := NULL;
        END IF;
    END IF;

	IF NEW.bank_name IS NOT NULL THEN
    NEW.bank_name :=
        UPPER(
            REGEXP_REPLACE(
                BTRIM(NEW.bank_name),
                '[[:space:]]+',
                ' ',
                'g'
            )
        );
	    IF NEW.bank_name = '' THEN
	        NEW.bank_name := NULL;
	    END IF;
	END IF;
	
    -- Số tài khoản ngân hàng.
    IF NEW.bank_account_number IS NOT NULL THEN
        NEW.bank_account_number :=
            REGEXP_REPLACE(
                BTRIM(NEW.bank_account_number),
                '[[:space:].-]+',
                '',
                'g'
            );

        IF NEW.bank_account_number = '' THEN
            NEW.bank_account_number := NULL;
        END IF;
    END IF;

    -- Địa điểm làm việc.
    IF NEW.work_location IS NOT NULL THEN
        NEW.work_location :=
            REGEXP_REPLACE(
                BTRIM(NEW.work_location),
                '[[:space:]]+',
                ' ',
                'g'
            );

        IF NEW.work_location = '' THEN
            NEW.work_location := NULL;
        END IF;
    END IF;

    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_prepare_employee
BEFORE INSERT OR UPDATE OF
    employee_code,
    full_name,
    phone,
    email,
    citizen_id,
    tax_code,
    social_insurance_number,
    avatar_path,
    bank_name,
    bank_account_number,
    work_location
ON employee
FOR EACH ROW
EXECUTE FUNCTION fn_prepare_employee();

-- =========================================================
-- KIỂM TRA NGƯỜI QUẢN LÝ TRỰC TIẾP CỦA NHÂN VIÊN
-- Không cho nhân viên quản lý chính mình
-- Manager phải tồn tại
-- Manager chưa nghỉ việc
-- Manager phải có chức vụ quản lý
-- Không được tạo vòng lặp quản lý
-- =========================================================
CREATE OR REPLACE FUNCTION fn_validate_employee_manager()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_manager_status        VARCHAR(30);
    v_manager_is_management BOOLEAN;
    v_creates_cycle         BOOLEAN;
BEGIN
    -- Nhân viên được phép chưa có quản lý trực tiếp.
    IF NEW.manager_id IS NULL THEN
        RETURN NEW;
    END IF;

    -- Không được tự quản lý chính mình.
    IF NEW.employee_id IS NOT NULL
       AND NEW.manager_id = NEW.employee_id THEN

        RAISE EXCEPTION
            'Nhân viên không được tự quản lý chính mình';
    END IF;

    -- Kiểm tra manager có tồn tại và có chức vụ quản lý hay không.
    SELECT
        e.employment_status,
        p.is_management
    INTO
        v_manager_status,
        v_manager_is_management
    FROM employee AS e
    JOIN jobposition AS p
      ON p.position_id = e.position_id
    WHERE e.employee_id = NEW.manager_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION
            'manager_id % không tồn tại',
            NEW.manager_id;
    END IF;

    IF v_manager_status = 'RESIGNED' THEN
        RAISE EXCEPTION
            'Không thể chọn nhân viên đã nghỉ việc làm người quản lý';
    END IF;

    IF v_manager_is_management IS NOT TRUE THEN
        RAISE EXCEPTION
            'Nhân viên được chọn làm manager phải có chức vụ is_management = TRUE';
    END IF;

    -- Phát hiện vòng lặp trong cây quản lý.
    IF NEW.employee_id IS NOT NULL THEN
        WITH RECURSIVE manager_chain AS
        (
            -- Bắt đầu từ manager đang được chọn.
            SELECT
                e.employee_id,
                e.manager_id,
                ARRAY[e.employee_id]::BIGINT[] AS visited_ids
            FROM employee AS e
            WHERE e.employee_id = NEW.manager_id

            UNION ALL

            -- Đi ngược lên từng cấp quản lý.
            SELECT
                e.employee_id,
                e.manager_id,
                mc.visited_ids || e.employee_id
            FROM employee AS e
            JOIN manager_chain AS mc
              ON e.employee_id = mc.manager_id
            WHERE NOT e.employee_id = ANY(mc.visited_ids)
        )
        SELECT EXISTS
        (
            SELECT 1
            FROM manager_chain
            WHERE employee_id = NEW.employee_id
        )
        INTO v_creates_cycle;

        IF v_creates_cycle THEN
            RAISE EXCEPTION
                'Không thể gán manager_id vì sẽ tạo vòng lặp quản lý';
        END IF;
    END IF;

    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_validate_employee_manager
BEFORE INSERT OR UPDATE OF manager_id
ON employee
FOR EACH ROW
EXECUTE FUNCTION fn_validate_employee_manager();
-- =========================================================
-- KHÔNG CHO NGƯỜI ĐANG QUẢN LÝ CẤP DƯỚI TRỞ NÊN KHÔNG HỢP LỆ
-- =========================================================
CREATE OR REPLACE FUNCTION fn_prevent_invalid_direct_manager_change()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_has_subordinates  BOOLEAN;
    v_is_management     BOOLEAN;
BEGIN
    -- Kiểm tra nhân viên có đang quản lý người nào không.
    SELECT EXISTS
    (
        SELECT 1
        FROM employee AS e
        WHERE e.manager_id = OLD.employee_id
    )
    INTO v_has_subordinates;

    -- Không có cấp dưới thì cho phép cập nhật bình thường.
    IF v_has_subordinates IS FALSE THEN
        RETURN NEW;
    END IF;

    -- Không cho người đang có cấp dưới nghỉ việc.
    IF NEW.employment_status = 'RESIGNED'
       AND NEW.employment_status
           IS DISTINCT FROM OLD.employment_status THEN

        RAISE EXCEPTION
            'Nhân viên % đang quản lý cấp dưới. Hãy chuyển cấp dưới sang manager khác trước khi cho nghỉ việc.',
            OLD.employee_id;
    END IF;

    -- Khi đổi chức vụ, chức vụ mới vẫn phải là chức vụ quản lý.
    IF NEW.position_id IS DISTINCT FROM OLD.position_id THEN
        SELECT p.is_management
        INTO v_is_management
        FROM jobposition AS p
        WHERE p.position_id = NEW.position_id;

        IF v_is_management IS NOT TRUE THEN
            RAISE EXCEPTION
                'Nhân viên % đang quản lý cấp dưới. Không thể chuyển sang chức vụ không quản lý.',
                OLD.employee_id;
        END IF;
    END IF;

    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_prevent_invalid_direct_manager_change
BEFORE UPDATE OF position_id, employment_status
ON employee
FOR EACH ROW
EXECUTE FUNCTION fn_prevent_invalid_direct_manager_change();
-- =========================================================
-- HÀM DÙNG CHUNG: tự cập nhật updated_at
-- =========================================================
CREATE OR REPLACE FUNCTION fn_set_updated_at()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    NEW.updated_at := CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$;
-- =========================================================
-- SINH MÃ PHÒNG BAN
-- =========================================================
CREATE SEQUENCE IF NOT EXISTS department_code_number_seq
    AS BIGINT
    START WITH 1
    INCREMENT BY 1
    MINVALUE 1
    MAXVALUE 999999
    NO CYCLE;

-- Tạo tiền tố từ department_name.
-- Ví dụ:
--   "Phòng Nhân sự"               -> NS
--   "Phòng Công nghệ thông tin"   -> CNTT
--   "Information Network"         -> IN
--   "IT"                          -> IT
CREATE OR REPLACE FUNCTION fn_department_prefix(p_department_name TEXT)
RETURNS VARCHAR
LANGUAGE plpgsql -- <--- Thông báo: đoạn code dưới đây viết bằng cú pháp PL/pgSQL
STABLE
AS $$
DECLARE
    v_word             TEXT;
    v_first_word       TEXT;
    v_prefix           TEXT := '';
    v_normalized_name  TEXT;
BEGIN
    IF p_department_name IS NULL
       OR BTRIM(p_department_name) = '' THEN -- hàm BTRIM xóa khoảng trắng đầu và cuối chuỗi
        RAISE EXCEPTION 'department_name không được để trống';
    END IF;

    v_normalized_name :=
        REGEXP_REPLACE( -- hàm này tìm kiếm và thay thế chuỗi, tham số truyền vào là: (chuỗi gốc, biểu thức cần tìm, chuỗi thay thế , cờ điều khiển)
            UPPER(UNACCENT(BTRIM(p_department_name))), -- hàm UNACCENT sẽ biết tất cả các ký tự trong chuỗi thành không dấu hết :ví dụ "Công nghệ" -> "Cong nghe"
            '[^A-Z0-9]+', -- dấu "^" có nghĩa là phủ định, hiểu dòng này là phủ định các ký tự từ A đến Z và 0 đến 9
            ' ',
            'g' -- global, Nếu không có 'g', PostgreSQL chỉ thay thế vị trí đầu tiên nó tìm thấy rồi dừng lại.
        ); -- kết quả của biến này là : " Công-nghệ    " -> "CONG NGHE"

    FOR v_word IN -- từ chuỗi "CONG NGHE"
        SELECT w
        FROM REGEXP_SPLIT_TO_TABLE(v_normalized_name, '\s+') AS t(w)
        WHERE w <> ''
          AND w NOT IN (
              'PHONG', 'BAN', 'BO', 'PHAN',
              'KHOI', 'TRUNG', 'TAM', 'VA', 'CUA'
          )
    LOOP
        IF v_first_word IS NULL THEN
            v_first_word := v_word;
        END IF;

        v_prefix := v_prefix || LEFT(v_word, 1);
    END LOOP;

    IF v_first_word IS NULL THEN
        RAISE EXCEPTION
            'Không thể tạo tiền tố từ department_name: %',
            p_department_name;
    END IF;

    -- Tên chỉ còn một từ thì lấy hai ký tự đầu.
    IF LENGTH(v_prefix) = 1 THEN
        v_prefix := LEFT(v_first_word, 2);
    END IF;

    -- Giới hạn để department_code không quá dài.
    RETURN LEFT(v_prefix, 8);
END;
$$;

-- Trigger chuẩn hóa và sinh department_code.
CREATE OR REPLACE FUNCTION fn_prepare_department()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_expected_prefix TEXT;
    v_number_part     TEXT;
    v_candidate       TEXT;
BEGIN
    NEW.department_name :=
        REGEXP_REPLACE(BTRIM(NEW.department_name), '\s+', ' ', 'g');

    IF NEW.department_email IS NOT NULL THEN
        NEW.department_email := LOWER(BTRIM(NEW.department_email));

        IF NEW.department_email = '' THEN
            NEW.department_email := NULL;
        END IF;
    END IF;

    v_expected_prefix := fn_department_prefix(NEW.department_name);

    IF TG_OP = 'INSERT' THEN
        IF NEW.department_code IS NULL
           OR BTRIM(NEW.department_code) = '' THEN

            LOOP
                v_candidate :=
                    v_expected_prefix
                    || ' - '
                    || LPAD(
                        NEXTVAL('department_code_number_seq')::TEXT,
                        6,
                        '0'
                    );

                EXIT WHEN NOT EXISTS (
                    SELECT 1
                    FROM department
                    WHERE department_code = v_candidate
                );
            END LOOP;

            NEW.department_code := v_candidate;
        ELSE
            NEW.department_code :=
                UPPER(
                    REGEXP_REPLACE(
                        BTRIM(NEW.department_code),
                        '\s*-\s*',
                        ' - ',
                        'g'
                    )
                );
        END IF;

    ELSIF TG_OP = 'UPDATE' THEN
        -- Khi đổi tên nhưng người dùng không sửa mã:
        -- cập nhật tiền tố và giữ nguyên sáu chữ số cũ.
        IF NEW.department_name IS DISTINCT FROM OLD.department_name
           AND NEW.department_code IS NOT DISTINCT FROM OLD.department_code THEN

            v_number_part := SPLIT_PART(OLD.department_code, ' - ', 2);
            NEW.department_code :=
                v_expected_prefix || ' - ' || v_number_part;

        ELSIF NEW.department_code IS NULL
              OR BTRIM(NEW.department_code) = '' THEN

            LOOP
                v_candidate :=
                    v_expected_prefix
                    || ' - '
                    || LPAD(
                        NEXTVAL('department_code_number_seq')::TEXT,
                        6,
                        '0'
                    );

                EXIT WHEN NOT EXISTS (
                    SELECT 1
                    FROM department
                    WHERE department_code = v_candidate
                      AND department_id <> OLD.department_id
                );
            END LOOP;

            NEW.department_code := v_candidate;
        ELSE
            NEW.department_code :=
                UPPER(
                    REGEXP_REPLACE(
                        BTRIM(NEW.department_code),
                        '\s*-\s*',
                        ' - ',
                        'g'
                    )
                );
        END IF;
    END IF;

    IF NEW.department_code
       !~ '^[A-Z]{2,8} - [0-9]{6}$' THEN
        RAISE EXCEPTION
            'department_code phải có dạng PREFIX - 000001';
    END IF;

    IF SPLIT_PART(NEW.department_code, ' - ', 1)
       <> v_expected_prefix THEN
        RAISE EXCEPTION
            'Tiền tố mã phòng ban phải là %, được tạo từ department_name',
            v_expected_prefix;
    END IF;

    RETURN NEW;
END;
$$;
-- Trưởng phòng phải:
--   1. tồn tại;
--   2. thuộc chính phòng ban đó;
--   3. chưa nghỉ việc;
--   4. có chức vụ được đánh dấu là quản lý.
CREATE OR REPLACE FUNCTION fn_validate_department_manager()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_employee_department_id BIGINT;
    v_employment_status      VARCHAR(30);
    v_is_management          BOOLEAN;
BEGIN
    IF NEW.manager_employee_id IS NULL THEN
        RETURN NEW;
    END IF;

    SELECT
        e.department_id,
        e.employment_status,
        p.is_management
    INTO
        v_employee_department_id,
        v_employment_status,
        v_is_management
    FROM employee AS e
    JOIN jobposition AS p
      ON p.position_id = e.position_id
    WHERE e.employee_id = NEW.manager_employee_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION
            'manager_employee_id % không tồn tại',
            NEW.manager_employee_id;
    END IF;

    IF v_employee_department_id <> NEW.department_id THEN
        RAISE EXCEPTION
            'Trưởng phòng phải thuộc chính phòng ban được quản lý';
    END IF;

    IF v_employment_status = 'RESIGNED' THEN
        RAISE EXCEPTION
            'Không thể chọn nhân viên đã nghỉ việc làm trưởng phòng';
    END IF;

    IF v_is_management IS NOT TRUE THEN
        RAISE EXCEPTION
            'Chức vụ của nhân viên phải có is_management = TRUE';
    END IF;

    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_validate_department_manager
BEFORE INSERT OR UPDATE OF manager_employee_id
ON department
FOR EACH ROW EXECUTE FUNCTION fn_validate_department_manager();

-- Không cho thay đổi nhân viên đang là trưởng phòng theo cách làm
-- cho dữ liệu department.manager_employee_id trở nên không hợp lệ.
CREATE OR REPLACE FUNCTION fn_prevent_invalid_department_manager_change()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_managed_department_id BIGINT;
    v_new_is_management     BOOLEAN;
BEGIN
    SELECT d.department_id
    INTO v_managed_department_id
    FROM department AS d
    WHERE d.manager_employee_id = OLD.employee_id
    LIMIT 1;

    -- Nhân viên không phải trưởng phòng thì không cần kiểm tra thêm.
    IF NOT FOUND THEN
        RETURN NEW;
    END IF;

    IF NEW.department_id <> v_managed_department_id THEN
        RAISE EXCEPTION
            'Nhân viên % đang là trưởng phòng %. Hãy thay trưởng phòng trước khi chuyển phòng.',
            OLD.employee_id,
            v_managed_department_id;
    END IF;

    IF NEW.employment_status = 'RESIGNED' THEN
        RAISE EXCEPTION
            'Hãy thay trưởng phòng trước khi chuyển nhân viên % sang trạng thái RESIGNED.',
            OLD.employee_id;
    END IF;

    SELECT p.is_management
    INTO v_new_is_management
    FROM jobposition AS p
    WHERE p.position_id = NEW.position_id;

    IF v_new_is_management IS NOT TRUE THEN
        RAISE EXCEPTION
            'Hãy thay trưởng phòng trước khi đổi nhân viên % sang chức vụ không quản lý.',
            OLD.employee_id;
    END IF;

    RETURN NEW;
END;
$$;



CREATE TRIGGER trg_prevent_invalid_department_manager_change
BEFORE UPDATE OF department_id, position_id, employment_status
ON employee
FOR EACH ROW EXECUTE FUNCTION fn_prevent_invalid_department_manager_change();


CREATE OR REPLACE FUNCTION fn_validate_reward_discipline_salary()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_salary_employee_id BIGINT;
    v_salary_status      VARCHAR(20);
BEGIN
    -- Chưa áp dụng vào bảng lương thì chưa cần kiểm tra.
    IF NEW.applied_salary_id IS NULL THEN
        RETURN NEW;
    END IF;

    SELECT
        s.employee_id,
        s.salary_status
    INTO
        v_salary_employee_id,
        v_salary_status
    FROM salary AS s
    WHERE s.salary_id = NEW.applied_salary_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION
            'applied_salary_id % không tồn tại',
            NEW.applied_salary_id;
    END IF;

    -- Quyết định phải được áp dụng vào bảng lương
    -- của chính nhân viên đó.
    IF v_salary_employee_id <> NEW.employee_id THEN
        RAISE EXCEPTION
            'Không thể áp dụng quyết định của nhân viên % vào bảng lương của nhân viên %',
            NEW.employee_id,
            v_salary_employee_id;
    END IF;

    -- Chỉ bảng lương DRAFT mới còn được phép bổ sung
    -- thưởng hoặc khấu trừ.
    IF v_salary_status <> 'DRAFT' THEN
        RAISE EXCEPTION
            'Chỉ được áp dụng khen thưởng hoặc kỷ luật vào bảng lương đang ở trạng thái DRAFT';
    END IF;

    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_validate_reward_discipline_salary
BEFORE INSERT OR UPDATE OF
    applied_salary_id,
    employee_id,
    reward_discipline_status
ON rewarddiscipline
FOR EACH ROW
EXECUTE FUNCTION fn_validate_reward_discipline_salary();

CREATE OR REPLACE FUNCTION fn_guard_last_active_admin()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_old_role_code          VARCHAR(50);
    v_new_role_code          VARCHAR(50);
    v_other_active_admins    INTEGER;
BEGIN
    /*
     * Khóa logic để hai transaction không thể đồng thời
     * vô hiệu hóa hai ADMIN cuối cùng.
     */
    PERFORM pg_advisory_xact_lock(
        hashtext('guard_last_active_admin')
    );

    SELECT role_code
    INTO v_old_role_code
    FROM approle
    WHERE role_id = OLD.role_id;

    SELECT role_code
    INTO v_new_role_code
    FROM approle
    WHERE role_id = NEW.role_id;

    /*
     * Chỉ cần kiểm tra khi một ADMIN đang hoạt động:
     * - bị vô hiệu hóa;
     * - hoặc bị đổi sang vai trò khác.
     */
    IF v_old_role_code = 'ADMIN'
       AND OLD.is_active = TRUE
       AND (
           NEW.is_active = FALSE
           OR v_new_role_code <> 'ADMIN'
       )
    THEN
        SELECT COUNT(*)
        INTO v_other_active_admins
        FROM account AS a
        JOIN approle AS r
            ON r.role_id = a.role_id
        WHERE a.account_id <> OLD.account_id
          AND a.is_active = TRUE
          AND r.role_code = 'ADMIN';

        IF v_other_active_admins = 0 THEN
            RAISE EXCEPTION
                'Không thể vô hiệu hóa hoặc đổi vai trò của ADMIN hoạt động cuối cùng'
                USING ERRCODE = '23514';
        END IF;
    END IF;

    RETURN NEW;
END;
$$;



CREATE TRIGGER trg_guard_last_active_admin
BEFORE UPDATE OF is_active, role_id
ON account
FOR EACH ROW
EXECUTE FUNCTION fn_guard_last_active_admin();
-- ============================================================
-- RÀNG BUỘC AN TOÀN CHO CHỨC VỤ
-- ============================================================

-- 1. Không cho đổi một chức vụ từ quản lý thành không quản lý
-- nếu nhân viên giữ chức vụ đó đang là trưởng phòng hoặc có cấp dưới.
CREATE OR REPLACE FUNCTION fn_guard_jobposition_management_downgrade()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF OLD.is_management = TRUE
       AND NEW.is_management = FALSE
       AND EXISTS
       (
           SELECT 1
           FROM employee AS e
           WHERE e.position_id = OLD.position_id
             AND
             (
                 EXISTS
                 (
                     SELECT 1
                     FROM department AS d
                     WHERE d.manager_employee_id = e.employee_id
                 )
                 OR EXISTS
                 (
                     SELECT 1
                     FROM employee AS subordinate
                     WHERE subordinate.manager_id = e.employee_id
                 )
             )
       )
    THEN
        RAISE EXCEPTION
            'Không thể bỏ đánh dấu chức vụ quản lý vì có nhân viên đang là trưởng phòng hoặc đang quản lý cấp dưới'
            USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS
    trg_guard_jobposition_management_downgrade
ON jobposition;

CREATE TRIGGER trg_guard_jobposition_management_downgrade
BEFORE UPDATE OF is_management
ON jobposition
FOR EACH ROW
EXECUTE FUNCTION fn_guard_jobposition_management_downgrade();


-- 2. Không cho gán mới một chức vụ đã ngừng sử dụng cho nhân viên.
-- Nhân viên đang giữ chức vụ bị ngừng sử dụng vẫn có thể cập nhật
-- các thông tin khác mà không bị chặn.
CREATE OR REPLACE FUNCTION fn_validate_employee_active_position()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_position_active BOOLEAN;
BEGIN
    IF TG_OP = 'UPDATE'
       AND NEW.position_id IS NOT DISTINCT FROM OLD.position_id
    THEN
        RETURN NEW;
    END IF;

    SELECT is_active
    INTO v_position_active
    FROM jobposition
    WHERE position_id = NEW.position_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION
            'position_id % không tồn tại',
            NEW.position_id;
    END IF;

    IF v_position_active IS NOT TRUE THEN
        RAISE EXCEPTION
            'Không thể gán chức vụ đã ngừng sử dụng cho nhân viên'
            USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS
    trg_validate_employee_active_position
ON employee;

CREATE TRIGGER trg_validate_employee_active_position
BEFORE INSERT OR UPDATE OF position_id
ON employee
FOR EACH ROW
EXECUTE FUNCTION fn_validate_employee_active_position();
-- ============================================================
-- BẢO VỆ QUY TRÌNH HỢP ĐỒNG
-- Sao lưu database và kiểm tra dữ liệu trước khi chạy.
-- ============================================================

-- Kiểm tra các nhân viên đang có nhiều hợp đồng ACTIVE giao nhau.
SELECT
    a.employee_id,
    a.contract_code AS contract_a,
    b.contract_code AS contract_b
FROM contract AS a
JOIN contract AS b
  ON b.employee_id = a.employee_id
 AND b.contract_id > a.contract_id
WHERE a.contract_status = 'ACTIVE'
  AND b.contract_status = 'ACTIVE'
  AND (a.end_date IS NULL OR a.end_date >= b.start_date)
  AND (b.end_date IS NULL OR b.end_date >= a.start_date);

-- 1. Kiểm soát chuyển trạng thái.
CREATE OR REPLACE FUNCTION fn_guard_contract_status_transition()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF TG_OP = 'INSERT' THEN
        IF NEW.contract_status <> 'DRAFT' THEN
            RAISE EXCEPTION
                'Hợp đồng mới phải được tạo ở trạng thái DRAFT'
                USING ERRCODE = '23514';
        END IF;

        RETURN NEW;
    END IF;

    IF NEW.contract_status = OLD.contract_status THEN
        RETURN NEW;
    END IF;

    IF OLD.contract_status = 'DRAFT'
       AND NEW.contract_status IN ('ACTIVE', 'CANCELLED') THEN
        NULL;
    ELSIF OLD.contract_status = 'ACTIVE'
          AND NEW.contract_status IN ('EXPIRED', 'TERMINATED') THEN
        NULL;
    ELSE
        RAISE EXCEPTION
            'Chuyển trạng thái hợp đồng không hợp lệ: % -> %',
            OLD.contract_status,
            NEW.contract_status
            USING ERRCODE = '23514';
    END IF;

    IF NEW.contract_status = 'ACTIVE' THEN
        IF NEW.signed_date IS NULL
           OR NEW.signed_by_employee_id IS NULL THEN
            RAISE EXCEPTION
                'Hợp đồng phải có ngày ký và người ký trước khi kích hoạt'
                USING ERRCODE = '23514';
        END IF;

        IF NEW.file_path IS NULL
           OR BTRIM(NEW.file_path) = '' THEN
            RAISE EXCEPTION
                'Hợp đồng phải có đường dẫn file PDF trước khi kích hoạt'
                USING ERRCODE = '23514';
        END IF;
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_guard_contract_status_transition
ON contract;

CREATE TRIGGER trg_guard_contract_status_transition
BEFORE INSERT OR UPDATE OF contract_status
ON contract
FOR EACH ROW
EXECUTE FUNCTION fn_guard_contract_status_transition();

-- 2. Không cho hai hợp đồng ACTIVE của cùng nhân viên giao nhau.
CREATE OR REPLACE FUNCTION fn_guard_overlapping_active_contract()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF NEW.contract_status <> 'ACTIVE' THEN
        RETURN NEW;
    END IF;

    PERFORM pg_advisory_xact_lock(NEW.employee_id);

    IF EXISTS
    (
        SELECT 1
        FROM contract AS other
        WHERE other.employee_id = NEW.employee_id
          AND other.contract_id <> NEW.contract_id
          AND other.contract_status = 'ACTIVE'
          AND (other.end_date IS NULL OR other.end_date >= NEW.start_date)
          AND (NEW.end_date IS NULL OR other.start_date <= NEW.end_date)
    ) THEN
        RAISE EXCEPTION
            'Nhân viên % đã có hợp đồng ACTIVE giao thời gian với hợp đồng này',
            NEW.employee_id
            USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_guard_overlapping_active_contract
ON contract;

CREATE TRIGGER trg_guard_overlapping_active_contract
BEFORE INSERT OR UPDATE OF
    employee_id,
    start_date,
    end_date,
    contract_status
ON contract
FOR EACH ROW
EXECUTE FUNCTION fn_guard_overlapping_active_contract();

-- 3. Đồng bộ hợp đồng hết hạn.
CREATE OR REPLACE FUNCTION fn_mark_expired_contracts()
RETURNS INTEGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_updated_count INTEGER;
BEGIN
    UPDATE contract
    SET contract_status = 'EXPIRED',
        updated_at = CURRENT_TIMESTAMP
    WHERE contract_status = 'ACTIVE'
      AND end_date IS NOT NULL
      AND end_date < CURRENT_DATE;

    GET DIAGNOSTICS v_updated_count = ROW_COUNT;
    RETURN v_updated_count;
END;
$$;

-- ============================================================
-- BẢO VỆ DỮ LIỆU CHẤM CÔNG
-- Sao lưu database và kiểm tra dữ liệu hiện có trước khi chạy.
-- ============================================================


-- ------------------------------------------------------------
-- 1. Kiểm tra tính nhất quán của dữ liệu chấm công.
-- ------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_guard_attendance_consistency()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF NEW.attendance_status IN ('ABSENT', 'LEAVE', 'HOLIDAY') THEN
        IF NEW.check_in_at IS NOT NULL
           OR NEW.check_out_at IS NOT NULL
           OR NEW.working_minutes <> 0
           OR NEW.late_minutes <> 0
           OR NEW.early_leave_minutes <> 0
           OR NEW.overtime_minutes <> 0
        THEN
            RAISE EXCEPTION
                'Trạng thái % không được có giờ vào/ra hoặc số phút làm việc',
                NEW.attendance_status
                USING ERRCODE = '23514';
        END IF;
    END IF;

    IF NEW.attendance_status IN ('PRESENT', 'LATE', 'REMOTE')
       AND NEW.check_in_at IS NULL
    THEN
        RAISE EXCEPTION
            'Trạng thái % bắt buộc phải có check_in_at',
            NEW.attendance_status
            USING ERRCODE = '23514';
    END IF;

    IF NEW.check_out_at IS NULL
       AND (
            NEW.working_minutes <> 0
            OR NEW.early_leave_minutes <> 0
            OR NEW.overtime_minutes <> 0
       )
    THEN
        RAISE EXCEPTION
            'Chưa check-out thì working/early/overtime phải bằng 0'
            USING ERRCODE = '23514';
    END IF;

    IF NEW.attendance_status = 'LATE'
       AND NEW.late_minutes <= 0
    THEN
        RAISE EXCEPTION
            'Trạng thái LATE phải có late_minutes > 0'
            USING ERRCODE = '23514';
    END IF;

    IF NEW.work_date > CURRENT_DATE
       AND NEW.attendance_status IN ('PRESENT', 'LATE', 'REMOTE')
    THEN
        RAISE EXCEPTION
            'Không thể ghi nhận có mặt cho ngày trong tương lai'
            USING ERRCODE = '23514';
    END IF;

    NEW.updated_at := CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_guard_attendance_consistency
ON attendance;

CREATE TRIGGER trg_guard_attendance_consistency
BEFORE INSERT OR UPDATE
ON attendance
FOR EACH ROW
EXECUTE FUNCTION fn_guard_attendance_consistency();

-- ------------------------------------------------------------
-- 2. Không sửa dữ liệu tháng đã có bảng lương APPROVED hoặc PAID.
-- ------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_guard_attendance_salary_lock()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_old_period DATE;
    v_new_period DATE;
BEGIN
    IF TG_OP IN ('UPDATE', 'DELETE') THEN
        v_old_period := DATE_TRUNC('month', OLD.work_date)::DATE;

        IF EXISTS
        (
            SELECT 1
            FROM salary
            WHERE employee_id = OLD.employee_id
              AND salary_period = v_old_period
              AND salary_status IN ('APPROVED', 'PAID')
        )
        THEN
            RAISE EXCEPTION
                'Không thể thay đổi chấm công tháng %, vì bảng lương đã APPROVED hoặc PAID',
                TO_CHAR(v_old_period, 'MM/YYYY')
                USING ERRCODE = '23514';
        END IF;
    END IF;

    IF TG_OP IN ('INSERT', 'UPDATE') THEN
        v_new_period := DATE_TRUNC('month', NEW.work_date)::DATE;

        IF EXISTS
        (
            SELECT 1
            FROM salary
            WHERE employee_id = NEW.employee_id
              AND salary_period = v_new_period
              AND salary_status IN ('APPROVED', 'PAID')
        )
        THEN
            RAISE EXCEPTION
                'Không thể thay đổi chấm công tháng %, vì bảng lương đã APPROVED hoặc PAID',
                TO_CHAR(v_new_period, 'MM/YYYY')
                USING ERRCODE = '23514';
        END IF;
    END IF;

    IF TG_OP = 'DELETE' THEN
        RETURN OLD;
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_guard_attendance_salary_lock
ON attendance;

CREATE TRIGGER trg_guard_attendance_salary_lock
BEFORE INSERT OR UPDATE OR DELETE
ON attendance
FOR EACH ROW
EXECUTE FUNCTION fn_guard_attendance_salary_lock();
-- ============================================================
-- BẢO VỆ QUY TRÌNH ĐƠN NGHỈ PHÉP
-- Sao lưu database trước khi chạy.
-- ============================================================

-- 1. Không cho một nhân viên có hai đơn PENDING/APPROVED giao nhau.
CREATE OR REPLACE FUNCTION fn_guard_overlapping_leave_request()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF NEW.leave_request_status NOT IN ('PENDING', 'APPROVED') THEN
        RETURN NEW;
    END IF;

    PERFORM pg_advisory_xact_lock(NEW.employee_id);

    IF EXISTS
    (
        SELECT 1
        FROM leaverequest AS other
        WHERE other.employee_id = NEW.employee_id
          AND other.leave_request_id <> NEW.leave_request_id
          AND other.leave_request_status IN ('PENDING', 'APPROVED')
          AND other.start_date <= NEW.end_date
          AND other.end_date >= NEW.start_date
    )
    THEN
        RAISE EXCEPTION
            'Nhân viên % đã có đơn PENDING hoặc APPROVED giao với khoảng ngày này',
            NEW.employee_id
            USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_guard_overlapping_leave_request ON leaverequest;

CREATE TRIGGER trg_guard_overlapping_leave_request
BEFORE INSERT OR UPDATE OF employee_id, start_date, end_date, leave_request_status
ON leaverequest
FOR EACH ROW
EXECUTE FUNCTION fn_guard_overlapping_leave_request();


-- 2. Kiểm soát chuyển trạng thái và khóa nội dung sau khi xử lý.
CREATE OR REPLACE FUNCTION fn_guard_leave_request_transition()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF TG_OP = 'INSERT' THEN
        IF NEW.leave_request_status <> 'PENDING' THEN
            RAISE EXCEPTION
                'Đơn nghỉ mới phải có trạng thái PENDING'
                USING ERRCODE = '23514';
        END IF;
        RETURN NEW;
    END IF;

    IF OLD.leave_request_status <> 'PENDING'
       AND
       (
           NEW.employee_id IS DISTINCT FROM OLD.employee_id
           OR NEW.leave_type IS DISTINCT FROM OLD.leave_type
           OR NEW.start_date IS DISTINCT FROM OLD.start_date
           OR NEW.end_date IS DISTINCT FROM OLD.end_date
           OR NEW.requested_days IS DISTINCT FROM OLD.requested_days
           OR NEW.reason IS DISTINCT FROM OLD.reason
       )
    THEN
        RAISE EXCEPTION
            'Không thể sửa nội dung đơn nghỉ sau khi đơn đã được xử lý'
            USING ERRCODE = '23514';
    END IF;

    IF NEW.leave_request_status = OLD.leave_request_status THEN
        RETURN NEW;
    END IF;

    IF OLD.leave_request_status = 'PENDING'
       AND NEW.leave_request_status IN ('APPROVED', 'REJECTED', 'CANCELLED')
    THEN
        NULL;
    ELSIF OLD.leave_request_status = 'APPROVED'
          AND NEW.leave_request_status = 'CANCELLED'
    THEN
        NULL;
    ELSE
        RAISE EXCEPTION
            'Chuyển trạng thái đơn nghỉ không hợp lệ: % -> %',
            OLD.leave_request_status,
            NEW.leave_request_status
            USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_guard_leave_request_transition ON leaverequest;

CREATE TRIGGER trg_guard_leave_request_transition
BEFORE INSERT OR UPDATE
ON leaverequest
FOR EACH ROW
EXECUTE FUNCTION fn_guard_leave_request_transition();


-- 3. Tự cập nhật updated_at.
CREATE OR REPLACE FUNCTION fn_set_leave_request_updated_at()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    NEW.updated_at = CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_set_leave_request_updated_at ON leaverequest;

CREATE TRIGGER trg_set_leave_request_updated_at
BEFORE UPDATE
ON leaverequest
FOR EACH ROW
EXECUTE FUNCTION fn_set_leave_request_updated_at();


-- ============================================================
-- BẢO VỆ QUY TRÌNH BẢNG LƯƠNG
-- Sao lưu database trước khi chạy.
-- ============================================================

-- 1. Kiểm soát chuyển trạng thái và khóa dữ liệu tài chính.
CREATE OR REPLACE FUNCTION fn_guard_salary_transition()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF TG_OP = 'INSERT' THEN
        IF NEW.salary_status <> 'DRAFT' THEN
            RAISE EXCEPTION
                'Bảng lương mới phải có trạng thái DRAFT'
                USING ERRCODE = '23514';
        END IF;

        RETURN NEW;
    END IF;

    -- Không cho đổi nhân viên hoặc kỳ của một chứng từ đã tồn tại.
    IF NEW.employee_id IS DISTINCT FROM OLD.employee_id
       OR NEW.salary_period IS DISTINCT FROM OLD.salary_period
    THEN
        RAISE EXCEPTION
            'Không thể thay đổi nhân viên hoặc kỳ của bảng lương'
            USING ERRCODE = '23514';
    END IF;

    -- Sau khi rời DRAFT, các dữ liệu tính lương phải được đóng băng.
    IF OLD.salary_status <> 'DRAFT'
       AND
       (
           NEW.standard_work_days IS DISTINCT FROM OLD.standard_work_days
           OR NEW.actual_work_days IS DISTINCT FROM OLD.actual_work_days
           OR NEW.paid_leave_days IS DISTINCT FROM OLD.paid_leave_days
           OR NEW.basic_salary IS DISTINCT FROM OLD.basic_salary
           OR NEW.allowance_amount IS DISTINCT FROM OLD.allowance_amount
           OR NEW.overtime_pay IS DISTINCT FROM OLD.overtime_pay
           OR NEW.reward_amount IS DISTINCT FROM OLD.reward_amount
           OR NEW.discipline_deduction IS DISTINCT FROM OLD.discipline_deduction
           OR NEW.insurance_deduction IS DISTINCT FROM OLD.insurance_deduction
           OR NEW.tax_deduction IS DISTINCT FROM OLD.tax_deduction
           OR NEW.other_deduction IS DISTINCT FROM OLD.other_deduction
       )
    THEN
        RAISE EXCEPTION
            'Không thể sửa dữ liệu tính lương sau khi bảng lương đã được duyệt'
            USING ERRCODE = '23514';
    END IF;

    IF NEW.salary_status = OLD.salary_status THEN
        -- PAID và CANCELLED là trạng thái kết thúc.
        IF OLD.salary_status IN ('PAID', 'CANCELLED') THEN
            RAISE EXCEPTION
                'Không thể cập nhật bảng lương ở trạng thái %',
                OLD.salary_status
                USING ERRCODE = '23514';
        END IF;

        RETURN NEW;
    END IF;

    IF OLD.salary_status = 'DRAFT'
       AND NEW.salary_status IN ('APPROVED', 'CANCELLED')
    THEN
        NULL;

    ELSIF OLD.salary_status = 'APPROVED'
          AND NEW.salary_status IN ('PAID', 'CANCELLED')
    THEN
        NULL;

    ELSE
        RAISE EXCEPTION
            'Chuyển trạng thái bảng lương không hợp lệ: % -> %',
            OLD.salary_status,
            NEW.salary_status
            USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_guard_salary_transition ON salary;

CREATE TRIGGER trg_guard_salary_transition
BEFORE INSERT OR UPDATE
ON salary
FOR EACH ROW
EXECUTE FUNCTION fn_guard_salary_transition();


-- 2. Không xóa cứng chứng từ lương.
CREATE OR REPLACE FUNCTION fn_prevent_salary_delete()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    RAISE EXCEPTION
        'Không được xóa bảng lương; hãy chuyển trạng thái sang CANCELLED'
        USING ERRCODE = '23514';
END;
$$;

DROP TRIGGER IF EXISTS trg_prevent_salary_delete ON salary;

CREATE TRIGGER trg_prevent_salary_delete
BEFORE DELETE
ON salary
FOR EACH ROW
EXECUTE FUNCTION fn_prevent_salary_delete();


-- 3. Tự cập nhật updated_at.
CREATE OR REPLACE FUNCTION fn_set_salary_updated_at()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    NEW.updated_at = CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_set_salary_updated_at ON salary;

CREATE TRIGGER trg_set_salary_updated_at
BEFORE UPDATE
ON salary
FOR EACH ROW
EXECUTE FUNCTION fn_set_salary_updated_at();

-- ============================================================
-- BẢO VỆ QUY TRÌNH THƯỞNG / KỶ LUẬT
-- Sao lưu database trước khi chạy.
-- ============================================================

-- 1. Kiểm soát chuyển trạng thái và khóa nội dung sau khi duyệt.
CREATE OR REPLACE FUNCTION fn_guard_reward_discipline_transition()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF TG_OP = 'INSERT' THEN
        IF NEW.reward_discipline_status <> 'DRAFT' THEN
            RAISE EXCEPTION
                'Quyết định mới phải có trạng thái DRAFT'
                USING ERRCODE = '23514';
        END IF;

        RETURN NEW;
    END IF;

    -- Sau khi rời DRAFT, nội dung chứng từ không được thay đổi.
    IF OLD.reward_discipline_status <> 'DRAFT'
       AND
       (
           NEW.employee_id IS DISTINCT FROM OLD.employee_id
           OR NEW.record_type IS DISTINCT FROM OLD.record_type
           OR NEW.decision_code IS DISTINCT FROM OLD.decision_code
           OR NEW.title IS DISTINCT FROM OLD.title
           OR NEW.reason IS DISTINCT FROM OLD.reason
           OR NEW.amount IS DISTINCT FROM OLD.amount
           OR NEW.decision_date IS DISTINCT FROM OLD.decision_date
           OR NEW.effective_date IS DISTINCT FROM OLD.effective_date
       )
    THEN
        RAISE EXCEPTION
            'Không thể sửa nội dung quyết định sau khi quyết định đã được duyệt'
            USING ERRCODE = '23514';
    END IF;

    IF NEW.reward_discipline_status = OLD.reward_discipline_status THEN
        IF OLD.reward_discipline_status IN ('APPLIED', 'CANCELLED') THEN
            RAISE EXCEPTION
                'Không thể cập nhật quyết định ở trạng thái %',
                OLD.reward_discipline_status
                USING ERRCODE = '23514';
        END IF;

        RETURN NEW;
    END IF;

    IF OLD.reward_discipline_status = 'DRAFT'
       AND NEW.reward_discipline_status IN ('APPROVED', 'CANCELLED')
    THEN
        NULL;

    ELSIF OLD.reward_discipline_status = 'APPROVED'
          AND NEW.reward_discipline_status IN ('APPLIED', 'CANCELLED')
    THEN
        NULL;

    ELSE
        RAISE EXCEPTION
            'Chuyển trạng thái quyết định không hợp lệ: % -> %',
            OLD.reward_discipline_status,
            NEW.reward_discipline_status
            USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_guard_reward_discipline_transition
ON rewarddiscipline;

CREATE TRIGGER trg_guard_reward_discipline_transition
BEFORE INSERT OR UPDATE
ON rewarddiscipline
FOR EACH ROW
EXECUTE FUNCTION fn_guard_reward_discipline_transition();


-- 2. Kiểm tra liên kết quyết định với bảng lương.
CREATE OR REPLACE FUNCTION fn_guard_reward_discipline_salary_link()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_salary_employee_id BIGINT;
    v_salary_period DATE;
    v_salary_status VARCHAR(20);
BEGIN
    IF NEW.reward_discipline_status <> 'APPLIED' THEN
        RETURN NEW;
    END IF;

    IF NEW.applied_salary_id IS NULL THEN
        RAISE EXCEPTION
            'Quyết định APPLIED phải có applied_salary_id'
            USING ERRCODE = '23514';
    END IF;

    SELECT
        salary.employee_id,
        salary.salary_period,
        salary.salary_status
    INTO
        v_salary_employee_id,
        v_salary_period,
        v_salary_status
    FROM salary
    WHERE salary.salary_id = NEW.applied_salary_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION
            'Bảng lương % không tồn tại',
            NEW.applied_salary_id
            USING ERRCODE = '23503';
    END IF;

    IF v_salary_status <> 'DRAFT' THEN
        RAISE EXCEPTION
            'Chỉ bảng lương DRAFT mới được nhận thưởng/kỷ luật'
            USING ERRCODE = '23514';
    END IF;

    IF v_salary_employee_id <> NEW.employee_id THEN
        RAISE EXCEPTION
            'Quyết định và bảng lương phải thuộc cùng một nhân viên'
            USING ERRCODE = '23514';
    END IF;

    IF v_salary_period
       <> DATE_TRUNC('month', NEW.effective_date)::DATE
    THEN
        RAISE EXCEPTION
            'Tháng hiệu lực của quyết định không khớp kỳ lương'
            USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_guard_reward_discipline_salary_link
ON rewarddiscipline;

CREATE TRIGGER trg_guard_reward_discipline_salary_link
BEFORE INSERT OR UPDATE OF
    reward_discipline_status,
    applied_salary_id,
    employee_id,
    effective_date
ON rewarddiscipline
FOR EACH ROW
EXECUTE FUNCTION fn_guard_reward_discipline_salary_link();


-- 3. Không xóa cứng quyết định.
CREATE OR REPLACE FUNCTION fn_prevent_reward_discipline_delete()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    RAISE EXCEPTION
        'Không được xóa quyết định; hãy chuyển trạng thái sang CANCELLED'
        USING ERRCODE = '23514';
END;
$$;

DROP TRIGGER IF EXISTS trg_prevent_reward_discipline_delete
ON rewarddiscipline;

CREATE TRIGGER trg_prevent_reward_discipline_delete
BEFORE DELETE
ON rewarddiscipline
FOR EACH ROW
EXECUTE FUNCTION fn_prevent_reward_discipline_delete();


-- 4. Tự cập nhật updated_at.
CREATE OR REPLACE FUNCTION fn_set_reward_discipline_updated_at()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    NEW.updated_at = CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_set_reward_discipline_updated_at
ON rewarddiscipline;

CREATE TRIGGER trg_set_reward_discipline_updated_at
BEFORE UPDATE
ON rewarddiscipline
FOR EACH ROW
EXECUTE FUNCTION fn_set_reward_discipline_updated_at();


-- 5. Index phục vụ lọc và tìm quyết định chờ áp dụng.
CREATE INDEX IF NOT EXISTS ix_reward_discipline_status_effective_date
ON rewarddiscipline(reward_discipline_status, effective_date);

CREATE INDEX IF NOT EXISTS ix_reward_discipline_employee_effective_date
ON rewarddiscipline(employee_id, effective_date);

CREATE INDEX IF NOT EXISTS ix_reward_discipline_approved_pending_apply
ON rewarddiscipline(employee_id, effective_date)
WHERE reward_discipline_status = 'APPROVED'
  AND applied_salary_id IS NULL;





-- =========================================================
-- TRIGGER updated_at
-- =========================================================
CREATE TRIGGER trg_department_updated_at
BEFORE UPDATE ON Department
FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();

CREATE TRIGGER trg_job_position_updated_at
BEFORE UPDATE ON JobPosition
FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();

CREATE TRIGGER trg_app_role_updated_at
BEFORE UPDATE ON AppRole
FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();

CREATE TRIGGER trg_employee_updated_at
BEFORE UPDATE ON Employee
FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();

CREATE TRIGGER trg_account_updated_at
BEFORE UPDATE ON Account
FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();

CREATE TRIGGER trg_contract_updated_at
BEFORE UPDATE ON Contract
FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();

CREATE TRIGGER trg_attendance_updated_at
BEFORE UPDATE ON Attendance
FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();

CREATE TRIGGER trg_leave_request_updated_at
BEFORE UPDATE ON LeaveRequest
FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();

CREATE TRIGGER trg_salary_updated_at
BEFORE UPDATE ON Salary
FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();

CREATE TRIGGER trg_reward_discipline_updated_at
BEFORE UPDATE ON RewardDiscipline
FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();



CREATE TRIGGER trg_prepare_department
BEFORE INSERT OR UPDATE OF
    department_code,
    department_name,
    department_email
ON department
FOR EACH ROW EXECUTE FUNCTION fn_prepare_department();

-- ======================================================
-- =========================================================
-- INDEX CHO CÁC KHÓA NGOẠI VÀ CỘT THƯỜNG LỌC
-- PRIMARY KEY và UNIQUE đã được PostgreSQL tự tạo index.
-- =========================================================
CREATE UNIQUE INDEX uq_department_manager_employee_id
    ON department (manager_employee_id)
    WHERE manager_employee_id IS NOT NULL;

CREATE INDEX ix_employee_department_id
    ON Employee (department_id);

CREATE INDEX ix_employee_position_id
    ON Employee (position_id);

CREATE INDEX ix_employee_manager_id
    ON Employee (manager_id);

CREATE INDEX ix_employee_status
    ON Employee (employment_status);

CREATE INDEX ix_account_role_id
    ON Account (role_id);

CREATE INDEX ix_contract_employee_id
    ON Contract (employee_id);

CREATE INDEX ix_contract_status
    ON Contract (contract_status);

CREATE INDEX ix_contract_end_date
    ON Contract (end_date);

CREATE INDEX ix_attendance_work_date
    ON Attendance (work_date);

CREATE INDEX ix_leave_request_employee_id
    ON LeaveRequest (employee_id);

CREATE INDEX ix_leave_request_status
    ON LeaveRequest (leave_request_status);

CREATE INDEX ix_salary_period
    ON Salary (salary_period);

CREATE INDEX ix_reward_discipline_employee_id
    ON RewardDiscipline (employee_id);

CREATE INDEX ix_reward_discipline_type
    ON RewardDiscipline (record_type);

CREATE INDEX ix_reward_discipline_decision_date
    ON RewardDiscipline (decision_date);

CREATE UNIQUE INDEX uq_department_name_ci
    ON department (LOWER(BTRIM(department_name)));

CREATE UNIQUE INDEX uq_department_email_ci
    ON department (LOWER(BTRIM(department_email)))
    WHERE department_email IS NOT NULL;

CREATE INDEX ix_contract_position_id
    ON contract(position_id);

CREATE INDEX ix_contract_signed_by_employee_id
    ON contract(signed_by_employee_id);

CREATE INDEX ix_contract_termination_date
    ON contract(termination_date)
    WHERE termination_date IS NOT NULL;

CREATE INDEX ix_leave_request_reviewed_by
    ON leaverequest(reviewed_by)
    WHERE reviewed_by IS NOT NULL;

CREATE INDEX ix_salary_approved_by
    ON salary(approved_by)
    WHERE approved_by IS NOT NULL;

CREATE INDEX ix_reward_discipline_applied_salary_id
    ON rewarddiscipline(applied_salary_id)
    WHERE applied_salary_id IS NOT NULL;

CREATE INDEX IF NOT EXISTS ix_attendance_status
    ON attendance (attendance_status);

CREATE INDEX IF NOT EXISTS ix_attendance_employee_work_date_desc
    ON attendance (employee_id, work_date DESC);

CREATE INDEX IF NOT EXISTS ix_leave_request_employee_status_dates
	ON leaverequest(employee_id, leave_request_status, start_date, end_date);

CREATE INDEX IF NOT EXISTS ix_leave_request_pending_created
	ON leaverequest(created_at DESC)
	WHERE leave_request_status = 'PENDING';

CREATE INDEX IF NOT EXISTS ix_salary_period_status
	ON salary(salary_period, salary_status);

CREATE INDEX IF NOT EXISTS ix_salary_payment_reference
	ON salary(payment_reference)
	WHERE payment_reference IS NOT NULL;
COMMIT;