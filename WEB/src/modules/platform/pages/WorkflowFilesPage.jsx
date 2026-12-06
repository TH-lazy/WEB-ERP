import { useCallback, useEffect, useState } from 'react';
import { CheckCircle2, Download, FileText, GitPullRequest, Plus, RefreshCw, Trash2, Upload, XCircle } from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { platformService } from '../../../services/platformService';

const fmtVnd = (v) => `${Number(v || 0).toLocaleString('vi-VN')} ₫`;
const fmtSize = (b) => (b < 1024 ? `${b} B` : b < 1048576 ? `${(b / 1024).toFixed(1)} KB` : `${(b / 1048576).toFixed(2)} MB`);

function WorkflowFilesPage() {
  const { activeOrg, adminUser } = useTenantAuth();
  const [tab, setTab] = useState('workflows'); // workflows | files
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const [definitions, setDefinitions] = useState([]);
  const [requests, setRequests] = useState([]);
  const [files, setFiles] = useState([]);

  const [showSubmit, setShowSubmit] = useState(false);
  const [wfForm, setWfForm] = useState({ workflowCode: 'PO_HIGH_VALUE', documentNo: '', amount: 65000000, summary: '' });
  const [uploadCategory, setUploadCategory] = useState('DOCUMENT');
  const [uploadRef, setUploadRef] = useState('');

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const orgId = activeOrg?.organizationId;
      const [defRes, reqRes, filRes] = await Promise.allSettled([
        platformService.getWorkflowDefinitions(),
        platformService.getApprovalRequests({ organizationId: orgId, page: 1, pageSize: 30 }),
        platformService.getFiles({ organizationId: orgId, page: 1, pageSize: 30 }),
      ]);
      const errs = [];
      if (defRes.status === 'fulfilled') {
        const d = defRes.value?.data ?? defRes.value;
        setDefinitions(Array.isArray(d) ? d : []);
      } else {
        errs.push(`Quy trình: ${defRes.reason?.message || 'Lỗi tải'}`);
      }
      if (reqRes.status === 'fulfilled') {
        const r = reqRes.value?.data ?? reqRes.value ?? {};
        setRequests(Array.isArray(r.items) ? r.items : []);
      } else {
        errs.push(`Phiếu duyệt: ${reqRes.reason?.message || 'Lỗi tải'}`);
      }
      if (filRes.status === 'fulfilled') {
        const f = filRes.value?.data ?? filRes.value ?? {};
        setFiles(Array.isArray(f.items) ? f.items : []);
      } else {
        errs.push(`Kho tệp: ${filRes.reason?.message || 'Lỗi tải'}`);
      }
      if (errs.length > 0) setError(errs.join(' · '));
    } catch (err) {
      setError(err?.message || 'Không tải được dữ liệu PlatformService (:5107).');
    } finally {
      setLoading(false);
    }
  }, [activeOrg?.organizationId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleSubmitApproval = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await platformService.submitApproval({
        organizationId: activeOrg?.organizationId,
        ...wfForm,
        amount: Number(wfForm.amount || 0),
        requestedBy: adminUser?.username || 'admin',
      });
      setShowSubmit(false);
      setWfForm({ workflowCode: 'PO_HIGH_VALUE', documentNo: '', amount: 65000000, summary: '' });
      setNotice('Đã gửi yêu cầu phê duyệt mới vào hàng đợi.');
      loadData();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleDecide = async (requestId, decision) => {
    setError('');
    setNotice('');
    try {
      await platformService.decideApproval(requestId, {
        decision,
        actor: adminUser?.username || 'manager',
        comment: decision === 'APPROVE' ? 'Đã thẩm định & phê duyệt' : 'Từ chối — cần bổ sung chứng từ',
      });
      setNotice(`Đã thực hiện quyết định ${decision} thành công.`);
      loadData();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleFileChange = async (e) => {
    const file = e.target.files?.[0];
    if (!file) return;
    setError('');
    setNotice('');
    try {
      await platformService.uploadFile({
        file,
        category: uploadCategory,
        referenceType: 'ERP_DOC',
        referenceId: uploadRef.trim() || undefined,
      });
      setNotice(`Đã tải lên tệp "${file.name}" vào Kho lưu trữ (SHA-256 verified).`);
      setUploadRef('');
      e.target.value = '';
      loadData();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleDeleteFile = async (fileId) => {
    try {
      await platformService.deleteFile(fileId);
      setNotice('Đã xóa tệp khỏi kho lưu trữ.');
      loadData();
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div className="page-container">
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
            <GitPullRequest size={22} /> Phê duyệt Đa cấp &amp; Kho Tài liệu Tập trung
          </h1>
          <p className="text-muted">
            Quy trình duyệt chứng từ nhiều cấp theo ngưỡng giá trị (PO / Kiểm kê / Hoàn tiền) và Kho File an toàn có kiểm tra định dạng &amp; SHA-256.
          </p>
        </div>
        <div style={{ display: 'flex', gap: '0.5rem' }}>
          <button type="button" className="btn-outline" onClick={loadData} disabled={loading}>
            <RefreshCw size={15} /> Làm mới
          </button>
          {tab === 'workflows' && (
            <button type="button" className="btn-primary" onClick={() => setShowSubmit(true)}>
              <Plus size={15} /> Tạo yêu cầu duyệt
            </button>
          )}
        </div>
      </div>

      {error && <div className="alert alert-danger" style={{ marginBottom: '1rem' }}>{error}</div>}
      {notice && <div className="alert alert-success" style={{ marginBottom: '1rem' }}>{notice}</div>}

      <div style={{ display: 'flex', gap: '0.5rem', marginBottom: '1rem' }}>
        <button type="button" className={tab === 'workflows' ? 'btn-primary' : 'btn-outline'} onClick={() => setTab('workflows')}>
          <GitPullRequest size={15} /> Phê duyệt chứng từ ({requests.length})
        </button>
        <button type="button" className={tab === 'files' ? 'btn-primary' : 'btn-outline'} onClick={() => setTab('files')}>
          <FileText size={15} /> Kho File &amp; Chứng từ ({files.length})
        </button>
      </div>

      {tab === 'workflows' && (
        <div className="card" style={{ padding: '1rem', overflowX: 'auto' }}>
          <table className="data-table" style={{ width: '100%' }}>
            <thead>
              <tr>
                <th>Số chứng từ</th>
                <th>Quy trình</th>
                <th>Nội dung</th>
                <th style={{ textAlign: 'right' }}>Giá trị</th>
                <th>Tiến độ cấp duyệt</th>
                <th>Trạng thái</th>
                <th style={{ textAlign: 'right' }}>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {requests.map((r) => {
                const id = r.RequestId ?? r.requestId;
                const status = r.Status ?? r.status;
                const cur = r.CurrentLevel ?? r.currentLevel;
                const tot = r.TotalLevels ?? r.totalLevels;
                return (
                  <tr key={id}>
                    <td><strong>{r.DocumentNo ?? r.documentNo}</strong><div className="text-muted" style={{ fontSize: '0.78rem' }}>Bởi: {r.RequestedBy ?? r.requestedBy}</div></td>
                    <td>{r.WorkflowName ?? r.workflowName}</td>
                    <td>{r.Summary ?? r.summary}</td>
                    <td style={{ textAlign: 'right', fontFamily: 'var(--font-mono)' }}>{fmtVnd(r.Amount ?? r.amount)}</td>
                    <td>Cấp <strong>{cur}</strong> / {tot}</td>
                    <td>
                      <span className={`badge ${status === 'APPROVED' ? 'badge-success' : status === 'REJECTED' ? 'badge-danger' : 'badge-warning'}`}>
                        {status}
                      </span>
                    </td>
                    <td style={{ textAlign: 'right', whiteSpace: 'nowrap' }}>
                      {status === 'PENDING' ? (
                        <div style={{ display: 'inline-flex', gap: '0.35rem' }}>
                          <button type="button" className="btn-primary btn-sm" onClick={() => handleDecide(id, 'APPROVE')}>
                            <CheckCircle2 size={14} /> Duyệt C{cur}
                          </button>
                          <button type="button" className="btn-outline btn-sm" onClick={() => handleDecide(id, 'REJECT')}>
                            <XCircle size={14} /> Từ chối
                          </button>
                        </div>
                      ) : (
                        <span className="text-muted" style={{ fontSize: '0.8rem' }}>{r.LastActor ?? r.lastActor}</span>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      {tab === 'files' && (
        <div className="card" style={{ padding: '1rem' }}>
          <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap', alignItems: 'center', marginBottom: '1rem', padding: '0.85rem', borderRadius: 10, border: '1px dashed var(--border-color, #cbd5e1)' }}>
            <select className="form-control" style={{ width: 200 }} value={uploadCategory} onChange={(e) => setUploadCategory(e.target.value)}>
              <option value="DOCUMENT">Chứng từ chung</option>
              <option value="INVOICE_PDF">Hóa đơn GTGT (PDF/XML)</option>
              <option value="PO_ATTACHMENT">Hợp đồng / PO NCC</option>
              <option value="PRODUCT_IMAGE">Hình ảnh Sản phẩm</option>
            </select>
            <input className="form-control" style={{ width: 220 }} placeholder="Mã tham chiếu (VD: PO-001)" value={uploadRef} onChange={(e) => setUploadRef(e.target.value)} />
            <label className="btn-primary" style={{ cursor: 'pointer', display: 'inline-flex', alignItems: 'center', gap: '0.4rem', margin: 0 }}>
              <Upload size={15} /> Chọn tệp tải lên (tối đa 10MB)
              <input type="file" hidden onChange={handleFileChange} accept=".png,.jpg,.jpeg,.webp,.pdf,.xlsx,.xls,.csv,.xml,.txt,.docx" />
            </label>
          </div>

          <table className="data-table" style={{ width: '100%' }}>
            <thead>
              <tr>
                <th>Tên tệp</th>
                <th>Phân loại</th>
                <th>Tham chiếu</th>
                <th>Dung lượng</th>
                <th>SHA-256 (Rút gọn)</th>
                <th style={{ textAlign: 'right' }}>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {files.length === 0 ? (
                <tr><td colSpan={6} className="text-muted" style={{ textAlign: 'center', padding: '1.5rem' }}>Chưa có tệp nào được tải lên kho lưu trữ của cửa hàng này.</td></tr>
              ) : (
                files.map((f) => (
                  <tr key={f.fileId}>
                    <td><strong>{f.originalFileName}</strong></td>
                    <td><span className="badge badge-primary">{f.category}</span></td>
                    <td>{f.referenceId || '—'}</td>
                    <td>{fmtSize(f.sizeBytes)}</td>
                    <td><code>{String(f.sha256Hash || '').slice(0, 14)}...</code></td>
                    <td style={{ textAlign: 'right', whiteSpace: 'nowrap' }}>
                      <a className="btn-outline btn-sm" href={platformService.getFileDownloadUrl(f.fileId)} target="_blank" rel="noreferrer" style={{ marginRight: '0.35rem' }}>
                        <Download size={14} /> Tải
                      </a>
                      <button type="button" className="btn-outline btn-sm" onClick={() => handleDeleteFile(f.fileId)}>
                        <Trash2 size={14} />
                      </button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}

      {showSubmit && (
        <div className="overlay-backdrop modal-center" onClick={() => setShowSubmit(false)}>
          <div className="card" style={{ width: 'min(520px, 95vw)', padding: '1.25rem' }} onClick={(e) => e.stopPropagation()}>
            <h3 style={{ marginBottom: '0.75rem' }}>Gửi yêu cầu Phê duyệt Mới</h3>
            <form onSubmit={handleSubmitApproval}>
              <div style={{ marginBottom: '0.75rem' }}>
                <label className="form-label">Loại quy trình</label>
                <select className="form-control" value={wfForm.workflowCode} onChange={(e) => setWfForm({ ...wfForm, workflowCode: e.target.value })}>
                  {definitions.map((d) => (
                    <option key={d.WorkflowCode ?? d.workflowCode} value={d.WorkflowCode ?? d.workflowCode}>
                      {d.WorkflowName ?? d.workflowName} ({d.TotalLevels ?? d.totalLevels} cấp)
                    </option>
                  ))}
                </select>
              </div>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.75rem', marginBottom: '0.75rem' }}>
                <div>
                  <label className="form-label">Số chứng từ *</label>
                  <input className="form-control" required value={wfForm.documentNo} onChange={(e) => setWfForm({ ...wfForm, documentNo: e.target.value })} placeholder="PO-2026-NEW-01" />
                </div>
                <div>
                  <label className="form-label">Giá trị (VND)</label>
                  <input className="form-control" type="number" min="0" value={wfForm.amount} onChange={(e) => setWfForm({ ...wfForm, amount: e.target.value })} />
                </div>
              </div>
              <div style={{ marginBottom: '1rem' }}>
                <label className="form-label">Tóm tắt nội dung trình duyệt *</label>
                <textarea className="form-control" rows={3} required value={wfForm.summary} onChange={(e) => setWfForm({ ...wfForm, summary: e.target.value })} />
              </div>
              <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.5rem' }}>
                <button type="button" className="btn-outline" onClick={() => setShowSubmit(false)}>Hủy</button>
                <button type="submit" className="btn-primary">Trình duyệt ngay</button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

export default WorkflowFilesPage;
