import { useCallback, useEffect, useState } from 'react';
import { AlertCircle, CheckCircle, FileText, Printer, RefreshCw } from 'lucide-react';
import { orderService } from '../../../services/orderService';
import { apiRequest } from '../../../services/apiClient';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';
import { formatVnd } from '../../../data/multiIndustrySeed';
import { formatDateTimeVN } from '../../../utils/dateFormat';
import ReceiptPrintModal from '../../../components/pos/ReceiptPrintModal';

const INELIGIBLE_INVOICE_STATUSES = new Set(['PENDING_CONFIRMATION', 'CANCELLED', 'EXPIRED']);

function InvoicePage() {
  const { activeOrg } = useTenantAuth();
  const [invoices, setInvoices] = useState({ items: [], totalCount: 0 });
  const [orders, setOrders] = useState([]);
  const [selectedOrderId, setSelectedOrderId] = useState('');
  const [buyerTaxCode, setBuyerTaxCode] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [feedback, setFeedback] = useState(null);
  const [busy, setBusy] = useState(false);
  const [printInvoiceTarget, setPrintInvoiceTarget] = useState(null);

  const loadData = useCallback(async () => {
    try {
      const [invSettled, ordSettled] = await Promise.allSettled([
        orderService.getInvoices(page, pageSize),
        orderService.getOrdersPaged({ page: 1, pageSize: 50 }),
      ]);
      const errs = [];
      let invItems = [];
      if (invSettled.status === 'fulfilled') {
        const invRes = invSettled.value;
        invItems = Array.isArray(invRes?.items) ? invRes.items.filter(Boolean) : [];
        setInvoices({ items: invItems, totalCount: Number(invRes?.totalCount || 0) });
      } else {
        errs.push(invSettled.reason?.message || 'Không tải được danh sách hóa đơn.');
      }

      if (ordSettled.status === 'fulfilled') {
        const ordRes = ordSettled.value;
        // U1: Lọc bỏ đơn CANCELLED / PENDING_CONFIRMATION / EXPIRED và đơn đã phát hành hóa đơn
        const issuedOrderNos = new Set(
          invItems.map((inv) => String(inv.orderNo || inv.OrderNo || '').trim().toUpperCase()).filter(Boolean)
        );
        const eligibleOrders = (Array.isArray(ordRes?.items) ? ordRes.items.filter(Boolean) : []).filter((o) => {
          const st = String(o.orderStatus || o.OrderStatus || '').toUpperCase();
          const no = String(o.orderNo || o.OrderNo || '').trim().toUpperCase();
          return !INELIGIBLE_INVOICE_STATUSES.has(st) && (!no || !issuedOrderNos.has(no));
        });
        setOrders(eligibleOrders);
        // U4: Dùng functional updater để không đưa selectedOrderId vào deps -> khử gọi API lặp 2 lần khi mount
        setSelectedOrderId((prev) => {
          if (prev && eligibleOrders.some((o) => (o.orderId || o.OrderId) === prev)) return prev;
          return eligibleOrders[0] ? (eligibleOrders[0].orderId || eligibleOrders[0].OrderId) : '';
        });
      } else {
        errs.push(ordSettled.reason?.message || 'Không tải được danh sách đơn hàng chờ xuất hóa đơn.');
      }

      if (errs.length > 0) {
        setFeedback({ type: 'error', text: errs.join(' · ') });
      }
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Không thể tải dữ liệu hóa đơn từ OrderService.' });
    }
  }, [page, pageSize]);

  useEffect(() => {
    const t = setTimeout(() => { loadData(); }, 0);
    return () => clearTimeout(t);
  }, [loadData, activeOrg?.organizationId]);

  const handleIssue = async (e) => {
    e.preventDefault();
    if (!selectedOrderId) return;
    setBusy(true);
    setFeedback(null);
    try {
      const res = await orderService.issueInvoice(selectedOrderId, buyerTaxCode.trim());
      const invNo = res?.data?.invoiceNo || res?.data?.InvoiceNo || 'HĐĐT';
      setFeedback({ type: 'success', text: `Đã phát hành Hóa đơn điện tử GTGT ${invNo} (Ký hiệu 1C26TYY theo NĐ 123/TT 78).` });
      setBuyerTaxCode('');
      loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể phát hành hóa đơn.' });
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Hóa đơn Điện tử GTGT (Chuẩn NĐ 123 / TT 78)</h1>
          <p>Phát hành và quản lý hóa đơn trực tiếp từ đơn hàng <code>ord.SalesInvoices</code> của <strong>{activeOrg?.organizationCode}</strong>.</p>
        </div>
        <div className="header-buttons">
          <button type="button" className="btn-outline" onClick={loadData}><RefreshCw size={15} /> Làm mới</button>
          <button type="button" className="btn-secondary" onClick={() => window.print()}><Printer size={15} /> In danh sách</button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={16} /> : <AlertCircle size={16} />}
          <span>{feedback.text}</span>
        </div>
      )}

      <form onSubmit={handleIssue} className="card" style={{ marginBottom: '1.25rem', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(240px, 1fr))', gap: '0.85rem', alignItems: 'end' }}>
        <div className="input-field">
          <label>Chọn đơn hàng cần xuất Hóa đơn GTGT</label>
          <select value={selectedOrderId} onChange={(e) => setSelectedOrderId(e.target.value)} required>
            <option value="">-- Chọn đơn hàng --</option>
            {orders.map((o) => (
              <option key={o.orderId || o.OrderId} value={o.orderId || o.OrderId}>
                {o.orderNo || o.OrderNo} — {o.customerName || o.CustomerName || 'Khách lẻ'} ({formatVnd(o.grandTotal ?? o.GrandTotal ?? 0)})
              </option>
            ))}
          </select>
        </div>
        <div className="input-field">
          <label>Mã số thuế người mua (tuỳ chọn)</label>
          <input value={buyerTaxCode} onChange={(e) => setBuyerTaxCode(e.target.value)} placeholder="VD: 0312345678" />
        </div>
        <button type="submit" className="btn-primary" disabled={busy}>
          <FileText size={16} /> {busy ? 'Đang phát hành...' : 'Phát hành Hóa đơn GTGT'}
        </button>
      </form>

      <div className="card table-container">
        <div className="table-header">
          <h3>Sổ Hóa đơn đã phát hành ({invoices.totalCount})</h3>
        </div>
        <table className="data-table">
          <thead>
            <tr>
              <th>Số Hóa đơn</th>
              <th>Ký hiệu</th>
              <th>Mã Đơn hàng</th>
              <th>Người mua / MST</th>
              <th className="num-cell">Tiền hàng</th>
              <th className="num-cell">Thuế GTGT</th>
              <th className="num-cell">Tổng thanh toán</th>
              <th>Trạng thái</th>
              <th>In chứng từ</th>
            </tr>
          </thead>
          <tbody>
            {invoices.items.length === 0 ? (
              <tr><td colSpan={9} className="text-muted" style={{ textAlign: 'center', padding: '1.5rem' }}>Chưa có hóa đơn GTGT nào được phát hành.</td></tr>
            ) : (
              invoices.items.map((inv) => (
                <tr key={inv.invoiceId || inv.InvoiceId}>
                  <td>
                    <code>{inv.invoiceNo || inv.InvoiceNo}</code>
                    {(inv.issuedAtUtc || inv.IssuedAtUtc || inv.createdAtUtc || inv.CreatedAtUtc) && (
                      <div className="text-muted" style={{ fontSize: '0.73rem' }}>
                        {formatDateTimeVN(inv.issuedAtUtc || inv.IssuedAtUtc || inv.createdAtUtc || inv.CreatedAtUtc)}
                      </div>
                    )}
                  </td>
                  <td><code>{inv.invoiceSeries || inv.InvoiceSeries}</code></td>
                  <td><code>{inv.orderNo || inv.OrderNo}</code></td>
                  <td>
                    <strong>{inv.buyerName || inv.BuyerName}</strong>
                    {(inv.buyerTaxCode || inv.BuyerTaxCode) && (
                      <div className="text-muted" style={{ fontSize: '0.76rem' }}>MST: {inv.buyerTaxCode || inv.BuyerTaxCode}</div>
                    )}
                  </td>
                  <td className="num-cell tabular">{formatVnd(inv.subTotal ?? inv.SubTotal ?? 0)}</td>
                  <td className="num-cell tabular">{formatVnd(inv.taxAmount ?? inv.TaxAmount ?? 0)}</td>
                  <td className="num-cell tabular"><strong>{formatVnd(inv.grandTotal ?? inv.GrandTotal ?? 0)}</strong></td>
                  <td><span className="badge badge-success">{inv.invoiceStatus || inv.InvoiceStatus}</span></td>
                  <td>
                    <button
                      type="button"
                      className="btn-outline"
                      style={{ padding: '0.28rem 0.55rem', fontSize: '0.78rem' }}
                      onClick={() => {
                        const invId = inv.invoiceId || inv.InvoiceId;
                        const invNo = inv.invoiceNo || inv.InvoiceNo;
                        const sub = Number(inv.subTotal ?? inv.SubTotal ?? 0);
                        const tax = Number(inv.taxAmount ?? inv.TaxAmount ?? 0);
                        const grand = Number(inv.grandTotal ?? inv.GrandTotal ?? 0);
                        setPrintInvoiceTarget({
                          documentId: String(invId || invNo),
                          documentNo: String(invNo || 'HDDT'),
                          orderId: String(invId || invNo),
                          orderNo: String(invNo || 'HDDT'),
                          documentStatus: inv.invoiceStatus || inv.InvoiceStatus || 'COMPLETED',
                          orgName: activeOrg?.organizationName || activeOrg?.organizationCode || 'ERP ELITE',
                          Company: { Name: activeOrg?.organizationName || activeOrg?.organizationCode || 'ERP ELITE' },
                          Invoice: {
                            InvoiceNo: invNo,
                            InvoiceSeries: inv.invoiceSeries || inv.InvoiceSeries || '',
                            OrderNo: inv.orderNo || inv.OrderNo || '',
                            IssuedAt: formatDateTimeVN(inv.issuedAtUtc || inv.IssuedAtUtc || inv.createdAtUtc || inv.CreatedAtUtc),
                            BuyerName: inv.buyerName || inv.BuyerName || 'Khách lẻ',
                            BuyerTaxCode: inv.buyerTaxCode || inv.BuyerTaxCode || '',
                          },
                          Summary: { SubTotal: sub, TaxAmount: tax, GrandTotal: grand },
                          subTotal: sub,
                          taxAmount: tax,
                          grandTotal: grand,
                        });
                      }}
                    >
                      <Printer size={13} /> In HĐ GTGT
                    </button>
                    <button
                      type="button"
                      className="btn-outline"
                      style={{ padding: '0.28rem 0.5rem', fontSize: '0.75rem', marginLeft: 4 }}
                      onClick={async () => {
                        const invId = inv.eInvoiceId || inv.invoiceId || inv.InvoiceId;
                        const reason = window.prompt('Nhập lý do điều chỉnh hóa đơn NĐ 123:');
                        if (!reason) return;
                        try {
                          await apiRequest(`/api/einvoices/${encodeURIComponent(invId)}/adjust`, { method: 'POST', body: { reason } });
                          setFeedback({ type: 'success', text: 'Đã gửi yêu cầu điều chỉnh hóa đơn NĐ 123.' });
                          await loadData();
                        } catch (err) {
                          setFeedback({ type: 'error', text: err?.message || 'Điều chỉnh hóa đơn thất bại.' });
                        }
                      }}
                    >
                      Điều chỉnh
                    </button>
                    <button
                      type="button"
                      className="btn-outline"
                      style={{ padding: '0.28rem 0.5rem', fontSize: '0.75rem', marginLeft: 4, color: 'var(--danger)' }}
                      onClick={async () => {
                        const invId = inv.eInvoiceId || inv.invoiceId || inv.InvoiceId;
                        const reason = window.prompt('Nhập lý do hủy hóa đơn NĐ 123:');
                        if (!reason) return;
                        try {
                          await apiRequest(`/api/einvoices/${encodeURIComponent(invId)}/cancel`, { method: 'POST', body: { reason } });
                          setFeedback({ type: 'success', text: 'Đã hủy hóa đơn điện tử NĐ 123.' });
                          await loadData();
                        } catch (err) {
                          setFeedback({ type: 'error', text: err?.message || 'Hủy hóa đơn thất bại.' });
                        }
                      }}
                    >
                      Hủy HĐ
                    </button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
        <Pagination page={page} pageSize={pageSize} totalCount={invoices.totalCount} onPageChange={setPage} onPageSizeChange={(n) => { setPageSize(n); setPage(1); }} itemLabel="hóa đơn" />
      </div>

      <ReceiptPrintModal
        isOpen={Boolean(printInvoiceTarget)}
        onClose={() => setPrintInvoiceTarget(null)}
        documentType="VAT_INVOICE"
        receiptData={printInvoiceTarget}
      />
    </div>
  );
}

export default InvoicePage;
