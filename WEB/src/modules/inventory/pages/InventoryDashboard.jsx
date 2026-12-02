import { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  ArrowDownCircle,
  ArrowRightLeft,
  ArrowUpCircle,
  FileText,
  Plus,
  RefreshCw,
} from 'lucide-react';
import { inventoryService } from '../../../services/inventoryService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';

const FALLBACK_DOCUMENTS = [
  { id: '1', no: 'GRN-20261124-0001', type: 'Nhập kho PO', status: 'POSTED', date: '2026-11-24', warehouse: 'HCM-MAIN', ref: 'PO-2026-0001', total: '110.408.000 ₫' },
  { id: '2', no: 'TXN-ISS-000018', type: 'Xuất bán hàng', status: 'POSTED', date: '2026-11-24', warehouse: 'HCM-MAIN', ref: 'SO-2026-0018', total: '41.570.000 ₫' },
  { id: '3', no: 'TRF-2026-0004', type: 'Điều chuyển nội bộ', status: 'DRAFT', date: '2026-11-25', warehouse: 'HCM-MAIN → HN-NORTH', ref: 'INT-332', total: '-' },
];

function InventoryDashboard() {
  const navigate = useNavigate();
  const { activeOrgId } = useTenantAuth();
  const [documents, setDocuments] = useState([]);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [totalCount, setTotalCount] = useState(0);
  const [source, setSource] = useState('loading');
  const [loading, setLoading] = useState(false);

  const loadDocuments = useCallback(async () => {
    setLoading(true);
    try {
      const paged = await inventoryService.getDocumentsPaged(page, pageSize);
      const rows = Array.isArray(paged?.items) ? paged.items : [];
      const mapped = rows.map((d, idx) => ({
        id: d.DocumentId || d.documentId || String(idx),
        no: d.DocumentNo || d.documentNo || '-',
        type: d.DocumentTypeName || d.documentTypeName || d.DocumentType || 'Chứng từ kho',
        status: d.DocumentStatus || d.documentStatus || 'DRAFT',
        date: String(d.DocumentDate || d.documentDate || '').slice(0, 10) || '-',
        warehouse: d.WarehouseRef || d.warehouseRef || '-',
        ref: d.BusinessDocNo || d.businessDocNo || '-',
        total: Number(d.TotalAmount ?? d.totalAmount ?? 0).toLocaleString('vi-VN') + ' ₫',
      }));
      setDocuments(mapped);
      setTotalCount(Number(paged?.totalCount ?? mapped.length));
      setSource('live');
    } catch {
      const start = (page - 1) * pageSize;
      setDocuments(FALLBACK_DOCUMENTS.slice(start, start + pageSize));
      setTotalCount(FALLBACK_DOCUMENTS.length);
      setSource('fallback');
    } finally {
      setLoading(false);
    }
  }, [page, pageSize]);

  useEffect(() => {
    const t = setTimeout(() => {
      loadDocuments();
    }, 0);
    return () => clearTimeout(t);
  }, [loadDocuments, activeOrgId]);

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Nhật ký Chứng từ Kho (GRN / Issue / Transfer)</h1>
          <p>Theo dõi tập trung toàn bộ phiếu Nhập mua, Xuất bán và Điều chuyển kho đã ghi sổ thẻ kho (phân trang Server-side).</p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${source === 'live' ? 'badge-success' : 'badge-warning'}`}>
            {source === 'live' ? 'Live Inventory API' : 'Dữ liệu mẫu'}
          </span>
          <button type="button" className="btn-outline" onClick={loadDocuments} disabled={loading}>
            <RefreshCw size={15} /> {loading ? 'Đang tải...' : 'Làm mới'}
          </button>
          <button type="button" className="btn-primary" onClick={() => navigate('/admin/inventory/receipt')}>
            <Plus size={16} /> Lập phiếu nhập kho
          </button>
        </div>
      </div>

      <div className="card table-container">
        <table className="data-table">
          <thead>
            <tr>
              <th>Số chứng từ</th>
              <th>Loại nghiệp vụ</th>
              <th>Ngày chứng từ</th>
              <th>Kho thực hiện</th>
              <th>Tham chiếu gốc</th>
              <th>Trạng thái</th>
              <th className="num-cell">Giá trị hạch toán</th>
              <th>Chi tiết</th>
            </tr>
          </thead>
          <tbody>
            {documents.map((doc) => (
              <tr key={doc.id}>
                <td><code className="sku-code">{doc.no}</code></td>
                <td>
                  <span style={{ display: 'inline-flex', alignItems: 'center', gap: '0.45rem', fontWeight: 500 }}>
                    {doc.type.toLowerCase().includes('nhập') ? (
                      <ArrowDownCircle size={15} className="text-success" />
                    ) : doc.type.toLowerCase().includes('xuất') ? (
                      <ArrowUpCircle size={15} className="text-error" />
                    ) : (
                      <ArrowRightLeft size={15} className="text-info" />
                    )}
                    {doc.type}
                  </span>
                </td>
                <td className="tabular">{doc.date}</td>
                <td><code>{doc.warehouse}</code></td>
                <td><code>{doc.ref}</code></td>
                <td>
                  <span className={`badge ${doc.status === 'POSTED' || doc.status === 'Posted' ? 'badge-success' : 'badge-warning'}`}>
                    {doc.status}
                  </span>
                </td>
                <td className="num-cell tabular"><strong>{doc.total}</strong></td>
                <td>
                  <button type="button" className="btn-icon-sm" title="Xem phiếu"><FileText size={14} /></button>
                </td>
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
          itemLabel="chứng từ kho"
        />
      </div>
    </div>
  );
}

export default InventoryDashboard;
