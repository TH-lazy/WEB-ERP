import React, { useCallback, useEffect, useState } from 'react';
import { RefreshCw, ShieldAlert } from 'lucide-react';
import { iamAdminService } from '../../../services/iamAdminService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';

const FALLBACK_LOGS = [
  { auditId: 1, actionType: 'ROLE_PERMISSIONS_UPDATED', targetType: 'ROLE', targetName: 'Nhân viên bán hàng', actorUsername: 'admin_megamall', afterJson: '{"grantedCount":11,"permissionVersion":2}', createdAtUtc: new Date().toISOString() },
  { auditId: 2, actionType: 'USER_PERMISSION_OVERRIDE', targetType: 'USER', targetName: 'sales_megamall', actorUsername: 'admin_megamall', afterJson: '{"permissionCode":"product.products.view_cost","effect":"DENY"}', createdAtUtc: new Date().toISOString() },
];

const AuditLogsPage = () => {
  const { activeOrg } = useTenantAuth();
  const [logs, setLogs] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [actionFilter, setActionFilter] = useState('');
  const [apiMode, setApiMode] = useState('checking');

  const loadLogs = useCallback(async () => {
    try {
      const res = await iamAdminService.getAuditLogs(page, pageSize, actionFilter);
      const items = res?.items || [];
      setLogs(items);
      setTotalCount(Number(res?.totalCount ?? items.length));
      setApiMode('live');
    } catch {
      const filtered = FALLBACK_LOGS.filter((l) => !actionFilter || l.actionType === actionFilter);
      const start = (page - 1) * pageSize;
      setLogs(filtered.slice(start, start + pageSize));
      setTotalCount(filtered.length);
      setApiMode('mock');
    }
  }, [actionFilter, page, pageSize]);

  useEffect(() => {
    const t = setTimeout(() => {
      loadLogs();
    }, 0);
    return () => clearTimeout(t);
  }, [loadLogs, activeOrg?.organizationId]);

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1 className="title-gradient">Nhật ký Phân quyền & Bảo mật (Audit Logs)</h1>
          <p className="text-muted">
            Theo dõi mọi thay đổi về tài khoản, vai trò, ma trận quyền, quyền ngoại lệ Explicit Deny và Data Scope của <strong>{activeOrg?.organizationCode}</strong>.
          </p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${apiMode === 'live' ? 'badge-success' : 'badge-warning'}`} style={{ alignSelf: 'center' }}>
            {apiMode === 'live' ? 'Live Identity Audit' : 'Demo Offline'}
          </span>
          <select
            className="filter-select"
            value={actionFilter}
            onChange={(e) => {
              setActionFilter(e.target.value);
              setPage(1);
            }}
          >
            <option value="">Tất cả loại hành động</option>
            <option value="USER_CREATED">USER_CREATED</option>
            <option value="USER_ROLES_UPDATED">USER_ROLES_UPDATED</option>
            <option value="USER_PERMISSION_OVERRIDE">USER_PERMISSION_OVERRIDE</option>
            <option value="ROLE_PERMISSIONS_UPDATED">ROLE_PERMISSIONS_UPDATED</option>
            <option value="ROLE_DATA_SCOPES_UPDATED">ROLE_DATA_SCOPES_UPDATED</option>
          </select>
          <button type="button" className="btn-outline" onClick={loadLogs}><RefreshCw size={15} /> Làm mới</button>
        </div>
      </div>

      <div className="table-container glass" style={{ marginTop: '1.1rem' }}>
        <table className="data-table">
          <thead>
            <tr>
              <th>Thời gian</th>
              <th>Hành động</th>
              <th>Đối tượng</th>
              <th>Người thực hiện</th>
              <th>Chi tiết thay đổi (Snapshot)</th>
            </tr>
          </thead>
          <tbody>
            {logs.length === 0 ? (
              <tr>
                <td colSpan="5" style={{ textAlign: 'center', padding: '2rem' }}>
                  <ShieldAlert size={18} /> Chưa có bản ghi nhật ký phân quyền nào.
                </td>
              </tr>
            ) : logs.map((l) => (
              <tr key={l.auditId}>
                <td>{new Date(l.createdAtUtc).toLocaleString('vi-VN')}</td>
                <td><span className="badge badge-info">{l.actionType}</span></td>
                <td>
                  <strong>{l.targetName || l.targetId}</strong>
                  <div><small className="text-dim">{l.targetType}</small></div>
                </td>
                <td><code>{l.actorUsername || 'system'}</code></td>
                <td><code style={{ fontSize: '0.76rem' }}>{l.afterJson || '-'}</code></td>
              </tr>
            ))}
          </tbody>
        </table>
        <Pagination
          page={page}
          pageSize={pageSize}
          totalCount={totalCount}
          onPageChange={setPage}
          onPageSizeChange={(next) => {
            setPageSize(next);
            setPage(1);
          }}
          itemLabel="nhật ký"
        />
      </div>
    </div>
  );
};

export default AuditLogsPage;
