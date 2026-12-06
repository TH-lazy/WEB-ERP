import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  AlertCircle,
  CheckCircle,
  CheckSquare,
  Database,
  Plus,
  RefreshCw,
  Save,
  ShieldCheck,
  Square,
  Users,
} from 'lucide-react';
import { iamAdminService } from '../../../services/iamAdminService';
import { useTenantAuth } from '../../../context/TenantAuthContext';

const FALLBACK_PERMISSIONS = [
  { permissionCode: 'crm.customers.view', permissionName: 'Xem khách hàng', moduleCode: 'CRM', moduleName: 'Khách hàng (CRM)', actionCode: 'view' },
  { permissionCode: 'crm.customers.create', permissionName: 'Thêm khách hàng', moduleCode: 'CRM', moduleName: 'Khách hàng (CRM)', actionCode: 'create' },
  { permissionCode: 'crm.customers.update', permissionName: 'Sửa khách hàng', moduleCode: 'CRM', moduleName: 'Khách hàng (CRM)', actionCode: 'update' },
  { permissionCode: 'crm.customers.delete', permissionName: 'Xóa khách hàng', moduleCode: 'CRM', moduleName: 'Khách hàng (CRM)', actionCode: 'delete' },
  { permissionCode: 'crm.customers.export', permissionName: 'Xuất khách hàng', moduleCode: 'CRM', moduleName: 'Khách hàng (CRM)', actionCode: 'export' },
  { permissionCode: 'product.products.view', permissionName: 'Xem sản phẩm', moduleCode: 'PRODUCT', moduleName: 'Sản phẩm & Danh mục', actionCode: 'view' },
  { permissionCode: 'product.products.create', permissionName: 'Tạo sản phẩm', moduleCode: 'PRODUCT', moduleName: 'Sản phẩm & Danh mục', actionCode: 'create' },
  { permissionCode: 'product.products.update', permissionName: 'Sửa sản phẩm', moduleCode: 'PRODUCT', moduleName: 'Sản phẩm & Danh mục', actionCode: 'update' },
  { permissionCode: 'product.products.delete', permissionName: 'Xóa sản phẩm', moduleCode: 'PRODUCT', moduleName: 'Sản phẩm & Danh mục', actionCode: 'delete' },
  { permissionCode: 'product.products.view_cost', permissionName: 'Xem giá vốn', moduleCode: 'PRODUCT', moduleName: 'Sản phẩm & Danh mục', actionCode: 'view_cost' },
  { permissionCode: 'order.orders.view', permissionName: 'Xem đơn bán', moduleCode: 'ORDER', moduleName: 'Đơn bán hàng & POS', actionCode: 'view' },
  { permissionCode: 'order.orders.create', permissionName: 'Tạo đơn / POS', moduleCode: 'ORDER', moduleName: 'Đơn bán hàng & POS', actionCode: 'create' },
  { permissionCode: 'order.orders.update', permissionName: 'Cập nhật / Thu tiền', moduleCode: 'ORDER', moduleName: 'Đơn bán hàng & POS', actionCode: 'update' },
  { permissionCode: 'order.orders.cancel', permissionName: 'Hủy đơn & Hoàn tiền', moduleCode: 'ORDER', moduleName: 'Đơn bán hàng & POS', actionCode: 'cancel' },
  { permissionCode: 'order.orders.approve', permissionName: 'Duyệt đơn / Trả hàng', moduleCode: 'ORDER', moduleName: 'Đơn bán hàng & POS', actionCode: 'approve' },
  { permissionCode: 'order.orders.export', permissionName: 'Xuất đơn hàng', moduleCode: 'ORDER', moduleName: 'Đơn bán hàng & POS', actionCode: 'export' },
  { permissionCode: 'inventory.stock.view', permissionName: 'Xem tồn kho', moduleCode: 'INVENTORY', moduleName: 'Kho hàng & Tồn kho', actionCode: 'view' },
  { permissionCode: 'inventory.stock.receipt', permissionName: 'Nhập kho (GRN)', moduleCode: 'INVENTORY', moduleName: 'Kho hàng & Tồn kho', actionCode: 'receipt' },
  { permissionCode: 'inventory.stock.issue', permissionName: 'Xuất kho', moduleCode: 'INVENTORY', moduleName: 'Kho hàng & Tồn kho', actionCode: 'issue' },
  { permissionCode: 'inventory.stock.adjust', permissionName: 'Kiểm kê / Điều chỉnh', moduleCode: 'INVENTORY', moduleName: 'Kho hàng & Tồn kho', actionCode: 'adjust' },
  { permissionCode: 'inventory.stock.transfer', permissionName: 'Điều chuyển kho', moduleCode: 'INVENTORY', moduleName: 'Kho hàng & Tồn kho', actionCode: 'transfer' },
  { permissionCode: 'inventory.stock.approve', permissionName: 'Duyệt phiếu kho', moduleCode: 'INVENTORY', moduleName: 'Kho hàng & Tồn kho', actionCode: 'approve' },
  { permissionCode: 'purchase.orders.view', permissionName: 'Xem PO', moduleCode: 'PURCHASE', moduleName: 'Mua hàng & NCC', actionCode: 'view' },
  { permissionCode: 'purchase.orders.create', permissionName: 'Tạo PO', moduleCode: 'PURCHASE', moduleName: 'Mua hàng & NCC', actionCode: 'create' },
  { permissionCode: 'purchase.orders.approve', permissionName: 'Duyệt PO', moduleCode: 'PURCHASE', moduleName: 'Mua hàng & NCC', actionCode: 'approve' },
  { permissionCode: 'purchase.suppliers.manage', permissionName: 'Quản lý NCC', moduleCode: 'PURCHASE', moduleName: 'Mua hàng & NCC', actionCode: 'manage' },
  { permissionCode: 'report.analytics.view', permissionName: 'Xem báo cáo', moduleCode: 'REPORT', moduleName: 'Báo cáo & Thống kê', actionCode: 'view' },
  { permissionCode: 'report.analytics.export', permissionName: 'Xuất báo cáo', moduleCode: 'REPORT', moduleName: 'Báo cáo & Thống kê', actionCode: 'export' },
  { permissionCode: 'identity.users.manage', permissionName: 'Quản lý tài khoản', moduleCode: 'IDENTITY', moduleName: 'Người dùng & Phân quyền', actionCode: 'manage' },
  { permissionCode: 'identity.roles.manage', permissionName: 'Quản lý vai trò', moduleCode: 'IDENTITY', moduleName: 'Người dùng & Phân quyền', actionCode: 'manage' },
  { permissionCode: 'identity.permissions.manage', permissionName: 'Ma trận quyền & Scope', moduleCode: 'IDENTITY', moduleName: 'Người dùng & Phân quyền', actionCode: 'manage' },
  { permissionCode: 'identity.audit.view', permissionName: 'Xem nhật ký quyền', moduleCode: 'IDENTITY', moduleName: 'Người dùng & Phân quyền', actionCode: 'view' },
  { permissionCode: 'settings.system.view', permissionName: 'Xem thiết lập', moduleCode: 'SETTINGS', moduleName: 'Thiết lập & Tính năng', actionCode: 'view' },
  { permissionCode: 'settings.system.update', permissionName: 'Sửa thiết lập System', moduleCode: 'SETTINGS', moduleName: 'Thiết lập & Tính năng', actionCode: 'update' },
  { permissionCode: 'settings.tenant.update', permissionName: 'Sửa thiết lập Tenant', moduleCode: 'SETTINGS', moduleName: 'Thiết lập & Tính năng', actionCode: 'update' },
  { permissionCode: 'settings.features.manage', permissionName: 'Quản lý Feature Flags', moduleCode: 'SETTINGS', moduleName: 'Thiết lập & Tính năng', actionCode: 'manage' },
];

const FALLBACK_SCOPES = [
  { scopeCode: 'ALL', scopeName: 'Toàn hệ thống (cho phép)' },
  { scopeCode: 'TENANT', scopeName: 'Toàn doanh nghiệp (Organization)' },
  { scopeCode: 'COMPANY', scopeName: 'Theo công ty thành viên' },
  { scopeCode: 'BRANCH', scopeName: 'Theo chi nhánh được phân công' },
  { scopeCode: 'DEPARTMENT', scopeName: 'Theo phòng ban' },
  { scopeCode: 'WAREHOUSE', scopeName: 'Theo kho hàng được cấp quyền' },
  { scopeCode: 'TEAM', scopeName: 'Theo nhóm bán hàng' },
  { scopeCode: 'OWN', scopeName: 'Chỉ dữ liệu của bản thân' },
  { scopeCode: 'CUSTOM', scopeName: 'Phạm vi tùy chỉnh (ABAC)' },
];

const FALLBACK_ROLES = [
  { roleId: 'role-admin', roleCode: 'ADMIN', roleName: 'Quản trị hệ thống', description: 'Toàn quyền doanh nghiệp', isSystemRole: true, userCount: 3, permissionCount: 36, permissionVersion: 1 },
  { roleId: 'role-store', roleCode: 'STORE_MANAGER', roleName: 'Quản lý Cửa hàng', description: 'Vận hành bán hàng, kho, báo cáo chi nhánh', isSystemRole: false, userCount: 2, permissionCount: 24, permissionVersion: 1 },
  { roleId: 'role-sales', roleCode: 'SALE_STAFF', roleName: 'Nhân viên bán hàng', description: 'POS, đơn bán, khách hàng, báo cáo', isSystemRole: false, userCount: 1, permissionCount: 11, permissionVersion: 1 },
  { roleId: 'role-wh', roleCode: 'WAREHOUSE_MANAGER', roleName: 'Trưởng kho', description: 'Quản trị nhập/xuất/chuyển/kiểm kê kho', isSystemRole: false, userCount: 1, permissionCount: 12, permissionVersion: 1 },
  { roleId: 'role-acc', roleCode: 'ACCOUNTANT', roleName: 'Kế toán', description: 'Đối soát báo cáo, công nợ, giá vốn', isSystemRole: false, userCount: 1, permissionCount: 10, permissionVersion: 1 },
];

function RolePermission() {
  const { activeOrg } = useTenantAuth();
  const [apiMode, setApiMode] = useState('checking');
  const [overview, setOverview] = useState(null);
  const [roles, setRoles] = useState([]);
  const [catalog, setCatalog] = useState(FALLBACK_PERMISSIONS);
  const [scopesCatalog, setScopesCatalog] = useState(FALLBACK_SCOPES);
  const [selectedRoleId, setSelectedRoleId] = useState(null);
  const [grantedSet, setGrantedSet] = useState(new Set());
  const [roleScopes, setRoleScopes] = useState({});
  const [activeTab, setActiveTab] = useState('matrix');
  const [saving, setSaving] = useState(false);
  const [feedback, setFeedback] = useState(null);
  const [showNewRole, setShowNewRole] = useState(false);
  const [newRole, setNewRole] = useState({ roleCode: '', roleName: '', description: '' });

  const loadRoleMatrix = useCallback(async (roleId, roleCode, allPerms) => {
    setSelectedRoleId(roleId);
    try {
      const mat = await iamAdminService.getRoleMatrix(roleId);
      setGrantedSet(new Set(mat?.grantedPermissions || []));
      const map = {};
      (mat?.dataScopes || []).forEach((s) => {
        map[s.moduleCode] = s.scopeCode;
      });
      setRoleScopes(map);
    } catch {
      if (roleCode === 'ADMIN') {
        setGrantedSet(new Set(allPerms.map((p) => p.permissionCode)));
        setRoleScopes({ CRM: 'TENANT', PRODUCT: 'TENANT', ORDER: 'TENANT', INVENTORY: 'TENANT', PURCHASE: 'TENANT', REPORT: 'TENANT' });
      } else if (roleCode === 'SALE_STAFF') {
        setGrantedSet(new Set(['crm.customers.view', 'crm.customers.create', 'crm.customers.update', 'product.products.view', 'order.orders.view', 'order.orders.create', 'order.orders.update', 'inventory.stock.view', 'report.analytics.view', 'settings.system.view']));
        setRoleScopes({ CRM: 'BRANCH', ORDER: 'BRANCH', INVENTORY: 'WAREHOUSE', REPORT: 'BRANCH' });
      } else {
        setGrantedSet(new Set(['product.products.view', 'inventory.stock.view', 'inventory.stock.receipt', 'inventory.stock.issue', 'inventory.stock.transfer', 'inventory.stock.adjust', 'report.analytics.view']));
        setRoleScopes({ INVENTORY: 'WAREHOUSE', PURCHASE: 'BRANCH' });
      }
    }
  }, []);

  const loadAll = useCallback(async () => {
    try {
      const [ovRes, roleRes, permRes, scopeRes] = await Promise.allSettled([
        iamAdminService.getOverview(),
        iamAdminService.getRoles(),
        iamAdminService.getPermissionCatalog(),
        iamAdminService.getDataScopeCatalog(),
      ]);
      if (roleRes.status !== 'fulfilled') {
        throw roleRes.reason || new Error('Không tải được danh sách vai trò.');
      }
      const roleList = Array.isArray(roleRes.value) ? roleRes.value : [];
      const permList = permRes.status === 'fulfilled' && Array.isArray(permRes.value) ? permRes.value : [];
      const scopeList = scopeRes.status === 'fulfilled' && Array.isArray(scopeRes.value) ? scopeRes.value : [];
      if (ovRes.status === 'fulfilled' && ovRes.value) setOverview(ovRes.value);
      setRoles(roleList);
      const perms = permList.length > 0 ? permList : FALLBACK_PERMISSIONS;
      setCatalog(perms);
      if (scopeList.length > 0) setScopesCatalog(scopeList);
      setApiMode('live');
      if (roleList.length > 0) {
        const first = roleList[0];
        await loadRoleMatrix(first.roleId, first.roleCode, perms);
      }
    } catch (err) {
      console.warn('[RolePermission] Live IAM fetch failed, falling back to mock:', err?.message || err);
      setOverview({ totalStaffUsers: 4, activeStaffUsers: 4, totalRoles: 5, totalPermissions: FALLBACK_PERMISSIONS.length, totalBranches: 4, totalWarehouses: 5, totalAuditLogs: 12 });
      setRoles(FALLBACK_ROLES);
      setCatalog(FALLBACK_PERMISSIONS);
      setScopesCatalog(FALLBACK_SCOPES);
      setApiMode('mock');
      await loadRoleMatrix(FALLBACK_ROLES[0].roleId, FALLBACK_ROLES[0].roleCode, FALLBACK_PERMISSIONS);
    }
  }, [loadRoleMatrix]);

  useEffect(() => {
    const t = setTimeout(() => {
      loadAll();
    }, 0);
    return () => clearTimeout(t);
  }, [loadAll]);

  const groupedModules = useMemo(() => {
    const map = new Map();
    catalog.forEach((p) => {
      if (!map.has(p.moduleCode)) {
        map.set(p.moduleCode, { moduleCode: p.moduleCode, moduleName: p.moduleName || p.moduleCode, items: [] });
      }
      map.get(p.moduleCode).items.push(p);
    });
    return Array.from(map.values());
  }, [catalog]);

  const selectedRole = roles.find((r) => r.roleId === selectedRoleId);

  const togglePermission = (code) => {
    setGrantedSet((prev) => {
      const next = new Set(prev);
      if (next.has(code)) next.delete(code);
      else next.add(code);
      return next;
    });
  };

  const toggleModuleAll = (items, selectAll) => {
    setGrantedSet((prev) => {
      const next = new Set(prev);
      items.forEach((p) => {
        if (selectAll) next.add(p.permissionCode);
        else next.delete(p.permissionCode);
      });
      return next;
    });
  };

  const handleSaveMatrix = async () => {
    if (!selectedRole) return;
    setSaving(true);
    setFeedback(null);
    try {
      const res = await iamAdminService.updateRolePermissions(selectedRole.roleId, Array.from(grantedSet));
      setFeedback({
        type: 'success',
        text: `Đã lưu ${grantedSet.size} quyền cho vai trò "${selectedRole.roleName}" (PermissionVersion v${res?.permissionVersion ?? 'mới'} · Đã phát sự kiện RolePermissionsChanged).`,
      });
      await loadAll();
    } catch (err) {
      setFeedback({
        type: apiMode === 'mock' ? 'success' : 'error',
        text: apiMode === 'mock'
          ? `[Demo Offline] Đã cập nhật tạm ${grantedSet.size} quyền cho vai trò "${selectedRole.roleName}".`
          : err.message || 'Không thể lưu ma trận phân quyền.',
      });
    } finally {
      setSaving(false);
    }
  };

  const handleSaveScopes = async () => {
    if (!selectedRole) return;
    setSaving(true);
    setFeedback(null);
    try {
      const payload = groupedModules.map((m) => ({
        moduleCode: m.moduleCode,
        scopeCode: roleScopes[m.moduleCode] || 'TENANT',
      }));
      await iamAdminService.updateRoleDataScopes(selectedRole.roleId, payload);
      setFeedback({ type: 'success', text: `Đã cập nhật Phạm vi Dữ liệu (Data Scope) cho vai trò "${selectedRole.roleName}".` });
    } catch (err) {
      setFeedback({
        type: apiMode === 'mock' ? 'success' : 'error',
        text: apiMode === 'mock'
          ? `[Demo Offline] Đã lưu Phạm vi Dữ liệu cho "${selectedRole.roleName}".`
          : err.message || 'Không thể lưu phạm vi dữ liệu.',
      });
    } finally {
      setSaving(false);
    }
  };

  const handleCreateRole = async (e) => {
    e.preventDefault();
    setFeedback(null);
    try {
      await iamAdminService.createRole(newRole);
      setShowNewRole(false);
      setNewRole({ roleCode: '', roleName: '', description: '' });
      setFeedback({ type: 'success', text: `Đã tạo vai trò mới "${newRole.roleName}".` });
      await loadAll();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể tạo vai trò mới.' });
    }
  };

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Vai trò, Ma trận Phân quyền & Phạm vi Dữ liệu</h1>
          <p>
            RBAC + PBAC (<code>{`{module}.{resource}.{action}`}</code>) + Explicit Deny + Data Scope · Tổ chức <strong>{activeOrg?.organizationCode}</strong>
          </p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${apiMode === 'live' ? 'badge-success' : 'badge-warning'}`}>
            {apiMode === 'live' ? 'Live Identity API (:5101)' : 'Chế độ Offline'}
          </span>
          <button type="button" className="btn-outline" onClick={loadAll}><RefreshCw size={15} /> Làm mới</button>
          <button type="button" className="btn-primary" onClick={() => setShowNewRole((v) => !v)}><Plus size={16} /> Thêm vai trò</button>
        </div>
      </div>

      {overview && (
        <div className="stats-grid">
          <div className="card stat-card">
            <span className="stat-title">Nhân sự hoạt động</span>
            <strong className="stat-value">{overview.activeStaffUsers} / {overview.totalStaffUsers}</strong>
          </div>
          <div className="card stat-card">
            <span className="stat-title">Vai trò định nghĩa</span>
            <strong className="stat-value">{overview.totalRoles}</strong>
          </div>
          <div className="card stat-card">
            <span className="stat-title">Mã quyền hạt mịn</span>
            <strong className="stat-value">{overview.totalPermissions}</strong>
          </div>
          <div className="card stat-card">
            <span className="stat-title">Chi nhánh & Kho cấp phép</span>
            <strong className="stat-value">{overview.totalBranches} CN · {overview.totalWarehouses} Kho</strong>
          </div>
        </div>
      )}

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={17} /> : <AlertCircle size={17} />}
          <span>{feedback.text}</span>
        </div>
      )}

      {showNewRole && (
        <form onSubmit={handleCreateRole} className="card" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', gap: '0.85rem', alignItems: 'end' }}>
          <div className="input-field">
            <label>Mã vai trò *</label>
            <input required placeholder="VD: REGIONAL_MANAGER" value={newRole.roleCode} onChange={(e) => setNewRole({ ...newRole, roleCode: e.target.value })} />
          </div>
          <div className="input-field">
            <label>Tên vai trò *</label>
            <input required placeholder="VD: Quản lý Khu vực" value={newRole.roleName} onChange={(e) => setNewRole({ ...newRole, roleName: e.target.value })} />
          </div>
          <div className="input-field">
            <label>Mô tả trách nhiệm</label>
            <input placeholder="Phạm vi nghiệp vụ..." value={newRole.description} onChange={(e) => setNewRole({ ...newRole, description: e.target.value })} />
          </div>
          <div style={{ display: 'flex', gap: '0.5rem' }}>
            <button type="submit" className="btn-primary">Tạo vai trò</button>
            <button type="button" className="btn-outline" onClick={() => setShowNewRole(false)}>Hủy</button>
          </div>
        </form>
      )}

      <div style={{ display: 'grid', gridTemplateColumns: '280px 1fr', gap: '1.25rem', alignItems: 'start' }} className="iam-role-split">
        {/* Left Role List */}
        <div className="card" style={{ padding: '1rem', display: 'grid', gap: '0.55rem' }}>
          <div style={{ fontWeight: 700, fontSize: '0.88rem', display: 'flex', alignItems: 'center', gap: '0.4rem', paddingBottom: '0.4rem', borderBottom: '1px solid var(--border-subtle)' }}>
            <ShieldCheck size={16} className="text-primary" /> Danh sách Vai trò ({roles.length})
          </div>
          {roles.map((r) => {
            const active = r.roleId === selectedRoleId;
            return (
              <button
                key={r.roleId}
                type="button"
                onClick={() => loadRoleMatrix(r.roleId, r.roleCode, catalog)}
                style={{
                  textAlign: 'left',
                  padding: '0.75rem 0.85rem',
                  borderRadius: 'var(--radius-sm)',
                  background: active ? 'var(--primary-soft)' : 'var(--bg-muted)',
                  border: active ? '1.5px solid var(--primary)' : '1px solid var(--border-subtle)',
                  color: 'var(--text-main)',
                  transition: 'var(--transition-fast)',
                }}
              >
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.4rem' }}>
                  <strong style={{ fontSize: '0.86rem' }}>{r.roleName}</strong>
                  <span className="badge badge-primary">v{r.permissionVersion || 1}</span>
                </div>
                <div className="mono text-muted" style={{ fontSize: '0.73rem', marginTop: 2 }}>{r.roleCode}</div>
                <div className="text-secondary" style={{ fontSize: '0.75rem', marginTop: '0.35rem', display: 'flex', justifyContent: 'space-between' }}>
                  <span style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}><Users size={12} /> {r.userCount} nhân sự</span>
                  <span>{r.permissionCount} quyền</span>
                </div>
              </button>
            );
          })}
        </div>

        {/* Right Permission Matrix & Data Scopes */}
        <div className="card" style={{ display: 'grid', gap: '1rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}>
            <div>
              <h3 style={{ margin: 0, fontSize: '1.05rem' }}>{selectedRole?.roleName || 'Chọn vai trò'}</h3>
              <small className="text-muted">
                Đang cấp: <strong>{grantedSet.size}</strong> / {catalog.length} mã quyền · Nguyên tắc Default Deny
              </small>
            </div>
            <div className="tabs-bar">
              <button type="button" className={`tab-btn ${activeTab === 'matrix' ? 'active' : ''}`} onClick={() => setActiveTab('matrix')}>
                <ShieldCheck size={14} /> Ma trận Quyền
              </button>
              <button type="button" className={`tab-btn ${activeTab === 'scopes' ? 'active' : ''}`} onClick={() => setActiveTab('scopes')}>
                <Database size={14} /> Phạm vi Dữ liệu (Data Scope)
              </button>
            </div>
          </div>

          {activeTab === 'matrix' ? (
            <>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.5rem', paddingBottom: '0.75rem', borderBottom: '1px solid var(--border-subtle)' }}>
                <div style={{ display: 'flex', gap: '0.5rem' }}>
                  <button type="button" className="btn-outline btn-sm" onClick={() => setGrantedSet(new Set(catalog.map((p) => p.permissionCode)))}>
                    <CheckSquare size={14} /> Chọn tất cả
                  </button>
                  <button type="button" className="btn-outline btn-sm" onClick={() => setGrantedSet(new Set())}>
                    <Square size={14} /> Bỏ chọn hết
                  </button>
                </div>
                <button type="button" className="btn-primary btn-sm" disabled={saving} onClick={handleSaveMatrix}>
                  <Save size={14} /> {saving ? 'Đang lưu...' : 'Lưu Ma trận Quyền'}
                </button>
              </div>

              <div style={{ display: 'grid', gap: '0.85rem' }}>
                {groupedModules.map((mod) => {
                  const grantedInMod = mod.items.filter((p) => grantedSet.has(p.permissionCode)).length;
                  const allSelected = grantedInMod === mod.items.length;
                  return (
                    <div key={mod.moduleCode} className="surface-muted" style={{ padding: '0.9rem 1rem' }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.65rem' }}>
                        <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
                          <strong style={{ fontSize: '0.9rem' }}>{mod.moduleName}</strong>
                          <span className="badge badge-info">{grantedInMod}/{mod.items.length}</span>
                        </div>
                        <button type="button" className="btn-text" style={{ fontSize: '0.78rem' }} onClick={() => toggleModuleAll(mod.items, !allSelected)}>
                          {allSelected ? 'Bỏ chọn phân hệ' : 'Chọn cả phân hệ'}
                        </button>
                      </div>

                      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(225px, 1fr))', gap: '0.45rem' }}>
                        {mod.items.map((perm) => {
                          const checked = grantedSet.has(perm.permissionCode);
                          return (
                            <label
                              key={perm.permissionCode}
                              style={{
                                display: 'flex',
                                alignItems: 'center',
                                gap: '0.55rem',
                                padding: '0.48rem 0.65rem',
                                borderRadius: 'var(--radius-xs)',
                                cursor: 'pointer',
                                fontSize: '0.82rem',
                                background: checked ? 'var(--success-soft)' : 'var(--bg-surface)',
                                border: checked ? '1px solid var(--success-border)' : '1px solid var(--border-subtle)',
                              }}
                            >
                              <input
                                type="checkbox"
                                checked={checked}
                                onChange={() => togglePermission(perm.permissionCode)}
                              />
                              <div style={{ minWidth: 0 }}>
                                <div style={{ fontWeight: 600, color: 'var(--text-main)' }}>{perm.permissionName}</div>
                                <span className="mono text-muted" style={{ fontSize: '0.7rem' }}>{perm.permissionCode}</span>
                              </div>
                            </label>
                          );
                        })}
                      </div>
                    </div>
                  );
                })}
              </div>
            </>
          ) : (
            <>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.75rem', flexWrap: 'wrap' }}>
                <p className="text-muted" style={{ margin: 0, fontSize: '0.84rem', maxWidth: '68ch' }}>
                  Giới hạn tập bản ghi mà Backend trả về theo từng phân hệ (ví dụ nhân viên chỉ xem tồn kho thuộc <code>WAREHOUSE</code> được phân công).
                </p>
                <button type="button" className="btn-primary btn-sm" disabled={saving} onClick={handleSaveScopes}>
                  <Save size={14} /> {saving ? 'Đang lưu...' : 'Lưu Data Scope'}
                </button>
              </div>
              <div className="table-container" style={{ border: '1px solid var(--border-subtle)' }}>
                <table className="data-table">
                  <thead>
                    <tr>
                      <th>Phân hệ (Module)</th>
                      <th>Phạm vi dữ liệu hiệu lực (Data Scope)</th>
                    </tr>
                  </thead>
                  <tbody>
                    {groupedModules.map((mod) => (
                      <tr key={mod.moduleCode}>
                        <td>
                          <strong>{mod.moduleName}</strong>
                          <div><code>{mod.moduleCode}</code></div>
                        </td>
                        <td>
                          <select
                            className="filter-select"
                            style={{ width: '100%', maxWidth: 380 }}
                            value={roleScopes[mod.moduleCode] || 'TENANT'}
                            onChange={(e) => setRoleScopes((prev) => ({ ...prev, [mod.moduleCode]: e.target.value }))}
                          >
                            {scopesCatalog.map((sc) => (
                              <option key={sc.scopeCode} value={sc.scopeCode}>
                                {sc.scopeCode} — {sc.scopeName}
                              </option>
                            ))}
                          </select>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </>
          )}
        </div>
      </div>

      <style>{`
        @media (max-width: 920px) {
          .iam-role-split { grid-template-columns: 1fr !important; }
        }
      `}</style>
    </div>
  );
}

export default RolePermission;
