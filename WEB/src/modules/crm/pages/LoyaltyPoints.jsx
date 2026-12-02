import { useEffect, useState } from 'react';
import { Award, CheckCircle, Gift, Globe2, History, Scale, Search, Shield, Star, TrendingUp } from 'lucide-react';
import Pagination from '../../../components/Pagination';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { crmService } from '../../../services/crmService';
import { formatVnd } from '../../../data/multiIndustrySeed';

function LoyaltyPoints() {
  const { activeOrg, activeOrgId } = useTenantAuth();
  const isEcosystem = activeOrg?.customerAuthMode === 'ECOSYSTEM_SSO';

  const [rows, setRows] = useState([]);
  const [settlementRows, setSettlementRows] = useState([]);
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [msg, setMsg] = useState('');

  useEffect(() => {
    let alive = true;
    (async () => {
      try {
        const paged = await crmService.getCustomers('', 1, 100);
        const list = Array.isArray(paged?.items) ? paged.items : [];
        if (alive) {
          setRows(
            list.map((c) => ({
              id: c.customerCode || c.customerId,
              name: c.customerName || c.fullName || 'Khách hàng',
              points: Number(c.loyaltyPoints ?? c.pointsBalance ?? 0),
              rank: c.groupName || c.tierName || 'Thành viên',
              spent: Number(c.totalSpent ?? c.lifetimeSpent ?? 0),
            }))
          );
        }
      } catch {
        if (alive) setRows([]);
      }
    })();
    return () => {
      alive = false;
    };
  }, [activeOrgId]);

  useEffect(() => {
    if (!isEcosystem || !activeOrg?.ecosystemId) return undefined;
    let alive = true;
    const t = setTimeout(async () => {
      try {
        const list = await crmService.getEcosystemSettlement(activeOrg.ecosystemId);
        if (alive && Array.isArray(list)) {
          setSettlementRows(list);
        }
      } catch {
        if (alive) setSettlementRows([]);
      }
    }, 0);
    return () => {
      alive = false;
      clearTimeout(t);
    };
  }, [isEcosystem, activeOrg?.ecosystemId]);

  const handleBonus = (id, name) => {
    setRows((prev) => prev.map((r) => (r.id === id ? { ...r, points: r.points + 200 } : r)));
    setMsg(`Đã cộng thưởng +200 điểm tri ân cho "${name}".`);
    setTimeout(() => setMsg(''), 2200);
  };

  const filtered = rows.filter((r) => !search.trim() || r.name.toLowerCase().includes(search.toLowerCase()));

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', flexWrap: 'wrap', marginBottom: '0.3rem' }}>
            <h1>Chương trình Tích điểm & Hạng Hội viên (Loyalty)</h1>
            {isEcosystem ? (
              <span className="badge badge-info">
                <Globe2 size={13} /> Liên chuỗi ELITE Group (SSO)
              </span>
            ) : (
              <span className="badge badge-neutral">
                <Shield size={13} /> Cô lập Riêng Cửa hàng ({activeOrg.organizationCode})
              </span>
            )}
          </div>
          <p>
            Quản lý quy tắc tích/đổi điểm thưởng, phân hạng chi tiêu lũy kế và{' '}
            {isEcosystem
              ? 'đối soát bù trừ công nợ điểm liên chuỗi giữa Mobile / PC / Điện Máy.'
              : 'chăm sóc khách hàng cô lập theo từng cửa hàng.'}
          </p>
        </div>
        <div className="header-buttons">
          <button type="button" className="btn-outline"><History size={16} /> Nhật ký quy đổi</button>
          <button type="button" className="btn-primary"><Gift size={16} /> Cấu hình tỷ lệ tích điểm</button>
        </div>
      </div>

      {msg && (
        <div className="alert-banner success">
          <CheckCircle size={16} /> <span>{msg}</span>
        </div>
      )}

      <div className="stats-grid">
        <div className="card stat-card">
          <div className="stat-header">
            <span className="stat-title">Tổng điểm đang lưu hành</span>
            <span className="stat-icon" style={{ background: 'var(--warning-soft)', color: 'var(--warning)' }}><TrendingUp size={18} /></span>
          </div>
          <strong className="stat-value">
            {rows.reduce((s, x) => s + x.points, 0).toLocaleString('vi-VN')} điểm
          </strong>
        </div>

        <div className="card stat-card">
          <div className="stat-header">
            <span className="stat-title">Giá trị quy đổi tương đương (1 điểm = 100 ₫)</span>
            <span className="stat-icon"><Award size={18} /></span>
          </div>
          <strong className="stat-value">
            {formatVnd(rows.reduce((s, x) => s + x.points * 100, 0))}
          </strong>
        </div>
      </div>

      {isEcosystem && (
        <div className="card table-container" style={{ marginBottom: '1.25rem' }}>
          <div className="table-header">
            <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
              <Scale size={18} className="text-primary" />
              <div>
                <h3 style={{ margin: 0 }}>Đối soát & Bù trừ Công nợ Điểm Liên chuỗi (Cross-Store Settlement)</h3>
                <small className="text-muted">
                  Chuỗi phát hành điểm (EARN) đóng vào Quỹ chung; chuỗi nhận tiêu điểm (REDEEM) được Quỹ hoàn trả tiền mặt định kỳ.
                </small>
              </div>
            </div>
            <span className="badge badge-primary">ECO-ELITE-GROUP</span>
          </div>

          <table className="data-table">
            <thead>
              <tr>
                <th>Cửa hàng / Chuỗi thành viên</th>
                <th className="num-cell">Điểm phát hành (EARN)</th>
                <th className="num-cell">Điểm nhận đổi (REDEEM)</th>
                <th className="num-cell">Chênh lệch điểm</th>
                <th className="num-cell">Bù trừ Quỹ (VND)</th>
                <th>Trạng thái thanh toán</th>
              </tr>
            </thead>
            <tbody>
              {settlementRows.map((s, idx) => {
                const orgCode = s.sourceOrganizationCode || s.SourceOrganizationCode;
                const issued = Number(s.totalPointsIssued ?? s.TotalPointsIssued ?? s.pointsIssued ?? s.PointsIssued ?? 0);
                const redeemed = Number(s.totalPointsRedeemed ?? s.TotalPointsRedeemed ?? s.pointsRedeemed ?? s.PointsRedeemed ?? 0);
                const netPts = Number(s.netPoints ?? s.NetPoints ?? s.netPointsDelta ?? s.NetPointsDelta ?? (issued - redeemed));
                const rawNetVnd = Number(s.netSettlementVnd ?? s.NetSettlementVnd ?? (issued - redeemed) * 100);
                const isReceivable = redeemed > issued || rawNetVnd < 0;
                const displayVnd = Math.abs(rawNetVnd);
                return (
                  <tr key={orgCode || idx}>
                    <td>
                      <strong style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                        <code>{orgCode}</code>
                        {orgCode === activeOrg.organizationCode && (
                          <span className="badge badge-primary" style={{ fontSize: '0.68rem' }}>Cửa hàng hiện tại</span>
                        )}
                      </strong>
                    </td>
                    <td className="num-cell tabular">{issued.toLocaleString('vi-VN')}</td>
                    <td className="num-cell tabular">{redeemed.toLocaleString('vi-VN')}</td>
                    <td className="num-cell tabular">{netPts >= 0 ? `+${netPts.toLocaleString('vi-VN')}` : netPts.toLocaleString('vi-VN')}</td>
                    <td className="num-cell tabular" style={{ fontWeight: 700, color: isReceivable ? 'var(--success)' : 'var(--danger)' }}>
                      {isReceivable ? `+${formatVnd(displayVnd)}` : `-${formatVnd(displayVnd)}`}
                    </td>
                    <td>
                      <span className={`badge ${isReceivable ? 'badge-success' : 'badge-warning'}`}>
                        {isReceivable ? 'Quỹ hoàn trả cho Chuỗi' : 'Chuỗi nộp về Quỹ chung'}
                      </span>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      <div className="card table-container">
        <div className="table-header">
          <h3>Bảng xếp hạng khách hàng tích điểm</h3>
          <div className="search-box" style={{ maxWidth: 320 }}>
            <Search size={16} />
            <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Tìm tên hội viên..." />
          </div>
        </div>

        <table className="data-table">
          <thead>
            <tr>
              <th width="56">Hạng</th>
              <th>Hội viên</th>
              <th>Cấp bậc hiện tại</th>
              <th className="num-cell">Số dư điểm</th>
              <th className="num-cell">Chi tiêu lũy kế (₫)</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {filtered.slice((page - 1) * pageSize, page * pageSize).map((item, idx) => (
              <tr key={item.id}>
                <td><strong>#{(page - 1) * pageSize + idx + 1}</strong></td>
                <td>
                  <div className="product-info-mini">
                    <strong>{item.name}</strong>
                    <span><code>{item.id}</code></span>
                  </div>
                </td>
                <td>
                  <span
                    className={`badge ${
                      item.rank === 'Kim Cương'
                        ? 'badge-primary'
                        : item.rank === 'Bạch Kim'
                        ? 'badge-info'
                        : item.rank === 'Vàng'
                        ? 'badge-warning'
                        : 'badge-neutral'
                    }`}
                  >
                    {item.rank}
                  </span>
                </td>
                <td className="num-cell tabular">
                  <span style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                    <Star size={13} fill="#f59e0b" color="#f59e0b" />
                    <strong>{item.points.toLocaleString('vi-VN')}</strong>
                  </span>
                </td>
                <td className="num-cell tabular">{formatVnd(item.spent)}</td>
                <td>
                  <button type="button" className="btn-outline btn-sm" onClick={() => handleBonus(item.id, item.name)}>
                    +200 điểm
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        <Pagination
          page={page}
          pageSize={pageSize}
          totalCount={filtered.length}
          onPageChange={setPage}
          onPageSizeChange={(next) => {
            setPageSize(next);
            setPage(1);
          }}
          itemLabel="hội viên"
        />
      </div>
    </div>
  );
}

export default LoyaltyPoints;
