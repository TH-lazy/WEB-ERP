import { useEffect, useState } from 'react';
import { AlertCircle, CheckCircle, RefreshCw, RotateCcw } from 'lucide-react';
import { orderService } from '../../../services/orderService';
import { formatVnd } from '../../../data/multiIndustrySeed';
import { normalizeLiveListResponse } from '../../../utils/v17UiGating';

function ReturnRefund() {
  const [orders, setOrders] = useState([]);
  const [selectedOrderId, setSelectedOrderId] = useState('');
  const [orderDetail, setOrderDetail] = useState(null);
  const [returnDraft, setReturnDraft] = useState({});
  const [reason, setReason] = useState('Khách yêu cầu đổi/trả hàng từng dòng');
  const [submitting, setSubmitting] = useState(false);
  const [feedback, setFeedback] = useState(null);

  const loadOrders = async () => {
    try {
      const paged = await orderService.getOrdersPaged({ page: 1, pageSize: 30 });
      setOrders(normalizeLiveListResponse(paged?.items));
    } catch (err) {
      setOrders([]);
      setFeedback({ type: 'error', text: err?.message || 'Không thể tải danh sách đơn hàng từ OrderService.' });
    }
  };

  useEffect(() => {
    loadOrders();
  }, []);

  const handleSelectOrder = async (orderId) => {
    setSelectedOrderId(orderId);
    setOrderDetail(null);
    setReturnDraft({});
    setFeedback(null);
    if (!orderId) return;

    try {
      const detail = await orderService.getOrderById(orderId);
      setOrderDetail(detail);
      const draft = {};
      (detail?.lines || []).forEach((l) => {
        const lid = l.OrderLineId || l.orderLineId;
        const maxQty = Math.max(0, Number(l.ShippedQty ?? l.shippedQty ?? 0) - Number(l.ReturnedQty ?? l.returnedQty ?? 0));
        draft[lid] = { returnQty: maxQty > 0 ? 1 : 0, restockType: 'SELLABLE', itemCondition: 'Nguyên tem hộp' };
      });
      setReturnDraft(draft);
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không tải được chi tiết đơn hàng (cần OrderService :5103 hoạt động).' });
    }
  };

  const handleSubmitReturn = async () => {
    if (!selectedOrderId || !orderDetail) return;
    const lines = Object.entries(returnDraft)
      .filter(([, v]) => Number(v.returnQty) > 0)
      .map(([orderLineId, v]) => ({
        orderLineId,
        returnQty: Number(v.returnQty),
        restockType: v.restockType,
        itemCondition: v.itemCondition,
      }));

    if (lines.length === 0) {
      setFeedback({ type: 'error', text: 'Chọn ít nhất 1 dòng có số lượng trả > 0 (đơn phải có ShippedQty > 0).' });
      return;
    }

    setSubmitting(true);
    setFeedback(null);
    try {
      const res = await orderService.createReturn(selectedOrderId, {
        reason,
        actor: 'sales-cs',
        lines,
      });
      const ret = res?.data;
      setFeedback({
        type: 'success',
        text: `Đã lập phiếu trả ${ret?.returnNo} · Giá trị hoàn theo Proration: ${formatVnd(ret?.refundAmount)}.`,
      });
      await handleSelectOrder(selectedOrderId);
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Tạo phiếu trả hàng thất bại.' });
    } finally {
      setSubmitting(false);
    }
  };

  const handleRefundPayment = async (payment) => {
    const paymentId = payment.PaymentId || payment.paymentId;
    const maxRef = Number(payment.ActualReceivedAmount ?? payment.actualReceivedAmount ?? 0) - Number(payment.RefundedAmount ?? payment.refundedAmount ?? 0);
    if (maxRef <= 0) return;

    try {
      const res = await orderService.createRefund(paymentId, {
        refundAmount: maxRef,
        reason: 'Hoàn tiền theo phiếu trả hàng',
        createdBy: 'sales-cs',
      });
      setFeedback({ type: 'success', text: `Đã hoàn tiền ${formatVnd(res?.data?.refundAmount ?? maxRef)} thành công.` });
      await handleSelectOrder(selectedOrderId);
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Hoàn tiền thất bại.' });
    }
  };

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Trả hàng từng dòng & Hoàn tiền (Partial Return V2)</h1>
          <p>Kiểm soát hạn mức <code>ShippedQty</code>, phân loại kho nhận về (<code>SELLABLE / QUARANTINE</code>) và hoàn tiền đúng sau phân bổ Voucher.</p>
        </div>
        <div className="header-buttons">
          <button type="button" className="btn-outline" onClick={loadOrders}><RefreshCw size={15} /> Tải lại đơn</button>
          <button
            type="button"
            className="btn-danger"
            disabled={submitting || !orderDetail}
            onClick={handleSubmitReturn}
          >
            <RotateCcw size={16} /> {submitting ? 'Đang xử lý...' : 'Xác nhận Trả hàng'}
          </button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={17} /> : <AlertCircle size={17} />}
          <span>{feedback.text}</span>
        </div>
      )}

      <div className="card form-section">
        <h3>Chọn chứng từ đơn hàng gốc</h3>
        <div className="input-group-grid">
          <div className="input-field">
            <label>Đơn bán hàng (ưu tiên đơn SHIPPED / COMPLETED)</label>
            <select value={selectedOrderId} onChange={(e) => handleSelectOrder(e.target.value)}>
              <option value="">-- Chọn mã đơn hàng --</option>
              {orders.map((o) => {
                const id = o.orderId || o.OrderId;
                const no = o.orderNo || o.OrderNo;
                const status = o.orderStatus || o.OrderStatus;
                const cus = o.customerName || o.CustomerName || 'Khách lẻ';
                return <option key={id} value={id}>{no} — {cus} [{status}]</option>;
              })}
            </select>
          </div>
          <div className="input-field">
            <label>Lý do trả hàng / Ghi chú biên bản</label>
            <input type="text" value={reason} onChange={(e) => setReason(e.target.value)} />
          </div>
        </div>
      </div>

      {orderDetail && (
        <>
          <div className="card table-container">
            <div className="table-header">
              <h3>Chi tiết dòng hàng đủ điều kiện trả</h3>
            </div>
            <table className="data-table">
              <thead>
                <tr>
                  <th>Sản phẩm / Mã SKU</th>
                  <th className="num-cell">Đã giao / Đã trả</th>
                  <th width="120">SL Trả</th>
                  <th>Kho tiếp nhận (RestockType)</th>
                  <th>Tình trạng kiểm nhận</th>
                </tr>
              </thead>
              <tbody>
                {(orderDetail.lines || []).map((l) => {
                  const lid = l.OrderLineId || l.orderLineId;
                  const shipped = Number(l.ShippedQty ?? l.shippedQty ?? 0);
                  const returned = Number(l.ReturnedQty ?? l.returnedQty ?? 0);
                  const maxRet = Math.max(0, shipped - returned);
                  const d = returnDraft[lid] || { returnQty: 0, restockType: 'SELLABLE', itemCondition: '' };

                  return (
                    <tr key={lid}>
                      <td>
                        <div className="product-info-mini">
                          <strong>{l.ProductNameSnapshot || l.productNameSnapshot}</strong>
                          <span><code>{l.SkuCode || l.skuCode}</code> · Thành tiền ròng: {formatVnd(l.LineTotal ?? l.lineTotal ?? 0)}</span>
                        </div>
                      </td>
                      <td className="num-cell tabular">{shipped} / {returned} (Tối đa: <strong>{maxRet}</strong>)</td>
                      <td>
                        <input
                          type="number"
                          className="table-input tabular"
                          min="0"
                          max={maxRet}
                          value={d.returnQty}
                          onChange={(e) => setReturnDraft({ ...returnDraft, [lid]: { ...d, returnQty: e.target.value } })}
                        />
                      </td>
                      <td>
                        <select
                          className="filter-select"
                          style={{ width: '100%' }}
                          value={d.restockType}
                          onChange={(e) => setReturnDraft({ ...returnDraft, [lid]: { ...d, restockType: e.target.value } })}
                        >
                          <option value="SELLABLE">SELLABLE — Nhập lại kho bán</option>
                          <option value="QUARANTINE">QUARANTINE — Kho chờ kiểm định</option>
                          <option value="SCRAP">SCRAP — Xuất hủy</option>
                        </select>
                      </td>
                      <td>
                        <input
                          type="text"
                          className="table-input"
                          value={d.itemCondition}
                          onChange={(e) => setReturnDraft({ ...returnDraft, [lid]: { ...d, itemCondition: e.target.value } })}
                        />
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>

          {(orderDetail.payments || []).length > 0 && (
            <div className="card table-container">
              <div className="table-header">
                <h3>Giao dịch thu tiền liên quan (Hoàn tiền nhiều đợt)</h3>
              </div>
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Phương thức</th>
                    <th className="num-cell">Thực thu (₫)</th>
                    <th className="num-cell">Đã hoàn (₫)</th>
                    <th>Trạng thái</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {orderDetail.payments.map((p) => {
                    const pid = p.PaymentId || p.paymentId;
                    const rec = Number(p.ActualReceivedAmount ?? p.actualReceivedAmount ?? 0);
                    const ref = Number(p.RefundedAmount ?? p.refundedAmount ?? 0);
                    return (
                      <tr key={pid}>
                        <td><strong>{p.PaymentMethod || p.paymentMethod}</strong></td>
                        <td className="num-cell tabular">{formatVnd(rec)}</td>
                        <td className="num-cell tabular">{formatVnd(ref)}</td>
                        <td><span className="badge badge-info">{p.PaymentStatus || p.paymentStatus}</span></td>
                        <td>
                          {rec - ref > 0 && (
                            <button type="button" className="btn-outline btn-sm" onClick={() => handleRefundPayment(p)}>
                              Hoàn {formatVnd(rec - ref)}
                            </button>
                          )}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </>
      )}
    </div>
  );
}

export default ReturnRefund;
