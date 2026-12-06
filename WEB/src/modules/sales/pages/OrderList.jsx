import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertCircle,
  CheckCircle,
  CheckSquare,
  Clock,
  CreditCard,
  Eye,
  FileText,
  Phone,
  Printer,
  RefreshCw,
  Search,
  ShoppingBag,
  Truck,
  X,
  XCircle,
} from 'lucide-react';
import { orderService } from '../../../services/orderService';
import { inventoryService } from '../../../services/inventoryService';
import { settingsService } from '../../../services/settingsService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';
import VietQrPaymentBox from '../../../components/pos/VietQrPaymentBox';
import ReceiptPrintModal from '../../../components/pos/ReceiptPrintModal';
import { formatVnd } from '../../../data/multiIndustrySeed';
import { formatDateTimeVN } from '../../../utils/dateFormat';

const PAYMENT_STATUS_META = {
  UNPAID: { label: 'Chưa thu', cls: 'badge-warning' },
  PARTIAL_PAID: { label: 'Thu một phần', cls: 'badge-info' },
  PAID: { label: 'Đã thu đủ', cls: 'badge-success' },
  OVERPAID: { label: 'Thu dư', cls: 'badge-success' },
  REFUNDED: { label: 'Đã hoàn tiền', cls: 'badge-neutral' },
  PARTIAL_REFUNDED: { label: 'Hoàn một phần', cls: 'badge-warning' },
  DISPUTED: { label: 'Tranh chấp', cls: 'badge-error' },
};

const ORDER_STATUS_META = {
  PENDING_CONFIRMATION: { label: 'Chờ xác nhận', cls: 'badge-warning' },
  RESERVED: { label: 'Đã giữ chỗ', cls: 'badge-info' },
  CONFIRMED: { label: 'Đã xác nhận', cls: 'badge-success' },
  PARTIAL_SHIPPED: { label: 'Giao một phần', cls: 'badge-warning' },
  SHIPPED: { label: 'Đang giao hàng', cls: 'badge-info' },
  COMPLETED: { label: 'Hoàn tất', cls: 'badge-success' },
  RETURNED: { label: 'Hoàn trả', cls: 'badge-error' },
  CANCELLED: { label: 'Đã hủy', cls: 'badge-error' },
  PAID_OUT_OF_STOCK: { label: 'Thiếu tồn sau TT', cls: 'badge-error' },
};

const PREFERRED_PAY_LABELS = {
  COD: 'COD (Thu hộ khi giao)',
  BANK_TRANSFER_AFTER_CONFIRM: 'Chuyển khoản sau xác nhận',
  PAY_AT_STORE: 'Thanh toán tại cửa hàng',
  INSTALLMENT_CONSULT: 'Cần tư vấn trả góp',
  VIETQR: 'VietQR',
};

function OrderList() {
  const { activeOrgId, activeOrg, adminUser } = useTenantAuth();
  const [orders, setOrders] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [queueSummary, setQueueSummary] = useState({
    pendingWebCount: 0,
    pendingConfirmationCount: 0,
    confirmedCount: 0,
    shippedCount: 0,
    completedCount: 0,
    cancelledCount: 0,
    allCount: 0,
  });
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [loading, setLoading] = useState(true);
  const [apiMode, setApiMode] = useState('checking');
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('ALL');
  const [channelFilter, setChannelFilter] = useState('ALL');
  const [selectedOrder, setSelectedOrder] = useState(null);
  const [loadingDetail, setLoadingDetail] = useState(false);
  const [feedback, setFeedback] = useState(null);
  const [busyAction, setBusyAction] = useState('');

  // Warehouses & Bank settings for Fulfillment Modals
  const [warehouses, setWarehouses] = useState([]);
  const [bankSettings, setBankSettings] = useState({
    bankBin: '970436',
    bankAccountNo: '',
    bankAccountName: '',
  });

  // Modals state
  const [confirmModalOpen, setConfirmModalOpen] = useState(false);
  const [confirmForm, setConfirmForm] = useState({
    warehouseRef: 'HCM-MAIN',
    shippingFee: 0,
    orderDiscountAmount: 0,
    adminNote: '',
  });

  const [payModalOpen, setPayModalOpen] = useState(false);
  const [payForm, setPayForm] = useState({
    paymentMethod: 'CASH',
    actualReceivedAmount: 0,
    providerTxnId: '',
  });

  const [shipModalOpen, setShipModalOpen] = useState(false);
  const [shipForm, setShipForm] = useState({
    warehouseRef: 'HCM-MAIN',
    carrierCode: 'SELF_DELIVERY',
    trackingNo: '',
    codAmount: 0,
    lines: [],
  });

  const [cancelModalOpen, setCancelModalOpen] = useState(false);
  const [cancelReason, setCancelReason] = useState('');

  const [invoiceModalOpen, setInvoiceModalOpen] = useState(false);
  const [invoiceForm, setInvoiceForm] = useState({
    buyerTaxCode: '',
    buyerCompanyName: '',
    buyerAddress: '',
    buyerEmail: '',
  });

  const [receiptData, setReceiptData] = useState(null);

  const actorName = adminUser?.username || 'sales-admin';

  // Load warehouses & VietQR bank config once per activeOrg
  useEffect(() => {
    let alive = true;
    Promise.all([
      inventoryService.getWarehouses(false).catch(() => []),
      settingsService.getEffective().catch(() => []),
    ])
      .then(([whList, effectiveSettings]) => {
        if (!alive) return;
        const normalizedWh = (Array.isArray(whList) ? whList.filter(Boolean) : []).map((w) => ({
          code: w.warehouseCode || w.WarehouseCode || w.code,
          name: w.warehouseName || w.WarehouseName || w.name || w.warehouseCode || w.WarehouseCode,
        })).filter((w) => w.code);
        setWarehouses(normalizedWh);

        const map = {};
        (Array.isArray(effectiveSettings) ? effectiveSettings.filter(Boolean) : []).forEach((s) => {
          const k = String(s.settingKey ?? s.SettingKey ?? '').toLowerCase();
          const v = s.value ?? s.Value ?? s.effectiveValue ?? '';
          if (k) map[k] = String(v);
        });
        setBankSettings({
          bankBin: map['payment.bankbin'] || '970436',
          bankAccountNo: map['payment.bankaccountno'] || '',
          bankAccountName: map['payment.bankaccountname'] || '',
        });
      })
      .catch((err) => {
        console.warn('[OrderList] Failed to initialize warehouses/bank settings:', err?.message || err);
      });
    return () => {
      alive = false;
    };
  }, [activeOrgId]);

  const loadOrders = useCallback(async () => {
    setLoading(true);
    try {
      const paged = await orderService.getOrdersPaged({
        search: search.trim() || undefined,
        orderStatus: statusFilter !== 'ALL' ? statusFilter : undefined,
        channel: channelFilter !== 'ALL' ? channelFilter : undefined,
        page,
        pageSize,
      });
      const items = Array.isArray(paged?.items) ? paged.items : [];
      setOrders(items);
      setTotalCount(Number(paged?.totalCount ?? items.length));
      if (paged?.summary) {
        setQueueSummary({
          pendingWebCount: Number(paged.summary.pendingWebCount ?? paged.summary.PendingWebCount ?? 0),
          pendingConfirmationCount: Number(paged.summary.pendingConfirmationCount ?? paged.summary.PendingConfirmationCount ?? 0),
          confirmedCount: Number(paged.summary.confirmedCount ?? paged.summary.ConfirmedCount ?? 0),
          shippedCount: Number(paged.summary.shippedCount ?? paged.summary.ShippedCount ?? 0),
          completedCount: Number(paged.summary.completedCount ?? paged.summary.CompletedCount ?? 0),
          cancelledCount: Number(paged.summary.cancelledCount ?? paged.summary.CancelledCount ?? 0),
          allCount: Number(paged.summary.allCount ?? paged.summary.AllCount ?? items.length),
        });
      }
      setApiMode('live');
    } catch (err) {
      setOrders([]);
      setTotalCount(0);
      setApiMode('error');
      setFeedback({ type: 'error', text: err?.message || 'Không thể tải danh sách đơn hàng từ ORDER_SERVICE.' });
    } finally {
      setLoading(false);
    }
  }, [search, statusFilter, channelFilter, page, pageSize]);

  useEffect(() => {
    const t = setTimeout(() => {
      loadOrders();
    }, 150);
    return () => clearTimeout(t);
  }, [loadOrders, activeOrgId]);

  const handleViewDetail = async (orderId) => {
    setFeedback(null);
    setLoadingDetail(true);
    try {
      const detail = await orderService.getOrderById(orderId);
      setSelectedOrder(detail);
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể tải chi tiết đơn hàng từ API.' });
    } finally {
      setLoadingDetail(false);
    }
  };

  const refreshSelectedAndList = async (orderId) => {
    await loadOrders();
    if (orderId) {
      try {
        const fresh = await orderService.getOrderById(orderId);
        setSelectedOrder(fresh);
      } catch (err) {
        setFeedback({ type: 'error', text: err?.message || 'Không thể tải lại chi tiết đơn hàng sau khi cập nhật.' });
      }
    }
  };

  // --- Action 1: Open Confirm Modal (PENDING_CONFIRMATION -> CONFIRMED + Reserve Stock) ---
  const openConfirmModal = (detail) => {
    const o = detail?.order || {};
    const curWh = o.warehouseRef || o.WarehouseRef || warehouses[0]?.code || 'HCM-MAIN';
    setConfirmForm({
      warehouseRef: curWh,
      shippingFee: Number(o.shippingFee ?? o.ShippingFee ?? 0),
      orderDiscountAmount: Number(o.orderDiscountAmount ?? o.OrderDiscountAmount ?? 0),
      adminNote: o.adminNote || o.AdminNote || '',
    });
    setConfirmModalOpen(true);
  };

  const submitConfirmOrder = async (e) => {
    e.preventDefault();
    const orderId = selectedOrder?.order?.orderId || selectedOrder?.order?.OrderId;
    const orderNo = selectedOrder?.order?.orderNo || selectedOrder?.order?.OrderNo;
    if (!orderId) return;
    setBusyAction('confirm');
    setFeedback(null);
    try {
      await orderService.confirmOrder(orderId, {
        warehouseRef: confirmForm.warehouseRef,
        shippingFee: Number(confirmForm.shippingFee) || 0,
        orderDiscountAmount: Number(confirmForm.orderDiscountAmount) || 0,
        adminNote: confirmForm.adminNote.trim() || undefined,
        actor: actorName,
      });
      setConfirmModalOpen(false);
      setFeedback({
        type: 'success',
        text: `Đã xác nhận đơn ${orderNo} và giữ chỗ tồn kho tại kho ${confirmForm.warehouseRef} thành công.`,
      });
      await refreshSelectedAndList(orderId);
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Xác nhận đơn & giữ chỗ tồn kho thất bại.' });
    } finally {
      setBusyAction('');
    }
  };

  // --- Action 2: Open Multi-Method Payment Modal ---
  const openPayModal = (detail) => {
    const o = detail?.order || {};
    const grand = Number(o.grandTotal ?? o.GrandTotal ?? 0);
    const paid = Number(o.paidAmount ?? o.PaidAmount ?? 0);
    const remaining = Math.max(0, grand - paid);
    const pref = String(o.preferredPaymentMethod || o.PreferredPaymentMethod || '').toUpperCase();
    const defaultMethod = pref.includes('BANK') || pref === 'VIETQR' ? 'VIETQR' : pref === 'COD' ? 'COD' : 'CASH';
    setPayForm({
      paymentMethod: defaultMethod,
      actualReceivedAmount: remaining,
      providerTxnId: '',
    });
    setPayModalOpen(true);
  };

  const submitRecordPayment = async (e) => {
    e.preventDefault();
    const o = selectedOrder?.order || {};
    const orderId = o.orderId || o.OrderId;
    const orderNo = o.orderNo || o.OrderNo;
    const amt = Number(payForm.actualReceivedAmount || 0);
    if (!orderId || amt <= 0) return;

    setBusyAction('pay');
    setFeedback(null);
    try {
      await orderService.recordPayment({
        orderId,
        paymentMethod: payForm.paymentMethod,
        providerName: payForm.paymentMethod === 'VIETQR' ? 'VIETQR_BANK' : payForm.paymentMethod,
        providerTxnId: payForm.providerTxnId.trim() || undefined,
        expectedAmount: amt,
        actualReceivedAmount: amt,
        createdBy: actorName,
      });
      setPayModalOpen(false);
      setFeedback({
        type: 'success',
        text: `Đã thu ${formatVnd(amt)} (${payForm.paymentMethod}) cho đơn ${orderNo}. Kế toán & Loyalty sẽ tự động đồng bộ qua Outbox.`,
      });
      await refreshSelectedAndList(orderId);
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Không thể ghi nhận thanh toán.' });
    } finally {
      setBusyAction('');
    }
  };

  // --- Action 3: Open Ship Modal (Issue Inventory + Serial/IMEI + Tracking) ---
  const openShipModal = (detail) => {
    const o = detail?.order || {};
    const lines = (detail?.lines || [])
      .map((ln) => {
        const qty = Number(ln.qty ?? ln.Qty ?? 0);
        const shipped = Number(ln.shippedQty ?? ln.ShippedQty ?? 0);
        const cancelled = Number(ln.cancelledQty ?? ln.CancelledQty ?? 0);
        const remaining = Math.max(0, qty - shipped - cancelled);
        return {
          orderLineId: ln.orderLineId || ln.OrderLineId,
          skuCode: ln.skuCode || ln.SkuCode,
          productName: ln.productNameSnapshot || ln.ProductNameSnapshot,
          remaining,
          shipQty: remaining,
          serialNo: '',
        };
      })
      .filter((ln) => ln.remaining > 0);

    const grand = Number(o.grandTotal ?? o.GrandTotal ?? 0);
    const paid = Number(o.paidAmount ?? o.PaidAmount ?? 0);
    setShipForm({
      warehouseRef: o.warehouseRef || o.WarehouseRef || warehouses[0]?.code || 'HCM-MAIN',
      carrierCode: 'SELF_DELIVERY',
      trackingNo: '',
      codAmount: Math.max(0, grand - paid),
      lines,
    });
    setShipModalOpen(true);
  };

  const submitShipOrder = async (e) => {
    e.preventDefault();
    const o = selectedOrder?.order || {};
    const orderId = o.orderId || o.OrderId;
    const orderNo = o.orderNo || o.OrderNo;
    const validLines = shipForm.lines.filter((ln) => Number(ln.shipQty) > 0);
    if (!orderId || validLines.length === 0) return;

    setBusyAction('ship');
    setFeedback(null);
    try {
      const res = await orderService.shipOrder(orderId, {
        warehouseRef: shipForm.warehouseRef,
        carrierCode: shipForm.carrierCode,
        trackingNo: shipForm.trackingNo.trim() || undefined,
        codAmount: Number(shipForm.codAmount) || 0,
        actor: actorName,
        lines: validLines.map((ln) => ({
          orderLineId: ln.orderLineId,
          shipQty: Number(ln.shipQty),
          serialNo: ln.serialNo.trim() || undefined,
        })),
      });
      setShipModalOpen(false);
      setFeedback({
        type: 'success',
        text: `Đã xuất kho & tạo vận đơn ${res?.data?.shipmentNo || ''} cho đơn ${orderNo} (trừ tồn OnHand & hạch toán COGS 632/156).`,
      });
      await refreshSelectedAndList(orderId);
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Xuất kho & giao hàng thất bại.' });
    } finally {
      setBusyAction('');
    }
  };

  // --- Action 4: Complete Order ---
  const handleCompleteOrder = async () => {
    const o = selectedOrder?.order || {};
    const orderId = o.orderId || o.OrderId;
    const orderNo = o.orderNo || o.OrderNo;
    if (!orderId) return;
    setBusyAction('complete');
    setFeedback(null);
    try {
      await orderService.completeOrder(orderId, {
        actor: actorName,
        note: 'Admin chốt hoàn tất đơn hàng trên Order Fulfillment Workbench',
      });
      setFeedback({ type: 'success', text: `Đã chốt hoàn tất đơn hàng ${orderNo} (COMPLETED).` });
      await refreshSelectedAndList(orderId);
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Không thể hoàn tất đơn hàng.' });
    } finally {
      setBusyAction('');
    }
  };

  // --- Action 5: Cancel Order ---
  const submitCancelOrder = async (e) => {
    e.preventDefault();
    const o = selectedOrder?.order || {};
    const orderId = o.orderId || o.OrderId;
    const orderNo = o.orderNo || o.OrderNo;
    if (!orderId) return;
    setBusyAction('cancel');
    setFeedback(null);
    try {
      await orderService.cancelOrder(orderId, cancelReason.trim() || 'Admin hủy đơn từ trung tâm xử lý đơn hàng', actorName);
      setCancelModalOpen(false);
      setCancelReason('');
      setFeedback({ type: 'success', text: `Đã hủy đơn ${orderNo} thành công.` });
      await refreshSelectedAndList(orderId);
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Không thể hủy đơn hàng.' });
    } finally {
      setBusyAction('');
    }
  };

  // --- Action 6: Open TT78 VAT Invoice Modal (U1 — replaces window.prompt) ---
  const openInvoiceModal = () => {
    const o = selectedOrder?.order || {};
    setInvoiceForm({
      buyerTaxCode: '',
      buyerCompanyName: o.customerName || o.CustomerName || '',
      buyerAddress: o.shippingAddress || o.ShippingAddress || '',
      buyerEmail: '',
    });
    setInvoiceModalOpen(true);
  };

  const submitIssueInvoice = async (e, personalOnly = false) => {
    if (e) e.preventDefault();
    const o = selectedOrder?.order || {};
    const orderId = o.orderId || o.OrderId;
    const orderNo = o.orderNo || o.OrderNo;
    if (!orderId) return;
    setBusyAction('invoice');
    setFeedback(null);
    try {
      const taxCode = personalOnly ? '' : invoiceForm.buyerTaxCode.trim();
      const res = await orderService.issueInvoice(orderId, taxCode);
      const invNo = res?.data?.invoiceNo || res?.data?.InvoiceNo || 'VAT-OK';
      setInvoiceModalOpen(false);
      setFeedback({
        type: 'success',
        text: `Đã phát hành Hóa đơn GTGT (${invNo}) theo NĐ 123/TT 78 cho đơn ${orderNo}${taxCode ? ` · MST: ${taxCode}` : ' (Khách cá nhân)'}.`,
      });
      await refreshSelectedAndList(orderId);
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Không thể phát hành hóa đơn GTGT.' });
    } finally {
      setBusyAction('');
    }
  };

  // --- Action 7: Print Industry-Specific Receipt / Warranty via ReceiptPrintModal ---
  const handleOpenReceiptPrint = () => {
    if (!selectedOrder?.order) return;
    const o = selectedOrder.order;
    const lines = (selectedOrder.lines || []).map((ln) => ({
      id: ln.orderLineId || ln.OrderLineId,
      lineType: ln.lineType || ln.LineType || 'SALE',
      productName: ln.productNameSnapshot || ln.ProductNameSnapshot,
      skuCode: ln.skuCode || ln.SkuCode,
      qty: Number(ln.qty ?? ln.Qty ?? 1),
      unitCode: ln.unitCodeSnapshot || ln.UnitCodeSnapshot || 'PCS',
      unitPrice: Number(ln.unitPrice ?? ln.UnitPrice ?? 0),
      lineTotal: Number(ln.lineTotal ?? ln.LineTotal ?? 0),
    }));
    const payments = (selectedOrder.payments || []).map((p) => ({
      method: p.paymentMethod || p.PaymentMethod || 'CASH',
      amount: Number(p.actualReceivedAmount ?? p.ActualReceivedAmount ?? 0),
    }));

    setReceiptData({
      industryCode: activeOrg?.primaryIndustryCode || '',
      orgName: activeOrg?.organizationName || 'ERP ELITE STORE',
      orgAddress: activeOrg?.headquarters || '',
      orgHotline: activeOrg?.hotline || '',
      orderNo: o.orderNo || o.OrderNo,
      createdAt: (o.createdAtUtc || o.CreatedAtUtc)
        ? formatDateTimeVN(o.createdAtUtc || o.CreatedAtUtc)
        : formatDateTimeVN(new Date()),
      cashier: o.confirmedBy || o.ConfirmedBy || actorName,
      customer: {
        fullName: o.customerName || o.CustomerName || 'Khách lẻ',
        phone: o.customerPhone || o.CustomerPhone || '',
        addressLine: o.shippingAddress || o.ShippingAddress || '',
      },
      lines,
      subTotal: Number(o.subTotal ?? o.SubTotal ?? 0),
      discountTotal: Number(o.lineDiscountTotal ?? o.LineDiscountTotal ?? 0) + Number(o.orderDiscountAmount ?? o.OrderDiscountAmount ?? 0),
      taxAmount: Number(o.taxAmount ?? o.TaxAmount ?? 0),
      grandTotal: Number(o.grandTotal ?? o.GrandTotal ?? 0),
      buybackTotal: Number(o.buybackTotal ?? o.BuybackTotal ?? 0),
      netSettlementAmount: Number(o.netSettlementAmount ?? o.NetSettlementAmount ?? o.grandTotal ?? o.GrandTotal ?? 0),
      payments,
      changeAmount: 0,
    });
  };

  const renderStatusBadge = (status) => {
    const code = String(status || '').toUpperCase();
    const meta = ORDER_STATUS_META[code] || { label: code, cls: 'badge-neutral' };
    return <span className={`badge ${meta.cls}`}>{meta.label}</span>;
  };

  const renderPaymentStatusBadge = (payStatus) => {
    const code = String(payStatus || 'UNPAID').toUpperCase();
    const meta = PAYMENT_STATUS_META[code] || { label: code, cls: 'badge-neutral' };
    return <span className={`badge ${meta.cls}`}>{meta.label}</span>;
  };

  const applyQueueTab = (statusVal, channelVal = 'ALL') => {
    setStatusFilter(statusVal);
    setChannelFilter(channelVal);
    setPage(1);
  };

  const selHeader = selectedOrder?.order || null;
  const selStatus = String(selHeader?.orderStatus || selHeader?.OrderStatus || '').toUpperCase();
  const selPayStatus = String(selHeader?.paymentStatus || selHeader?.PaymentStatus || 'UNPAID').toUpperCase();
  const selGrand = Number(selHeader?.grandTotal ?? selHeader?.GrandTotal ?? 0);
  const selPaid = Number(selHeader?.paidAmount ?? selHeader?.PaidAmount ?? 0);
  const selRemaining = Math.max(0, selGrand - selPaid);
  const selOrderNo = selHeader?.orderNo || selHeader?.OrderNo || '';
  const selPhone = selHeader?.customerPhone || selHeader?.CustomerPhone || '';
  const selPrefPay = String(selHeader?.preferredPaymentMethod || selHeader?.PreferredPaymentMethod || '').toUpperCase();

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Trung tâm Xử lý Đơn hàng (Storefront WEB &amp; POS)</h1>
          <p>
            Tiếp nhận yêu cầu đặt hàng từ Storefront, gọi xác nhận khách, giữ chỗ tồn kho, thu tiền đa phương thức, xuất kho &amp; in chứng từ đúng ngành.
          </p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${apiMode === 'live' ? 'badge-success' : 'badge-error'}`}>
            {apiMode === 'live' ? 'Live Order API' : 'API Lỗi / Ngoại tuyến'}
          </span>
          <button type="button" className="btn-outline" onClick={loadOrders}>
            <RefreshCw size={15} /> Làm mới
          </button>
          <Link to="/admin/orders/create" className="btn-primary">
            <ShoppingBag size={16} /> Mở Quầy POS
          </Link>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={17} /> : <AlertCircle size={17} />}
          <span>{feedback.text}</span>
        </div>
      )}

      {/* Hàng đợi trạng thái có bộ đếm nổi bật cho Đơn Web chờ xác nhận */}
      <div className="tabs-bar" style={{ flexWrap: 'wrap' }}>
        <button
          type="button"
          className={`tab-btn ${statusFilter === 'PENDING_CONFIRMATION' ? 'active' : ''}`}
          onClick={() => applyQueueTab('PENDING_CONFIRMATION', 'WEB')}
        >
          <Clock size={14} /> Đơn Web chờ xác nhận
          <span
            className="badge badge-warning"
            style={{ marginLeft: 6, padding: '0.1rem 0.45rem', fontSize: '0.74rem' }}
          >
            {queueSummary.pendingWebCount}
          </span>
        </button>
        <button
          type="button"
          className={`tab-btn ${statusFilter === 'CONFIRMED' ? 'active' : ''}`}
          onClick={() => applyQueueTab('CONFIRMED', 'ALL')}
        >
          Đã xác nhận ({queueSummary.confirmedCount})
        </button>
        <button
          type="button"
          className={`tab-btn ${statusFilter === 'SHIPPED' ? 'active' : ''}`}
          onClick={() => applyQueueTab('SHIPPED', 'ALL')}
        >
          Đang giao ({queueSummary.shippedCount})
        </button>
        <button
          type="button"
          className={`tab-btn ${statusFilter === 'COMPLETED' ? 'active' : ''}`}
          onClick={() => applyQueueTab('COMPLETED', 'ALL')}
        >
          Hoàn tất ({queueSummary.completedCount})
        </button>
        <button
          type="button"
          className={`tab-btn ${statusFilter === 'CANCELLED' ? 'active' : ''}`}
          onClick={() => applyQueueTab('CANCELLED', 'ALL')}
        >
          Đã hủy ({queueSummary.cancelledCount})
        </button>
        <button
          type="button"
          className={`tab-btn ${statusFilter === 'ALL' ? 'active' : ''}`}
          onClick={() => applyQueueTab('ALL', 'ALL')}
        >
          Tất cả ({queueSummary.allCount})
        </button>
      </div>

      <div className="card table-filters">
        <div className="search-box">
          <Search size={17} />
          <input
            type="text"
            value={search}
            onChange={(e) => {
              setSearch(e.target.value);
              setPage(1);
            }}
            placeholder="Tìm theo mã đơn hàng, tên khách hàng, số điện thoại..."
          />
        </div>
        <div className="filter-actions" style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
          <select
            className="filter-select"
            value={channelFilter}
            onChange={(e) => {
              setChannelFilter(e.target.value);
              setPage(1);
            }}
          >
            <option value="ALL">Tất cả kênh</option>
            <option value="WEB">Storefront (WEB)</option>
            <option value="POS">Quầy bán lẻ (POS)</option>
            <option value="POS_FORMULA">POS Công thức</option>
          </select>
          <select
            className="filter-select"
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value);
              setPage(1);
            }}
          >
            <option value="ALL">Tất cả trạng thái</option>
            <option value="PENDING_CONFIRMATION">Chờ xác nhận (PENDING_CONFIRMATION)</option>
            <option value="RESERVED">Đã giữ chỗ (RESERVED)</option>
            <option value="CONFIRMED">Đã xác nhận (CONFIRMED)</option>
            <option value="PARTIAL_SHIPPED">Giao một phần (PARTIAL_SHIPPED)</option>
            <option value="SHIPPED">Đang giao (SHIPPED)</option>
            <option value="COMPLETED">Hoàn tất (COMPLETED)</option>
            <option value="RETURNED">Hoàn trả (RETURNED)</option>
            <option value="CANCELLED">Đã hủy (CANCELLED)</option>
          </select>
        </div>
      </div>

      <div className="card table-container">
        <table className="data-table">
          <thead>
            <tr>
              <th>Số đơn / Kênh</th>
              <th>Khách hàng &amp; Liên hệ</th>
              <th>Kho xuất</th>
              <th className="num-cell">Tổng / Đã thu</th>
              <th>TT Thanh toán</th>
              <th>Trạng thái đơn</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr>
                <td colSpan={7} style={{ textAlign: 'center', padding: '2rem' }} className="text-muted">
                  Đang tải danh sách đơn hàng...
                </td>
              </tr>
            ) : orders.length === 0 ? (
              <tr>
                <td colSpan={7} style={{ textAlign: 'center', padding: '2rem' }} className="text-muted">
                  Không có đơn hàng nào khớp bộ lọc hiện tại.
                </td>
              </tr>
            ) : (
              orders.map((order) => {
                const id = order.orderId || order.OrderId;
                const no = order.orderNo || order.OrderNo;
                const channel = String(order.channel || order.Channel || 'POS').toUpperCase();
                const cus = order.customerName || order.CustomerName || 'Khách lẻ';
                const phone = order.customerPhone || order.CustomerPhone || '';
                const wh = order.warehouseRef || order.WarehouseRef || 'HCM-MAIN';
                const total = Number(order.grandTotal ?? order.GrandTotal ?? 0);
                const paid = Number(order.paidAmount ?? order.PaidAmount ?? 0);
                const payStatus = String(order.paymentStatus || order.PaymentStatus || 'UNPAID').toUpperCase();
                const status = String(order.orderStatus || order.OrderStatus || 'RESERVED').toUpperCase();
                const prefPay = String(order.preferredPaymentMethod || order.PreferredPaymentMethod || '').toUpperCase();
                const isSelected = (selHeader?.orderId || selHeader?.OrderId) === id;

                return (
                  <tr key={id} style={isSelected ? { background: 'var(--bg-muted)' } : undefined}>
                    <td>
                      <code className="sku-code">{no}</code>
                      <div style={{ marginTop: 3, display: 'flex', gap: 4, alignItems: 'center' }}>
                        <span className={`badge ${channel === 'WEB' ? 'badge-primary' : 'badge-neutral'}`} style={{ fontSize: '0.7rem' }}>
                          {channel}
                        </span>
                      </div>
                    </td>
                    <td>
                      <div className="product-info-mini">
                        <strong>{cus}</strong>
                        <span>
                          {phone ? `${phone}` : ''}
                          {prefPay ? ` · ${PREFERRED_PAY_LABELS[prefPay] || prefPay}` : ''}
                        </span>
                      </div>
                    </td>
                    <td><code>{wh}</code></td>
                    <td className="num-cell tabular">
                      <strong>{formatVnd(total)}</strong>
                      {paid > 0 && (
                        <div style={{ fontSize: '0.75rem', color: 'var(--success)' }}>
                          Đã thu: {formatVnd(paid)}
                        </div>
                      )}
                    </td>
                    <td>{renderPaymentStatusBadge(payStatus)}</td>
                    <td>{renderStatusBadge(status)}</td>
                    <td>
                      <div className="actions-cell">
                        <button
                          type="button"
                          className={status === 'PENDING_CONFIRMATION' ? 'btn-primary' : 'btn-outline'}
                          style={{ padding: '0.3rem 0.65rem', fontSize: '0.78rem' }}
                          onClick={() => handleViewDetail(id)}
                        >
                          <Eye size={13} /> {status === 'PENDING_CONFIRMATION' ? 'Xử lý đơn' : 'Chi tiết'}
                        </button>
                      </div>
                    </td>
                  </tr>
                );
              })
            )}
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
          itemLabel="đơn hàng"
        />
      </div>

      {/* ORDER FULFILLMENT WORKBENCH PANEL */}
      {loadingDetail && (
        <div className="card text-muted" style={{ textAlign: 'center', padding: '1.5rem' }}>
          Đang tải chi tiết đơn hàng...
        </div>
      )}

      {selectedOrder && selHeader && !loadingDetail && (
        <div className="card" style={{ display: 'grid', gap: '1.15rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', flexWrap: 'wrap', gap: '0.75rem', borderBottom: '1px solid var(--border-subtle)', paddingBottom: '0.85rem' }}>
            <div>
              <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
                <h2 style={{ margin: 0, fontSize: '1.18rem' }}>Đơn hàng {selOrderNo}</h2>
                {renderStatusBadge(selStatus)}
                {renderPaymentStatusBadge(selPayStatus)}
                <span className="badge badge-neutral">{selHeader.channel || selHeader.Channel || 'POS'}</span>
              </div>
              <div className="text-muted" style={{ fontSize: '0.84rem', marginTop: 4 }}>
                Khách hàng: <strong>{selHeader.customerName || selHeader.CustomerName || 'Khách lẻ'}</strong>
                {selPhone && (
                  <>
                    {' · '}
                    <a href={`tel:${selPhone}`} style={{ color: 'var(--primary)', fontWeight: 600 }}>
                      <Phone size={12} style={{ verticalAlign: 'middle' }} /> {selPhone}
                    </a>
                  </>
                )}
                {' · '}Địa chỉ: {selHeader.shippingAddress || selHeader.ShippingAddress || 'Tại quầy'}
              </div>
              {selPrefPay && (
                <div className="text-muted" style={{ fontSize: '0.82rem', marginTop: 2 }}>
                  Nguyện vọng thanh toán: <strong>{PREFERRED_PAY_LABELS[selPrefPay] || selPrefPay}</strong>
                </div>
              )}
              {(selHeader.notes || selHeader.Notes || selHeader.adminNote || selHeader.AdminNote) && (
                <div className="text-muted" style={{ fontSize: '0.82rem', marginTop: 2 }}>
                  Ghi chú: {selHeader.notes || selHeader.Notes || ''}{' '}
                  {(selHeader.adminNote || selHeader.AdminNote) ? `| Admin: ${selHeader.adminNote || selHeader.AdminNote}` : ''}
                </div>
              )}
            </div>
            <button type="button" className="btn-icon-sm" onClick={() => setSelectedOrder(null)}>
              <X size={16} />
            </button>
          </div>

          {/* Fulfillment Action Toolbar */}
          <div style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap', alignItems: 'center' }}>
            {selStatus === 'PENDING_CONFIRMATION' && (
              <>
                <button
                  type="button"
                  className="btn-primary"
                  onClick={() => openConfirmModal(selectedOrder)}
                  disabled={!!busyAction}
                >
                  <CheckCircle size={15} /> Xác nhận đơn &amp; Giữ tồn kho
                </button>
                <button
                  type="button"
                  className="btn-outline"
                  style={{ color: 'var(--danger)' }}
                  onClick={() => setCancelModalOpen(true)}
                  disabled={!!busyAction}
                >
                  <XCircle size={15} /> Từ chối / Hủy đơn
                </button>
              </>
            )}

            {selRemaining > 0 && ['CONFIRMED', 'RESERVED', 'PARTIAL_SHIPPED', 'SHIPPED'].includes(selStatus) && (
              <button
                type="button"
                className="btn-primary"
                onClick={() => openPayModal(selectedOrder)}
                disabled={!!busyAction}
              >
                <CreditCard size={15} /> Thu tiền / Đối soát ({formatVnd(selRemaining)})
              </button>
            )}

            {['CONFIRMED', 'RESERVED', 'PARTIAL_SHIPPED'].includes(selStatus) && (
              <button
                type="button"
                className="btn-outline"
                onClick={() => openShipModal(selectedOrder)}
                disabled={!!busyAction}
              >
                <Truck size={15} /> Xuất kho &amp; Giao hàng
              </button>
            )}

            {(selStatus === 'SHIPPED' || (['CONFIRMED', 'PARTIAL_SHIPPED'].includes(selStatus) && selPayStatus === 'PAID')) && (
              <button
                type="button"
                className="btn-primary"
                onClick={handleCompleteOrder}
                disabled={busyAction === 'complete'}
              >
                <CheckSquare size={15} /> {busyAction === 'complete' ? 'Đang chốt...' : 'Hoàn tất đơn'}
              </button>
            )}

            {['RESERVED', 'CONFIRMED'].includes(selStatus) && (
              <button
                type="button"
                className="btn-outline"
                style={{ color: 'var(--danger)' }}
                onClick={() => setCancelModalOpen(true)}
                disabled={!!busyAction}
              >
                <XCircle size={15} /> Hủy đơn &amp; Nhả kho
              </button>
            )}

            {selStatus !== 'CANCELLED' && selStatus !== 'PENDING_CONFIRMATION' && (
              <>
                <button
                  type="button"
                  className="btn-outline"
                  onClick={openInvoiceModal}
                  disabled={busyAction === 'invoice'}
                >
                  <FileText size={15} /> {busyAction === 'invoice' ? 'Đang phát hành...' : 'Xuất Hóa đơn GTGT'}
                </button>
                <button type="button" className="btn-outline" onClick={handleOpenReceiptPrint}>
                  <Printer size={15} /> In Phiếu / Hóa đơn
                </button>
              </>
            )}
          </div>

          {/* Lines Table */}
          <div className="table-container">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Mã SKU</th>
                  <th>Tên sản phẩm</th>
                  <th>Kho</th>
                  <th className="num-cell">Đặt / Giao / Trả</th>
                  <th className="num-cell">Đơn giá</th>
                  <th className="num-cell">Thành tiền</th>
                </tr>
              </thead>
              <tbody>
                {(selectedOrder.lines || []).map((l) => (
                  <tr key={l.orderLineId || l.OrderLineId}>
                    <td><code>{l.skuCode || l.SkuCode}</code></td>
                    <td><strong>{l.productNameSnapshot || l.ProductNameSnapshot}</strong></td>
                    <td><code>{l.warehouseRef || l.WarehouseRef}</code></td>
                    <td className="num-cell tabular">
                      {l.qty ?? l.Qty} / {l.shippedQty ?? l.ShippedQty ?? 0} / {l.returnedQty ?? l.ReturnedQty ?? 0}
                    </td>
                    <td className="num-cell tabular">{formatVnd(l.unitPrice ?? l.UnitPrice ?? 0)}</td>
                    <td className="num-cell tabular"><strong>{formatVnd(l.lineTotal ?? l.LineTotal ?? 0)}</strong></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          {/* Financial & History Summary */}
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(260px, 1fr))', gap: '1rem' }}>
            <div className="surface-muted" style={{ padding: '0.85rem', borderRadius: 10, fontSize: '0.84rem', display: 'grid', gap: '0.35rem' }}>
              <strong>Tổng hợp tài chính</strong>
              <div className="summary-row"><span>Tạm tính</span><span>{formatVnd(selHeader.subTotal ?? selHeader.SubTotal ?? 0)}</span></div>
              <div className="summary-row"><span>Phí vận chuyển</span><span>{formatVnd(selHeader.shippingFee ?? selHeader.ShippingFee ?? 0)}</span></div>
              <div className="summary-row"><span>Giảm giá đơn</span><span className="text-success">-{formatVnd(selHeader.orderDiscountAmount ?? selHeader.OrderDiscountAmount ?? 0)}</span></div>
              <div className="summary-row"><span>Thuế GTGT</span><span>{formatVnd(selHeader.taxAmount ?? selHeader.TaxAmount ?? 0)}</span></div>
              <div className="summary-row"><strong>Tổng cộng</strong><strong>{formatVnd(selGrand)}</strong></div>
              <div className="summary-row"><span>Đã thu / Còn lại</span><span>{formatVnd(selPaid)} / <strong>{formatVnd(selRemaining)}</strong></span></div>
            </div>

            <div className="surface-muted" style={{ padding: '0.85rem', borderRadius: 10, fontSize: '0.82rem', display: 'grid', gap: '0.35rem', alignContent: 'start' }}>
              <strong>Lịch sử trạng thái ({(selectedOrder.histories || []).length})</strong>
              {(selectedOrder.histories || []).map((h, idx) => (
                <div key={h.historyId || h.HistoryId || idx} className="text-muted">
                  • <strong>{ORDER_STATUS_META[String(h.toStatus || h.ToStatus || '').toUpperCase()]?.label || (h.toStatus || h.ToStatus)}</strong>: {h.reason || h.Reason || ''} ({h.changedBy || h.ChangedBy || 'system'}
                  {(h.changedAtUtc || h.ChangedAtUtc) ? ` · ${formatDateTimeVN(h.changedAtUtc || h.ChangedAtUtc)}` : ''})
                </div>
              ))}
              {(selectedOrder.shipments || []).length > 0 && (
                <div style={{ marginTop: 6 }}>
                  <strong>Vận đơn ({selectedOrder.shipments.length}):</strong>
                  {selectedOrder.shipments.map((s) => (
                    <div key={s.shipmentId || s.ShipmentId} className="text-muted">
                      • <code>{s.shipmentNo || s.ShipmentNo}</code> · {s.carrierCode || s.CarrierCode || 'SELF'} · Mã vận đơn: <strong>{s.trackingNo || s.TrackingNo || '-'}</strong>
                    </div>
                  ))}
                </div>
              )}
            </div>
          </div>
        </div>
      )}

      {/* MODAL 1: XÁC NHẬN ĐƠN & CHỌN KHO XUẤT */}
      {confirmModalOpen && (
        <div role="dialog" aria-modal="true" style={{ position: 'fixed', inset: 0, zIndex: 1100, background: 'rgba(15, 23, 42, 0.55)', display: 'flex', alignItems: 'center', justifyContent: 'center', padding: '1rem' }}>
          <form onSubmit={submitConfirmOrder} className="card" style={{ width: '100%', maxWidth: 500, display: 'grid', gap: '1rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <h3 style={{ margin: 0 }}>Xác nhận đơn {selOrderNo} &amp; Giữ chỗ tồn kho</h3>
              <button type="button" className="btn-icon-sm" onClick={() => setConfirmModalOpen(false)}><X size={16} /></button>
            </div>
            <div className="input-field">
              <label>Kho xuất hàng (Saga sẽ giữ chỗ tồn kho tại kho này) *</label>
              {warehouses.length > 0 ? (
                <select value={confirmForm.warehouseRef} onChange={(e) => setConfirmForm((f) => ({ ...f, warehouseRef: e.target.value }))} required>
                  {warehouses.map((w) => (
                    <option key={w.code} value={w.code}>{w.code} — {w.name}</option>
                  ))}
                </select>
              ) : (
                <input value={confirmForm.warehouseRef} onChange={(e) => setConfirmForm((f) => ({ ...f, warehouseRef: e.target.value }))} required />
              )}
            </div>
            <div className="input-group-grid">
              <div className="input-field">
                <label>Phí vận chuyển (₫)</label>
                <input type="number" min="0" value={confirmForm.shippingFee} onChange={(e) => setConfirmForm((f) => ({ ...f, shippingFee: e.target.value }))} />
              </div>
              <div className="input-field">
                <label>Giảm giá cấp đơn (₫)</label>
                <input type="number" min="0" value={confirmForm.orderDiscountAmount} onChange={(e) => setConfirmForm((f) => ({ ...f, orderDiscountAmount: e.target.value }))} />
              </div>
            </div>
            <div className="input-field">
              <label>Ghi chú sau khi gọi xác nhận với khách</label>
              <input
                value={confirmForm.adminNote}
                onChange={(e) => setConfirmForm((f) => ({ ...f, adminNote: e.target.value }))}
                placeholder="VD: Đã gọi khách xác nhận giao chiều mai, khách chuyển khoản VietQR..."
              />
            </div>
            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.6rem' }}>
              <button type="button" className="btn-outline" onClick={() => setConfirmModalOpen(false)}>Đóng</button>
              <button type="submit" className="btn-primary" disabled={busyAction === 'confirm'}>
                {busyAction === 'confirm' ? 'Đang giữ kho...' : 'Xác nhận & Giữ tồn kho'}
              </button>
            </div>
          </form>
        </div>
      )}

      {/* MODAL 2: THU TIỀN ĐA PHƯƠNG THỨC (TÍCH HỢP VIETQR TRÊN ADMIN) */}
      {payModalOpen && (
        <div role="dialog" aria-modal="true" style={{ position: 'fixed', inset: 0, zIndex: 1100, background: 'rgba(15, 23, 42, 0.55)', display: 'flex', alignItems: 'center', justifyContent: 'center', padding: '1rem' }}>
          <form onSubmit={submitRecordPayment} className="card" style={{ width: '100%', maxWidth: 520, maxHeight: '90vh', overflowY: 'auto', display: 'grid', gap: '1rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <h3 style={{ margin: 0 }}>Thu tiền / Đối soát đơn {selOrderNo}</h3>
              <button type="button" className="btn-icon-sm" onClick={() => setPayModalOpen(false)}><X size={16} /></button>
            </div>
            <div className="input-group-grid">
              <div className="input-field">
                <label>Phương thức thanh toán</label>
                <select value={payForm.paymentMethod} onChange={(e) => setPayForm((f) => ({ ...f, paymentMethod: e.target.value }))}>
                  <option value="CASH">Tiền mặt (CASH)</option>
                  <option value="VIETQR">Chuyển khoản VietQR</option>
                  <option value="CARD">Thẻ ATM / Visa / Master</option>
                  <option value="COD">COD (ĐVVC đã đối soát thu hộ)</option>
                </select>
              </div>
              <div className="input-field">
                <label>Số tiền thực nhận (₫)</label>
                <input
                  type="number"
                  min="1"
                  value={payForm.actualReceivedAmount}
                  onChange={(e) => setPayForm((f) => ({ ...f, actualReceivedAmount: e.target.value }))}
                  required
                />
              </div>
            </div>
            {payForm.paymentMethod === 'VIETQR' && (
              <VietQrPaymentBox
                bankBin={bankSettings.bankBin}
                bankAccountNo={bankSettings.bankAccountNo}
                bankAccountName={bankSettings.bankAccountName}
                amount={Number(payForm.actualReceivedAmount || selRemaining)}
                addInfo={selOrderNo}
                size={190}
              />
            )}
            <div className="input-field">
              <label>Mã giao dịch ngân hàng / Tham chiếu (tùy chọn)</label>
              <input
                value={payForm.providerTxnId}
                onChange={(e) => setPayForm((f) => ({ ...f, providerTxnId: e.target.value }))}
                placeholder="VD: FT261205889912"
              />
            </div>
            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.6rem' }}>
              <button type="button" className="btn-outline" onClick={() => setPayModalOpen(false)}>Đóng</button>
              <button type="submit" className="btn-primary" disabled={busyAction === 'pay'}>
                {busyAction === 'pay' ? 'Đang ghi nhận...' : 'Xác nhận đã thu tiền'}
              </button>
            </div>
          </form>
        </div>
      )}

      {/* MODAL 3: XUẤT KHO & GIAO HÀNG (SHIP + SERIAL/IMEI) */}
      {shipModalOpen && (
        <div role="dialog" aria-modal="true" style={{ position: 'fixed', inset: 0, zIndex: 1100, background: 'rgba(15, 23, 42, 0.55)', display: 'flex', alignItems: 'center', justifyContent: 'center', padding: '1rem' }}>
          <form onSubmit={submitShipOrder} className="card" style={{ width: '100%', maxWidth: 680, maxHeight: '90vh', overflowY: 'auto', display: 'grid', gap: '1rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <h3 style={{ margin: 0 }}>Xuất kho &amp; Giao hàng — {selOrderNo}</h3>
              <button type="button" className="btn-icon-sm" onClick={() => setShipModalOpen(false)}><X size={16} /></button>
            </div>
            <div className="input-group-grid">
              <div className="input-field">
                <label>Đơn vị vận chuyển</label>
                <select value={shipForm.carrierCode} onChange={(e) => setShipForm((f) => ({ ...f, carrierCode: e.target.value }))}>
                  <option value="SELF_DELIVERY">Nhân viên cửa hàng giao</option>
                  <option value="STORE_PICKUP">Khách nhận tại Showroom</option>
                  <option value="GHN">Giao Hàng Nhanh (GHN)</option>
                  <option value="GHTK">Giao Hàng Tiết Kiệm (GHTK)</option>
                  <option value="VIETTEL_POST">Viettel Post</option>
                </select>
              </div>
              <div className="input-field">
                <label>Mã vận đơn (Tracking No)</label>
                <input
                  value={shipForm.trackingNo}
                  onChange={(e) => setShipForm((f) => ({ ...f, trackingNo: e.target.value }))}
                  placeholder="VD: GHN-8899123"
                />
              </div>
            </div>
            <div className="input-field">
              <label>Tiền thu hộ COD (₫)</label>
              <input type="number" min="0" value={shipForm.codAmount} onChange={(e) => setShipForm((f) => ({ ...f, codAmount: e.target.value }))} />
            </div>

            <div className="table-container">
              <table className="data-table">
                <thead>
                  <tr>
                    <th>SKU / Sản phẩm</th>
                    <th className="num-cell">Còn lại</th>
                    <th className="num-cell">SL giao</th>
                    <th>Serial / IMEI (nếu có)</th>
                  </tr>
                </thead>
                <tbody>
                  {shipForm.lines.map((ln, idx) => (
                    <tr key={ln.orderLineId}>
                      <td>
                        <code>{ln.skuCode}</code>
                        <div style={{ fontSize: '0.8rem' }}>{ln.productName}</div>
                      </td>
                      <td className="num-cell tabular">{ln.remaining}</td>
                      <td className="num-cell">
                        <input
                          type="number"
                          min="0"
                          max={ln.remaining}
                          step="any"
                          style={{ width: 78 }}
                          value={ln.shipQty}
                          onChange={(e) =>
                            setShipForm((f) => ({
                              ...f,
                              lines: f.lines.map((item, i) => (i === idx ? { ...item, shipQty: e.target.value } : item)),
                            }))
                          }
                        />
                      </td>
                      <td>
                        <input
                          type="text"
                          value={ln.serialNo}
                          placeholder="Quét/nhập Serial hoặc IMEI"
                          onChange={(e) =>
                            setShipForm((f) => ({
                              ...f,
                              lines: f.lines.map((item, i) => (i === idx ? { ...item, serialNo: e.target.value } : item)),
                            }))
                          }
                        />
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.6rem' }}>
              <button type="button" className="btn-outline" onClick={() => setShipModalOpen(false)}>Đóng</button>
              <button type="submit" className="btn-primary" disabled={busyAction === 'ship' || shipForm.lines.length === 0}>
                {busyAction === 'ship' ? 'Đang xuất kho...' : 'Xuất kho & Tạo vận đơn'}
              </button>
            </div>
          </form>
        </div>
      )}

      {/* MODAL 4: TỪ CHỐI / HỦY ĐƠN */}
      {cancelModalOpen && (
        <div role="dialog" aria-modal="true" style={{ position: 'fixed', inset: 0, zIndex: 1100, background: 'rgba(15, 23, 42, 0.55)', display: 'flex', alignItems: 'center', justifyContent: 'center', padding: '1rem' }}>
          <form onSubmit={submitCancelOrder} className="card" style={{ width: '100%', maxWidth: 460, display: 'grid', gap: '1rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <h3 style={{ margin: 0 }}>Hủy đơn hàng {selOrderNo}</h3>
              <button type="button" className="btn-icon-sm" onClick={() => setCancelModalOpen(false)}><X size={16} /></button>
            </div>
            <div className="input-field">
              <label>Lý do từ chối / hủy đơn *</label>
              <input
                value={cancelReason}
                onChange={(e) => setCancelReason(e.target.value)}
                placeholder="VD: Khách đổi ý sau khi tư vấn / Sai thông tin liên hệ"
                required
              />
            </div>
            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.6rem' }}>
              <button type="button" className="btn-outline" onClick={() => setCancelModalOpen(false)}>Đóng</button>
              <button type="submit" className="btn-primary" disabled={busyAction === 'cancel'}>
                {busyAction === 'cancel' ? 'Đang hủy...' : 'Xác nhận hủy đơn'}
              </button>
            </div>
          </form>
        </div>
      )}

      {/* MODAL 5: XUẤT HÓA ĐƠN ĐIỆN TỬ GTGT CHUẨN NĐ 123 / TT 78 (U1) */}
      {invoiceModalOpen && (
        <div role="dialog" aria-modal="true" aria-label="Xuất Hóa đơn GTGT" style={{ position: 'fixed', inset: 0, zIndex: 1100, background: 'rgba(15, 23, 42, 0.55)', display: 'flex', alignItems: 'center', justifyContent: 'center', padding: '1rem' }}>
          <form onSubmit={(e) => submitIssueInvoice(e, false)} className="card" style={{ width: '100%', maxWidth: 520, display: 'grid', gap: '0.95rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <h3 style={{ margin: 0 }}>Xuất Hóa đơn GTGT (NĐ 123 / TT 78) — {selOrderNo}</h3>
              <button type="button" className="btn-icon-sm" onClick={() => setInvoiceModalOpen(false)}><X size={16} /></button>
            </div>
            <div className="input-group-grid">
              <div className="input-field">
                <label>Mã số thuế người mua</label>
                <input
                  value={invoiceForm.buyerTaxCode}
                  onChange={(e) => setInvoiceForm((f) => ({ ...f, buyerTaxCode: e.target.value }))}
                  placeholder="VD: 0312345678 (bỏ trống nếu cá nhân)"
                />
              </div>
              <div className="input-field">
                <label>Email nhận HĐĐT</label>
                <input
                  type="email"
                  value={invoiceForm.buyerEmail}
                  onChange={(e) => setInvoiceForm((f) => ({ ...f, buyerEmail: e.target.value }))}
                  placeholder="ketoan@congty.vn"
                />
              </div>
            </div>
            <div className="input-field">
              <label>Tên công ty / Người mua</label>
              <input
                value={invoiceForm.buyerCompanyName}
                onChange={(e) => setInvoiceForm((f) => ({ ...f, buyerCompanyName: e.target.value }))}
                placeholder="Công ty TNHH ... hoặc Họ tên người mua"
              />
            </div>
            <div className="input-field">
              <label>Địa chỉ xuất hóa đơn</label>
              <input
                value={invoiceForm.buyerAddress}
                onChange={(e) => setInvoiceForm((f) => ({ ...f, buyerAddress: e.target.value }))}
                placeholder="Địa chỉ đăng ký kinh doanh / Địa chỉ khách hàng"
              />
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between', gap: '0.6rem', flexWrap: 'wrap' }}>
              <button
                type="button"
                className="btn-outline"
                disabled={busyAction === 'invoice'}
                onClick={() => submitIssueInvoice(null, true)}
              >
                Xuất hóa đơn cá nhân (không MST)
              </button>
              <div style={{ display: 'flex', gap: '0.5rem' }}>
                <button type="button" className="btn-outline" onClick={() => setInvoiceModalOpen(false)}>Đóng</button>
                <button type="submit" className="btn-primary" disabled={busyAction === 'invoice'}>
                  {busyAction === 'invoice' ? 'Đang phát hành...' : 'Phát hành Hóa đơn GTGT'}
                </button>
              </div>
            </div>
          </form>
        </div>
      )}

      {/* MODAL IN HÓA ĐƠN / PHIẾU BẢO HÀNH ĐÚNG NGÀNH (V9 ReceiptPrintModal) */}
      <ReceiptPrintModal
        isOpen={Boolean(receiptData)}
        onClose={() => setReceiptData(null)}
        receiptData={receiptData}
        industryCode={activeOrg?.primaryIndustryCode || ''}
      />
    </div>
  );
}

export default OrderList;
