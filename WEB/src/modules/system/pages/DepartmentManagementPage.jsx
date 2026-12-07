import { useCallback, useEffect, useState } from 'react';
import { Building, CheckCircle2, Globe, Network, Plus, RefreshCw, ShieldAlert, Trash2 } from 'lucide-react';
import { saasService } from '../../../services/saasService';
import { iamAdminService } from '../../../services/iamAdminService';
import { useTenantAuth } from '../../../context/TenantAuthContext';

const DATA_SCOPES = ['TENANT', 'BRANCH', 'WAREHOUSE', 'DEPARTMENT', 'OWN'];

export default function DepartmentManagementPage() {
  const { activeOrg, licenseInfo } = useTenantAuth();
  const [tab, setTab] = useState('DEPARTMENTS'); // DEPARTMENTS | BRANCHES | DOMAINS
  const [departments, setDepartments] = useState([]);
  const [branches, setBranches] = useState([]);
  const [domains, setDomains] = useState([]);
  const [roles, setRoles] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  // Form states
  const [deptForm, setDeptForm] = useState({
    departmentCode: '',
    departmentName: '',
    branchId: '',
    defaultRoleId: '',
    defaultDataScope: 'BRANCH',
    description: '',
  });
  const [branchForm, setBranchForm] = useState({
    branchCode: '',
    branchName: '',
    addressLine: '',
    phoneNumber: '',
    defaultWarehouseRef: '',
  });
  const [domainForm, setDomainForm] = useState({
    domainType: 'CUSTOM_DOMAIN',
    hostname: '',
    isPrimary: false,
  });

  const loadAll = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [deptRes, brRes, roleRes] = await Promise.all([
        saasService.getDepartments(),
        saasService.getBranches(),
        iamAdminService.getRoles().catch(() => ({ data: [] })),
      ]);
      setDepartments(Array.isArray(deptRes?.data) ? deptRes.data : []);
      setBranches(Array.isArray(brRes?.data) ? brRes.data : []);
      setRoles(Array.isArray(roleRes?.data) ? roleRes.data : []);
      try {
        const domRes = await saasService.getTenantDomains();
        setDomains(Array.isArray(domRes?.data) ? domRes.data : []);
      } catch {
        setDomains([]);
      }
    } catch (err) {
      setError(err?.message || 'Không thể tải cơ cấu tổ chức.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  const handleCreateDept = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await saasService.createDepartment({
        ...deptForm,
        branchId: deptForm.branchId || null,
        defaultRoleId: deptForm.defaultRoleId || null,
      });
      setNotice('Đã tạo bộ phận mới và cấu hình vai trò mặc định thành công.');
      setDeptForm({ departmentCode: '', departmentName: '', branchId: '', defaultRoleId: '', defaultDataScope: 'BRANCH', description: '' });
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Không thể tạo bộ phận.');
    }
  };

  const handleDeleteDept = async (id) => {
    setError('');
    setNotice('');
    try {
      await saasService.deleteDepartment(id);
      setNotice('Đã vô hiệu hóa bộ phận.');
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Không thể xóa bộ phận đang có nhân viên hoạt động.');
    }
  };

  const handleCreateBranch = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await saasService.createBranch(branchForm);
      setNotice('Đã tạo chi nhánh mới thành công.');
      setBranchForm({ branchCode: '', branchName: '', addressLine: '', phoneNumber: '', defaultWarehouseRef: '' });
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Không thể tạo chi nhánh (kiểm tra hạn mức MaxBranches của gói License).');
    }
  };

  const handleAddDomain = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await saasService.upsertTenantDomain(domainForm);
      setNotice('Đã đăng ký tên miền Storefront thành công.');
      setDomainForm({ domainType: 'CUSTOM_DOMAIN', hostname: '', isPrimary: false });
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Không thể thêm tên miền (gói Enterprise hỗ trợ Custom Domain).');
    }
  };

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', margin: 0 }}>
            <Network size={24} /> Cơ Cấu Tổ Chức — Bộ Phận, Chi Nhánh & Tên Miền
          </h1>
          <p className="text-muted" style={{ margin: '0.25rem 0 0' }}>
            Thiết lập bộ phận & vai trò mặc định để phân quyền nhanh cho nhân viên của <strong>{activeOrg?.organizationName}</strong>.
          </p>
        </div>
        <button type="button" className="btn-secondary" onClick={loadAll} disabled={loading}>
          <RefreshCw size={15} /> Làm mới
        </button>
      </div>

      {error && (
        <div className="alert alert-danger" role="alert" style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
          <ShieldAlert size={18} /> <span>{error}</span>
        </div>
      )}
      {notice && (
        <div className="alert alert-success" role="status" style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
          <CheckCircle2 size={18} /> <span>{notice}</span>
        </div>
      )}

      {/* Tabs */}
      <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
        <button type="button" className={tab === 'DEPARTMENTS' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('DEPARTMENTS')}>
          <Network size={15} /> Bộ phận / Phòng ban ({departments.length})
        </button>
        <button type="button" className={tab === 'BRANCHES' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('BRANCHES')}>
          <Building size={15} /> Chi nhánh ({branches.length}{licenseInfo?.maxBranches ? ` / ${licenseInfo.maxBranches}` : ''})
        </button>
        <button type="button" className={tab === 'DOMAINS' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('DOMAINS')}>
          <Globe size={15} /> Tên miền Storefront ({domains.length})
        </button>
      </div>

      {tab === 'DEPARTMENTS' && (
        <div style={{ display: 'grid', gridTemplateColumns: 'minmax(300px, 360px) 1fr', gap: '1rem', alignItems: 'start' }}>
          <form className="card" onSubmit={handleCreateDept} style={{ padding: '1rem', display: 'flex', flexDirection: 'column', gap: '0.65rem' }}>
            <h3 style={{ margin: 0 }}>Thêm Bộ Phận Mới</h3>
            <div>
              <label className="form-label">Mã bộ phận *</label>
              <input className="form-input" required placeholder="VD: KITCHEN_BAR, CASHIER" value={deptForm.departmentCode}
                onChange={(e) => setDeptForm({ ...deptForm, departmentCode: e.target.value.toUpperCase() })} />
            </div>
            <div>
              <label className="form-label">Tên bộ phận *</label>
              <input className="form-input" required placeholder="VD: Bộ phận Pha chế & Bếp" value={deptForm.departmentName}
                onChange={(e) => setDeptForm({ ...deptForm, departmentName: e.target.value })} />
            </div>
            <div>
              <label className="form-label">Thuộc Chi nhánh</label>
              <select className="form-input" value={deptForm.branchId} onChange={(e) => setDeptForm({ ...deptForm, branchId: e.target.value })}>
                <option value="">Toàn doanh nghiệp</option>
                {branches.map((b) => (
                  <option key={b.BranchId || b.branchId} value={b.BranchId || b.branchId}>
                    {b.BranchName || b.branchName} ({b.BranchCode || b.branchCode})
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="form-label">Vai trò phân quyền mặc định</label>
              <select className="form-input" value={deptForm.defaultRoleId} onChange={(e) => setDeptForm({ ...deptForm, defaultRoleId: e.target.value })}>
                <option value="">— Chọn vai trò mặc định —</option>
                {roles.map((r) => (
                  <option key={r.roleId || r.RoleId} value={r.roleId || r.RoleId}>
                    {r.roleName || r.RoleName} ({r.roleCode || r.RoleCode})
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="form-label">Phạm vi dữ liệu mặc định</label>
              <select className="form-input" value={deptForm.defaultDataScope} onChange={(e) => setDeptForm({ ...deptForm, defaultDataScope: e.target.value })}>
                {DATA_SCOPES.map((s) => <option key={s} value={s}>{s}</option>)}
              </select>
            </div>
            <div>
              <label className="form-label">Mô tả nhiệm vụ</label>
              <input className="form-input" value={deptForm.description} onChange={(e) => setDeptForm({ ...deptForm, description: e.target.value })} />
            </div>
            <button type="submit" className="btn-primary"><Plus size={15} /> Lưu bộ phận</button>
          </form>

          <div className="card" style={{ overflowX: 'auto' }}>
            <table className="data-table" style={{ width: '100%' }}>
              <thead>
                <tr>
                  <th>Mã & Tên Bộ phận</th>
                  <th>Chi nhánh</th>
                  <th>Vai trò mặc định</th>
                  <th>Phạm vi</th>
                  <th>Nhân sự</th>
                  <th style={{ textAlign: 'right' }}>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {departments.map((d) => {
                  const id = d.DepartmentId || d.departmentId;
                  return (
                    <tr key={id}>
                      <td>
                        <div style={{ fontWeight: 600 }}>{d.DepartmentName || d.departmentName}</div>
                        <div className="text-muted" style={{ fontSize: '0.78rem' }}><code>{d.DepartmentCode || d.departmentCode}</code></div>
                      </td>
                      <td>{d.BranchName || d.branchName || 'Toàn công ty'}</td>
                      <td><span className="badge">{d.DefaultRoleName || d.DefaultRoleCode || '—'}</span></td>
                      <td><code>{d.DefaultDataScope || d.defaultDataScope}</code></td>
                      <td>{d.ActiveMemberCount ?? 0}</td>
                      <td style={{ textAlign: 'right' }}>
                        <button type="button" className="btn-secondary" onClick={() => handleDeleteDept(id)} title="Vô hiệu hóa bộ phận">
                          <Trash2 size={14} />
                        </button>
                      </td>
                    </tr>
                  );
                })}
                {departments.length === 0 && (
                  <tr><td colSpan={6} style={{ textAlign: 'center', padding: '1.2rem' }}>Chưa có bộ phận nào.</td></tr>
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'BRANCHES' && (
        <div style={{ display: 'grid', gridTemplateColumns: 'minmax(300px, 360px) 1fr', gap: '1rem', alignItems: 'start' }}>
          <form className="card" onSubmit={handleCreateBranch} style={{ padding: '1rem', display: 'flex', flexDirection: 'column', gap: '0.65rem' }}>
            <h3 style={{ margin: 0 }}>Thêm Chi Nhánh Mới</h3>
            <div>
              <label className="form-label">Mã chi nhánh *</label>
              <input className="form-input" required placeholder="VD: CN-Q1" value={branchForm.branchCode}
                onChange={(e) => setBranchForm({ ...branchForm, branchCode: e.target.value.toUpperCase() })} />
            </div>
            <div>
              <label className="form-label">Tên chi nhánh *</label>
              <input className="form-input" required placeholder="VD: Chi nhánh Quận 1" value={branchForm.branchName}
                onChange={(e) => setBranchForm({ ...branchForm, branchName: e.target.value })} />
            </div>
            <div>
              <label className="form-label">Địa chỉ</label>
              <input className="form-input" value={branchForm.addressLine} onChange={(e) => setBranchForm({ ...branchForm, addressLine: e.target.value })} />
            </div>
            <div>
              <label className="form-label">Số điện thoại</label>
              <input className="form-input" value={branchForm.phoneNumber} onChange={(e) => setBranchForm({ ...branchForm, phoneNumber: e.target.value })} />
            </div>
            <div>
              <label className="form-label">Mã Kho mặc định</label>
              <input className="form-input" placeholder="VD: HCM-MAIN" value={branchForm.defaultWarehouseRef}
                onChange={(e) => setBranchForm({ ...branchForm, defaultWarehouseRef: e.target.value.toUpperCase() })} />
            </div>
            <button type="submit" className="btn-primary"><Plus size={15} /> Tạo chi nhánh</button>
          </form>

          <div className="card" style={{ overflowX: 'auto' }}>
            <table className="data-table" style={{ width: '100%' }}>
              <thead>
                <tr>
                  <th>Mã CN</th>
                  <th>Tên Chi nhánh</th>
                  <th>Kho mặc định</th>
                  <th>Nhân sự</th>
                  <th>Trạng thái</th>
                </tr>
              </thead>
              <tbody>
                {branches.map((b) => (
                  <tr key={b.BranchId || b.branchId}>
                    <td><code>{b.BranchCode || b.branchCode}</code></td>
                    <td>
                      <strong>{b.BranchName || b.branchName}</strong>
                      {(b.IsHeadquarters || b.isHeadquarters) && <span className="badge badge-primary" style={{ marginLeft: 6 }}>Trụ sở chính</span>}
                      <div className="text-muted" style={{ fontSize: '0.78rem' }}>{b.AddressLine || b.addressLine || ''}</div>
                    </td>
                    <td><code>{b.DefaultWarehouseRef || b.defaultWarehouseRef || '—'}</code></td>
                    <td>{b.ActiveStaffCount ?? 0}</td>
                    <td><span className="badge badge-success">ACTIVE</span></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'DOMAINS' && (
        <div style={{ display: 'grid', gridTemplateColumns: 'minmax(300px, 380px) 1fr', gap: '1rem', alignItems: 'start' }}>
          <form className="card" onSubmit={handleAddDomain} style={{ padding: '1rem', display: 'flex', flexDirection: 'column', gap: '0.65rem' }}>
            <h3 style={{ margin: 0 }}>Đăng Ký Tên Miền Riêng (Storefront)</h3>
            <p className="text-muted" style={{ fontSize: '0.82rem', margin: 0 }}>
              Link gian hàng mặc định luôn sẵn sàng tại: <code>/s/{activeOrg?.slug}</code>
            </p>
            <div>
              <label className="form-label">Loại tên miền</label>
              <select className="form-input" value={domainForm.domainType} onChange={(e) => setDomainForm({ ...domainForm, domainType: e.target.value })}>
                <option value="CUSTOM_DOMAIN">Custom Domain (VD: vangkimphat.vn)</option>
                <option value="SUBDOMAIN">Subdomain (VD: kimphat.erp-elite.vn)</option>
              </select>
            </div>
            <div>
              <label className="form-label">Hostname *</label>
              <input className="form-input" required placeholder="vangkimphat.vn" value={domainForm.hostname}
                onChange={(e) => setDomainForm({ ...domainForm, hostname: e.target.value.toLowerCase().trim() })} />
            </div>
            <label style={{ display: 'flex', alignItems: 'center', gap: '0.4rem', fontSize: '0.86rem' }}>
              <input type="checkbox" checked={domainForm.isPrimary} onChange={(e) => setDomainForm({ ...domainForm, isPrimary: e.target.checked })} />
              Đặt làm tên miền chính
            </label>
            <button type="submit" className="btn-primary"><Plus size={15} /> Lưu tên miền</button>
          </form>

          <div className="card" style={{ overflowX: 'auto' }}>
            <table className="data-table" style={{ width: '100%' }}>
              <thead>
                <tr>
                  <th>Hostname</th>
                  <th>Loại</th>
                  <th>Xác thực DNS</th>
                  <th>Mặc định</th>
                </tr>
              </thead>
              <tbody>
                {domains.map((dom) => (
                  <tr key={dom.DomainId || dom.domainId}>
                    <td><code>{dom.Hostname || dom.hostname}</code></td>
                    <td><span className="badge">{dom.DomainType || dom.domainType}</span></td>
                    <td><span className="badge badge-success">{dom.VerificationStatus || dom.verificationStatus}</span></td>
                    <td>{(dom.IsPrimary || dom.isPrimary) ? 'Chính' : 'Phụ'}</td>
                  </tr>
                ))}
                {domains.length === 0 && (
                  <tr><td colSpan={4} style={{ textAlign: 'center', padding: '1.2rem' }}>Chưa cấu hình tên miền riêng.</td></tr>
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}
