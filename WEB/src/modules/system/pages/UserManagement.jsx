import { useCallback, useEffect, useState } from 'react';
import {
  AlertCircle,
  CheckCircle,
  KeyRound,
  Plus,
  RefreshCw,
  Search,
  ShieldBan,
  Users,
  Warehouse,
} from 'lucide-react';
import { iamAdminService } from '../../../services/iamAdminService';
import { saasService } from '../../../services/saasService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';

const FALLBACK_USERS = [
  { userId: 'a1000000-0000-0000-0000-000000000001', username: 'admin_megamall', displayName: 'Quản trị MegaMall (8 ngành)', email: 'admin@megamall.vn', organizationCode: 'ORG-MEGAMALL', accountType: 'STAFF', isActive: true, isLocked: false, permissionVersion: 1, roleCodes: 'ADMIN', warehouseRefs: 'HCM-MAIN,HN-NORTH,POS-MART01', branchCodes: 'BR-HCM-Q1,BR-HN-LB' },
  { userId: 'a1000000-0000-0000-0000-000000000002', username: 'sales_megamall', displayName: 'Nhân viên Bán hàng MegaMall', email: 'sales@megamall.vn', organizationCode: 'ORG-MEGAMALL', accountType: 'STAFF', isActive: true, isLocked: false, permissionVersion: 1, roleCodes: 'SALE_STAFF', warehouseRefs: 'HCM-MAIN', branchCodes: 'BR-HCM-Q1' },
  { userId: 'a1000000-0000-0000-0000-000000000003', username: 'admin_techzone', displayName: 'Quản trị TechZone (3 ngành)', email: 'admin@techzone.vn', organizationCode: 'ORG-TECHZONE', accountType: 'STAFF', isActive: true, isLocked: false, permissionVersion: 1, roleCodes: 'ADMIN', warehouseRefs: 'TZ-HCM01', branchCodes: 'BR-TZ-Q10' },
  { userId: 'a1000000-0000-0000-0000-000000000004', username: 'admin_freshmart', displayName: 'Quản trị FreshMart (2 ngành)', email: 'admin@freshmart.vn', organizationCode: 'ORG-FRESHMART', accountType: 'STAFF', isActive: true, isLocked: false, permissionVersion: 1, roleCodes: 'ADMIN', warehouseRefs: 'FM-MART01', branchCodes: 'BR-FM-Q7' },
];

function UserManagement() {
  const { activeOrg } = useTenantAuth();
  const [users, setUsers] = useState([]);
  const [roles, setRoles] = useState([]);
  const [departments, setDepartments] = useState([]);
  const [branches, setBranches] = useState([]);
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [apiMode, setApiMode] = useState('checking');
  const [feedback, setFeedback] = useState(null);
  const [showCreate, setShowCreate] = useState(false);
  const [form, setForm] = useState({ username: '', password: '', displayName: '', email: '', roleId: '', departmentId: '', branchId: '' });

  const [selectedUser, setSelectedUser] = useState(null);
  const [overridePerm, setOverridePerm] = useState('product.products.view_cost');
  const [overrideEffect, setOverrideEffect] = useState('DENY');
  const [overrideReason, setOverrideReason] = useState('Hạn chế xem giá vốn theo chính sách nội bộ');
  const [warehousesText, setWarehousesText] = useState('');
  const [branchesText, setBranchesText] = useState('');

  const loadData = useCallback(async () => {
    try {
      const [uList, rList, deptRes, brRes] = await Promise.all([
        iamAdminService.getUsers(search),
        iamAdminService.getRoles(),
        saasService.getDepartments().catch(() => ({ data: [] })),
        saasService.getBranches().catch(() => ({ data: [] })),
      ]);
      setUsers(uList);
      setRoles(rList);
      setDepartments(Array.isArray(deptRes?.data) ? deptRes.data : []);
      setBranches(Array.isArray(brRes?.data) ? brRes.data : []);
      setApiMode('live');
    } catch {
      const filtered = FALLBACK_USERS.filter(
        (u) =>
          (!activeOrg?.organizationCode || u.organizationCode === activeOrg.organizationCode) &&
          (!search.trim() ||
            u.username.toLowerCase().includes(search.toLowerCase()) ||
            u.displayName.toLowerCase().includes(search.toLowerCase()))
      );
      setUsers(filtered);
      setRoles([
        { roleId: 'r-admin', roleCode: 'ADMIN', roleName: 'Quản trị hệ thống' },
        { roleId: 'r-sales', roleCode: 'SALE_STAFF', roleName: 'Nhân viên bán hàng' },
        { roleId: 'r-wh', roleCode: 'WAREHOUSE_MANAGER', roleName: 'Trưởng kho' },
      ]);
      setApiMode('mock');
    }
  }, [search, activeOrg]);

  useEffect(() => {
    const t = setTimeout(() => {
      loadData();
    }, 0);
    return () => clearTimeout(t);
  }, [loadData]);

  const handleCreateUser = async (e) => {
    e.preventDefault();
    setFeedback(null);
    try {
      const created = await iamAdminService.createUser({
        username: form.username.trim(),
        password: form.password,
        displayName: form.displayName.trim(),
        email: form.email.trim() || null,
        accountType: 'STAFF',
        departmentId: form.departmentId || null,
        branchId: form.branchId || null,
        roleIds: form.roleId ? [form.roleId] : [],
      });
      if ((form.departmentId || form.branchId) && (created?.userId || created?.UserId)) {
        await saasService.assignUserOrgUnit(created.userId || created.UserId, {
          departmentId: form.departmentId || null,
          branchId: form.branchId || null,
          applyDefaults: true,
        }).catch(() => {});
      }
      setShowCreate(false);
      setForm({ username: '', password: '', displayName: '', email: '', roleId: '', departmentId: '', branchId: '' });
      setFeedback({ type: 'success', text: 'Đã tạo tài khoản nhân viên theo bộ phận/chi nhánh và đồng bộ phân quyền.' });
      await loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể tạo tài khoản.' });
    }
  };

  const openManageUser = (u) => {
    setSelectedUser(u);
    setWarehousesText(u.warehouseRefs || '');
    setBranchesText(u.branchCodes || '');
  };

  const handleApplyOverride = async () => {
    if (!selectedUser) return;
    setFeedback(null);
    try {
      const res = await iamAdminService.setUserPermissionOverride(selectedUser.userId, {
        permissionCode: overridePerm,
        effect: overrideEffect,
        reason: overrideReason,
      });
      setFeedback({
        type: 'success',
        text: `Đã áp dụng ${overrideEffect} cho quyền "${overridePerm}" trên ${selectedUser.username} (PermissionVersion v${res?.permissionVersion}).`,
      });
      await loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể cập nhật quyền ngoại lệ.' });
    }
  };

  const handleSaveScopes = async () => {
    if (!selectedUser) return;
    setFeedback(null);
    try {
      const whs = warehousesText.split(',').map((s) => s.trim()).filter(Boolean);
      const brs = branchesText.split(',').map((s) => s.trim()).filter(Boolean).map((code) => ({ code, displayName: code }));
      await iamAdminService.updateUserScopes(selectedUser.userId, whs, brs);
      setFeedback({ type: 'success', text: `Đã cập nhật Kho & Chi nhánh được phép cho ${selectedUser.username}.` });
      await loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể cập nhật phạm vi Kho/Chi nhánh.' });
    }
  };

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Quản lý Nhân sự & Phạm vi Dữ liệu</h1>
          <p>
            Tài khoản Staff thuộc <strong>{activeOrg?.organizationCode}</strong> · Hỗ trợ gán Vai trò, Quyền ngoại lệ (Explicit Deny &gt; Allow) và Kho/Chi nhánh.
          </p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${apiMode === 'live' ? 'badge-success' : 'badge-warning'}`}>
            {apiMode === 'live' ? 'Live Identity API' : 'Chế độ Offline'}
          </span>
          <button type="button" className="btn-outline" onClick={loadData}><RefreshCw size={15} /> Làm mới</button>
          <button type="button" className="btn-primary" onClick={() => setShowCreate((v) => !v)}><Plus size={16} /> Tạo tài khoản</button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={17} /> : <AlertCircle size={17} />}
          <span>{feedback.text}</span>
        </div>
      )}

      {showCreate && (
        <form onSubmit={handleCreateUser} className="card" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(190px, 1fr))', gap: '0.85rem', alignItems: 'end' }}>
          <div className="input-field">
            <label>Tên đăng nhập *</label>
            <input required value={form.username} onChange={(e) => setForm({ ...form, username: e.target.value })} placeholder="VD: wh_q1" />
          </div>
          <div className="input-field">
            <label>Mật khẩu *</label>
            <input type="password" required minLength={6} value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} placeholder="Tối thiểu 6 ký tự" />
          </div>
          <div className="input-field">
            <label>Họ và tên *</label>
            <input required value={form.displayName} onChange={(e) => setForm({ ...form, displayName: e.target.value })} placeholder="Nguyễn Văn A" />
          </div>
          <div className="input-field">
            <label>Chi nhánh</label>
            <select
              value={form.branchId}
              onChange={(e) => setForm({ ...form, branchId: e.target.value })}
            >
              <option value="">-- Toàn doanh nghiệp / HQ --</option>
              {branches.map((b) => (
                <option key={b.BranchId || b.branchId} value={b.BranchId || b.branchId}>
                  {b.BranchName || b.branchName} ({b.BranchCode || b.branchCode})
                </option>
              ))}
            </select>
          </div>
          <div className="input-field">
            <label>Bộ phận / Phòng ban</label>
            <select
              value={form.departmentId}
              onChange={(e) => {
                const deptId = e.target.value;
                const picked = departments.find((d) => (d.DepartmentId || d.departmentId) === deptId);
                setForm({
                  ...form,
                  departmentId: deptId,
                  branchId: picked?.BranchId || picked?.branchId || form.branchId,
                  roleId: picked?.DefaultRoleId || picked?.defaultRoleId || form.roleId,
                });
              }}
            >
              <option value="">-- Chọn bộ phận --</option>
              {departments.map((d) => (
                <option key={d.DepartmentId || d.departmentId} value={d.DepartmentId || d.departmentId}>
                  {d.DepartmentName || d.departmentName} ({d.DepartmentCode || d.departmentCode})
                </option>
              ))}
            </select>
          </div>
          <div className="input-field">
            <label>Vai trò khởi tạo</label>
            <select value={form.roleId} onChange={(e) => setForm({ ...form, roleId: e.target.value })}>
              <option value="">-- Chọn vai trò --</option>
              {roles.map((r) => <option key={r.roleId} value={r.roleId}>{r.roleName} ({r.roleCode})</option>)}
            </select>
          </div>
          <div style={{ display: 'flex', gap: '0.5rem' }}>
            <button type="submit" className="btn-primary">Lưu</button>
            <button type="button" className="btn-outline" onClick={() => setShowCreate(false)}>Hủy</button>
          </div>
        </form>
      )}

      <div className="card table-filters">
        <div className="search-box">
          <Search size={17} />
          <input
            value={search}
            onChange={(e) => {
              setSearch(e.target.value);
              setPage(1);
            }}
            placeholder="Tìm theo username, họ tên hoặc email..."
          />
        </div>
      </div>

      <div className="card table-container">
        <table className="data-table">
          <thead>
            <tr>
              <th>Nhân sự</th>
              <th>Tổ chức / Loại</th>
              <th>Vai trò (Roles)</th>
              <th>Phạm vi Kho & Chi nhánh</th>
              <th>Phiên bản quyền</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {users.slice((page - 1) * pageSize, page * pageSize).map((u) => (
              <tr key={u.userId}>
                <td>
                  <div className="product-info-mini">
                    <strong>{u.displayName}</strong>
                    <span><code>{u.username}</code> · {u.email || '-'}</span>
                  </div>
                </td>
                <td>
                  <span className="badge badge-primary">{u.organizationCode || 'GLOBAL'}</span>{' '}
                  <span className="badge badge-success">{u.accountType}</span>
                </td>
                <td><code>{u.roleCodes || 'Chưa gán'}</code></td>
                <td>
                  <div style={{ fontSize: '0.82rem' }}>Kho: <strong>{u.warehouseRefs || 'Toàn Tổ chức'}</strong></div>
                  <div style={{ fontSize: '0.78rem' }} className="text-muted">CN: {u.branchCodes || 'Toàn Tổ chức'}</div>
                </td>
                <td><span className="badge badge-info">v{u.permissionVersion || 1}</span></td>
                <td>
                  <button type="button" className="btn-outline btn-sm" onClick={() => openManageUser(u)}>
                    <KeyRound size={13} /> Ngoại lệ & Kho
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        <Pagination
          page={page}
          pageSize={pageSize}
          totalCount={users.length}
          onPageChange={setPage}
          onPageSizeChange={(next) => {
            setPageSize(next);
            setPage(1);
          }}
          itemLabel="tài khoản"
        />
      </div>

      {selectedUser && (
        <div className="form-grid">
          <div className="card form-section">
            <h3 style={{ display: 'flex', alignItems: 'center', gap: '0.45rem' }}>
              <ShieldBan size={17} className="text-error" /> Quyền ngoại lệ (Explicit Deny / Allow) — {selectedUser.username}
            </h3>
            <p className="text-muted" style={{ fontSize: '0.83rem' }}>
              <strong>Explicit DENY</strong> luôn thắng quyền kế thừa từ Vai trò (ví dụ: nhân viên xem được danh mục nhưng bị khóa xem giá vốn).
            </p>
            <div className="input-field">
              <label>Mã quyền cần áp ngoại lệ</label>
              <input value={overridePerm} onChange={(e) => setOverridePerm(e.target.value)} placeholder="product.products.view_cost" />
            </div>
            <div className="input-field">
              <label>Hiệu lực</label>
              <select value={overrideEffect} onChange={(e) => setOverrideEffect(e.target.value)}>
                <option value="DENY">DENY — Chặn tuyệt đối (Ưu tiên cao nhất)</option>
                <option value="ALLOW">ALLOW — Cấp ngoại lệ riêng</option>
                <option value="REMOVE">REMOVE — Gỡ bỏ ngoại lệ</option>
              </select>
            </div>
            <div className="input-field">
              <label>Lý do ghi vào Audit Log</label>
              <input value={overrideReason} onChange={(e) => setOverrideReason(e.target.value)} />
            </div>
            <button type="button" className="btn-primary" style={{ alignSelf: 'flex-start' }} onClick={handleApplyOverride}>
              Áp dụng Quyền ngoại lệ
            </button>
          </div>

          <div className="card form-section">
            <h3 style={{ display: 'flex', alignItems: 'center', gap: '0.45rem' }}>
              <Warehouse size={17} className="text-primary" /> Gán Kho & Chi nhánh (Data Scope)
            </h3>
            <p className="text-muted" style={{ fontSize: '0.83rem' }}>
              Giới hạn các mã Kho / Chi nhánh nhân sự được phép thao tác khi Data Scope là <code>WAREHOUSE</code> hoặc <code>BRANCH</code>.
            </p>
            <div className="input-field">
              <label>Mã Kho được phép (cách nhau bởi dấu phẩy)</label>
              <input value={warehousesText} onChange={(e) => setWarehousesText(e.target.value)} placeholder="HCM-MAIN, HN-NORTH" />
            </div>
            <div className="input-field">
              <label>Mã Chi nhánh được phép</label>
              <input value={branchesText} onChange={(e) => setBranchesText(e.target.value)} placeholder="BR-HCM-Q1" />
            </div>
            <div style={{ display: 'flex', gap: '0.5rem' }}>
              <button type="button" className="btn-primary" onClick={handleSaveScopes}><Users size={15} /> Lưu Phạm vi</button>
              <button type="button" className="btn-outline" onClick={() => setSelectedUser(null)}>Đóng</button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

export default UserManagement;
