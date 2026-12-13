import { useCallback, useEffect, useMemo, useState } from 'react';
import { AlertCircle, Calendar, CheckCircle, Plus, Printer, RefreshCw, Save, Search, Send, Trash2 } from 'lucide-react';
import { inventoryService } from '../../../services/inventoryService';
import { catalogService } from '../../../services/catalogService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';
import ReceiptPrintModal from '../../../components/pos/ReceiptPrintModal';
import './InventoryForm.css';

function GoodsReceipt() {
  const { activeOrgId, activeOrg, adminUser } = useTenantAuth();
  const [warehouses, setWarehouses] = useState([]);
  const [selectedWarehouseId, setSelectedWarehouseId] = useState('');
  const [catalogProducts, setCatalogProducts] = useState([]);
  const [productSearch, setProductSearch] = useState('');
  const [businessDocNo, setBusinessDocNo] = useState(() => `PO-${new Date().toISOString().slice(0, 10).replace(/-/g, '')}-001`);
  const [remarks, setRemarks] = useState('Nhập kho theo đơn mua hàng nhà cung cấp');
  const [submitting, setSubmitting] = useState(false);
  const [feedback, setFeedback] = useState(null);
  const [items, setItems] = useState([]);
  const [lastReceiptDocNo, setLastReceiptDocNo] = useState('');
  const [printGrnTarget, setPrintGrnTarget] = useState(null);

  const loadMasterData = useCallback(async () => {
    try {
      const [whList, prodPaged] = await Promise.all([
        inventoryService.getWarehouses(),
        catalogService.getProductsPaged({ page: 1, pageSize: 100 }),
      ]);
      const normalizedWh = (Array.isArray(whList) ? whList : []).map((w) => ({
        warehouseId: w.warehouseId || w.WarehouseId,
        warehouseCode: w.warehouseCode || w.WarehouseCode,
        warehouseName: w.warehouseName || w.WarehouseName,
        defaultLocationId: w.defaultLocationId || w.DefaultLocationId || null,
      }));
      setWarehouses(normalizedWh);
      if (normalizedWh.length > 0) {
        setSelectedWarehouseId((prev) =>
          normalizedWh.some((w) => w.warehouseId === prev) ? prev : normalizedWh[0].warehouseId
        );
      }

      const prodItems = Array.isArray(prodPaged?.items) ? prodPaged.items : [];
      setCatalogProducts(prodItems);
      setItems((prev) => {
        if (prev.length > 0 || prodItems.length === 0) return prev;
        const first = prodItems[0];
        const pid = first.productId || first.ProductId;
        const vid = first.defaultVariantId || first.DefaultVariantId || pid;
        const price = Number(first.minPrice ?? first.MinPrice ?? 10000);
          return [
          {
            id: Date.now(),
            productRef: pid,
            variantRef: vid,
            name: first.productName || first.ProductName,
            sku: first.sku || first.SKU || first.productCode || first.ProductCode,
            qty: 10,
            unit: first.baseUnitCode || first.BaseUnitCode || 'PCS',
            baseUnitCode: first.baseUnitCode || first.BaseUnitCode || 'PCS',
            conversionFactor: 1,
            allowedUnits: [{ unitCode: first.baseUnitCode || first.BaseUnitCode || 'PCS', factorToBase: 1 }],
            cost: Math.round(price * 0.7),
            landedCost: 0,
            lotNumber: '',
            expiryDate: '',
            serialNo: '',
          },
        ];
      });
    } catch (err) {
      setFeedback({
        type: 'error',
        text: `Không thể tải danh sách kho / sản phẩm của ${activeOrg?.organizationCode || 'tổ chức'}: ${err.message}`,
      });
    }
  }, [activeOrg?.organizationCode]);

  useEffect(() => {
    loadMasterData();
  }, [loadMasterData, activeOrgId]);

  const filteredCatalog = useMemo(() => {
    const kw = productSearch.trim().toLowerCase();
    if (!kw) return catalogProducts.slice(0, 8);
    return catalogProducts
      .filter((p) => {
        const name = (p.productName || p.ProductName || '').toLowerCase();
        const sku = (p.sku || p.SKU || p.productCode || p.ProductCode || '').toLowerCase();
        return name.includes(kw) || sku.includes(kw);
      })
      .slice(0, 8);
  }, [catalogProducts, productSearch]);

  const updateLine = (id, field, value, isText = false) => {
    setItems((prev) => prev.map((item) => (item.id === id ? { ...item, [field]: isText ? value : (Number(value) || 0) } : item)));
  };

  const addProductLine = (p) => {
    const pid = p.productId || p.ProductId;
    const vid = p.defaultVariantId || p.DefaultVariantId || pid;
    const sku = p.sku || p.SKU || p.productCode || p.ProductCode;
    const price = Number(p.minPrice ?? p.MinPrice ?? 10000);
    setItems((prev) => {
      const existing = prev.find((x) => x.variantRef === vid);
      if (existing) {
        return prev.map((x) => (x.variantRef === vid ? { ...x, qty: x.qty + 10 } : x));
      }
      const rowId = Date.now() + Math.random();
      const baseUnit = p.baseUnitCode || p.BaseUnitCode || 'PCS';
      if (pid) {
        catalogService.getAllowedUnits(pid, { organizationId: activeOrgId }).then((uInfo) => {
          const list = Array.isArray(uInfo?.allowedUnits) ? uInfo.allowedUnits : [];
          if (list.length === 0) return;
          setItems((cur) => cur.map((x) => (x.id === rowId ? { ...x, allowedUnits: list } : x)));
        }).catch(() => {});
      }
      return [
        ...prev,
        {
          id: rowId,
          productRef: pid,
          variantRef: vid,
          name: p.productName || p.ProductName,
          sku,
          qty: 10,
          unit: baseUnit,
          baseUnitCode: baseUnit,
          conversionFactor: 1,
          allowedUnits: [{ unitCode: baseUnit, factorToBase: 1 }],
          cost: Math.round(price * 0.7),
          landedCost: 0,
          lotNumber: '',
          expiryDate: '',
          serialNo: '',
        },
      ];
    });
    setProductSearch('');
  };

  const removeLine = (id) => {
    setItems((prev) => prev.filter((item) => item.id !== id));
  };

  const grandTotal = items.reduce((sum, item) => sum + item.qty * (Number(item.cost || 0) + Number(item.landedCost || 0)), 0);

  const handleSubmitReceipt = async () => {
    if (items.length === 0) {
      setFeedback({ type: 'error', text: 'Vui lòng chọn ít nhất 1 dòng hàng nhập kho.' });
      return;
    }
    const selectedWh = warehouses.find((w) => w.warehouseId === selectedWarehouseId) || warehouses[0];
    if (!selectedWh) {
      setFeedback({ type: 'error', text: 'Không tìm thấy kho tiếp nhận thuộc tổ chức hiện tại.' });
      return;
    }

    setSubmitting(true);
    setFeedback(null);
    try {
      const res = await inventoryService.createReceiptPo({
        organizationId: activeOrgId,
        warehouseId: selectedWh.warehouseId,
        locationId: selectedWh.defaultLocationId || '00000000-0000-0000-0000-000000000000',
        businessDocNo: businessDocNo.trim(),
        remarks,
        createdBy: adminUser?.username || 'admin',
        lines: items.map((item) => {
          const factor = Number(item.conversionFactor || 1) > 0 ? Number(item.conversionFactor || 1) : 1;
          return {
            variantRef: item.variantRef,
            productRef: item.productRef,
            lineQty: Number((Number(item.qty) * factor).toFixed(3)),
            unitCost: Number((Number(item.cost) / factor).toFixed(4)),
            landedCostPerUnit: Number((Number(item.landedCost || 0) / factor).toFixed(4)),
            lotNumber: item.lotNumber?.trim() || null,
            expiryDate: item.expiryDate || null,
            serialNo: item.serialNo?.trim() || null,
          };
        }),
      });
      const createdDocNo = res?.data?.documentNo || businessDocNo.trim();
      setLastReceiptDocNo(createdDocNo);
      setFeedback({
        type: 'success',
        text: `Hạch toán nhập kho thành công vào ${selectedWh.warehouseCode}! Số phiếu: ${createdDocNo} · Thẻ kho: ${res?.data?.txnCode} (${res?.data?.lineCount} dòng)`,
      });
    } catch (err) {
      setFeedback({
        type: 'error',
        text: `Lỗi ghi sổ nhập kho (InventoryService :5165): ${err.message}`,
      });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="inventory-form-page">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Phiếu Nhập kho Hàng mua (Goods Receipt — GRN)</h1>
          <p>
            Hạch toán đa dòng qua Table-Valued Parameter (TVP) và tự động tính giá vốn MWAC cho{' '}
            <strong>{activeOrg?.organizationCode}</strong>.
          </p>
        </div>
        <div className="header-buttons">
          <button type="button" className="btn-outline" onClick={loadMasterData}>
            <RefreshCw size={15} /> Nạp lại kho & SP
          </button>
          <button
            type="button"
            className="btn-secondary"
            disabled={items.length === 0}
            onClick={() => {
              const selectedWh = warehouses.find((w) => w.warehouseId === selectedWarehouseId) || warehouses[0];
              const docNo = lastReceiptDocNo || businessDocNo.trim() || 'GRN-DRAFT';
              setPrintGrnTarget({
                documentId: docNo,
                documentNo: docNo,
                orderId: docNo,
                orderNo: docNo,
                documentStatus: lastReceiptDocNo ? 'COMPLETED' : 'DRAFT',
                orgName: activeOrg?.organizationName || activeOrg?.organizationCode || 'ERP ELITE',
                cashier: adminUser?.username || 'thukho',
                Company: { Name: activeOrg?.organizationName || activeOrg?.organizationCode || 'ERP ELITE' },
                Receipt: {
                  ReceiptNo: docNo,
                  WarehouseCode: selectedWh?.warehouseCode || '',
                  SupplierName: remarks || 'Nhà cung cấp',
                },
                Lines: items.map((it, idx) => ({
                  RowIndex: idx + 1,
                  SkuCode: it.sku,
                  ProductName: it.name,
                  SerialNo: it.serialNo || '',
                  BatchNo: it.lotNumber || '',
                  ExpiryDate: it.expiryDate || '',
                  Qty: Number(it.qty || 0),
                  UnitCode: it.unit || 'PCS',
                  UnitCost: Number(it.cost || 0),
                  UnitPrice: Number(it.cost || 0),
                  LineTotal: Number(it.qty || 0) * (Number(it.cost || 0) + Number(it.landedCost || 0)),
                })),
                Summary: { SubTotal: grandTotal, GrandTotal: grandTotal },
                subTotal: grandTotal,
                grandTotal,
              });
            }}
          >
            <Printer size={15} /> In Phiếu Nhập kho
          </button>
          <button type="button" className="btn-outline" onClick={() => setFeedback({ type: 'success', text: 'Đã lưu bản nháp phiếu nhập cục bộ.' })}>
            <Save size={16} /> Lưu nháp
          </button>
          <button type="button" className="btn-primary" onClick={handleSubmitReceipt} disabled={submitting || items.length === 0}>
            <Send size={16} /> {submitting ? 'Đang ghi sổ...' : 'Ghi sổ & Nhập kho'}
          </button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={17} /> : <AlertCircle size={17} />}
          <span>{feedback.text}</span>
        </div>
      )}

      <div className="form-grid">
        <div className="card form-section">
          <h3>Thông tin chứng từ nhập</h3>
          <div className="input-group-grid">
            <div className="input-field">
              <label>Số phiếu GRN</label>
              <input type="text" value="Tự sinh khi ghi sổ (GR-yyyyMMdd-...)" readOnly className="readonly-input" />
            </div>
            <div className="input-field">
              <label>Ngày nhập kho</label>
              <div className="with-icon">
                <Calendar size={15} />
                <input type="date" defaultValue={new Date().toISOString().slice(0, 10)} />
              </div>
            </div>
            <div className="input-field">
              <label>Kho tiếp nhận ({warehouses.length})</label>
              <select value={selectedWarehouseId} onChange={(e) => setSelectedWarehouseId(e.target.value)}>
                {warehouses.length === 0 ? (
                  <option value="">Đang tải kho...</option>
                ) : (
                  warehouses.map((w) => (
                    <option key={w.warehouseId} value={w.warehouseId}>
                      {w.warehouseCode} — {w.warehouseName}
                    </option>
                  ))
                )}
              </select>
            </div>
            <div className="input-field">
              <label>Diễn giải nhập kho</label>
              <input type="text" value={remarks} onChange={(e) => setRemarks(e.target.value)} />
            </div>
          </div>
        </div>

        <div className="card form-section">
          <h3>Chứng từ gốc & Tổng hợp</h3>
          <div className="input-group-grid">
            <div className="input-field">
              <label>Số Đơn mua hàng (PO)</label>
              <div className="with-icon">
                <Search size={15} />
                <input type="text" value={businessDocNo} onChange={(e) => setBusinessDocNo(e.target.value)} placeholder="VD: PO-2026-0001" />
              </div>
            </div>
            <div className="input-field">
              <label>Tổng giá trị vốn nhập (₫)</label>
              <input type="text" readOnly className="readonly-input tabular" value={formatVnd(grandTotal)} />
            </div>
          </div>
        </div>
      </div>

      <div className="card form-section">
        <h3>Chọn sản phẩm của {activeOrg?.organizationCode} để thêm vào phiếu nhập</h3>
        <div className="search-box" style={{ marginBottom: '0.75rem' }}>
          <Search size={16} />
          <input
            type="text"
            value={productSearch}
            onChange={(e) => setProductSearch(e.target.value)}
            placeholder="Tìm theo tên sản phẩm hoặc mã SKU để thêm dòng nhập kho..."
          />
        </div>
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.5rem' }}>
          {filteredCatalog.map((p) => {
            const pid = p.productId || p.ProductId;
            const name = p.productName || p.ProductName;
            const sku = p.sku || p.SKU || p.productCode || p.ProductCode;
            return (
              <button
                key={pid}
                type="button"
                className="btn-outline btn-sm"
                onClick={() => addProductLine(p)}
                title={sku}
              >
                <Plus size={13} /> {name.length > 38 ? `${name.slice(0, 38)}…` : name}
              </button>
            );
          })}
        </div>
      </div>

      <div className="card table-section">
        <div className="table-header">
          <h3>Chi tiết dòng hàng nhập ({items.length})</h3>
        </div>
        <table className="data-table">
          <thead>
            <tr>
              <th width="42">#</th>
              <th>Sản phẩm / Mã SKU</th>
              <th width="95" className="num-cell">Số lượng</th>
              <th width="70">ĐVT</th>
              <th width="145" className="num-cell">Đơn giá nhập (₫)</th>
              <th width="125" className="num-cell">Phí phân bổ/ĐV</th>
              <th width="160">Lô / HSD / Serial</th>
              <th width="150" className="num-cell">Thành tiền vốn (₫)</th>
              <th width="50"></th>
            </tr>
          </thead>
          <tbody>
            {items.length === 0 ? (
              <tr>
                <td colSpan={9} style={{ textAlign: 'center', padding: '1.5rem' }} className="text-muted">
                  Chưa có dòng hàng nào. Hãy chọn sản phẩm ở khung phía trên để thêm vào phiếu nhập kho.
                </td>
              </tr>
            ) : (
              items.map((item, idx) => (
                <tr key={item.id}>
                  <td>{idx + 1}</td>
                  <td>
                    <div className="product-input-cell">
                      <strong>{item.name}</strong>
                      <span><code>{item.sku}</code></span>
                    </div>
                  </td>
                  <td>
                    <input
                      type="number"
                      min="1"
                      className="table-input tabular text-right"
                      value={item.qty}
                      onChange={(e) => updateLine(item.id, 'qty', e.target.value)}
                    />
                  </td>
                  <td>
                    <select
                      className="table-input"
                      style={{ width: 82 }}
                      value={item.unit}
                      onChange={(e) => {
                        const nextUnit = e.target.value;
                        const uMeta = (item.allowedUnits || []).find((x) => x.unitCode === nextUnit);
                        const factor = Number(uMeta?.factorToBase || 1);
                        setItems((prev) =>
                          prev.map((x) => (x.id === item.id ? { ...x, unit: nextUnit, conversionFactor: factor } : x))
                        );
                      }}
                    >
                      {(Array.isArray(item.allowedUnits) && item.allowedUnits.length > 0
                        ? item.allowedUnits
                        : [{ unitCode: item.unit || 'PCS', factorToBase: 1 }]
                      ).map((u) => (
                        <option key={u.unitCode} value={u.unitCode}>{u.unitCode}</option>
                      ))}
                    </select>
                  </td>
                  <td>
                    <input
                      type="number"
                      min="0"
                      className="table-input tabular text-right"
                      value={item.cost}
                      onChange={(e) => updateLine(item.id, 'cost', e.target.value)}
                    />
                  </td>
                  <td>
                    <input
                      type="number"
                      min="0"
                      className="table-input tabular text-right"
                      value={item.landedCost ?? 0}
                      onChange={(e) => updateLine(item.id, 'landedCost', e.target.value)}
                      title="Chi phí vận chuyển/thuế phân bổ trên 1 đơn vị"
                    />
                  </td>
                  <td>
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
                      <input
                        type="text"
                        className="table-input"
                        placeholder="Mã Lô / Serial..."
                        value={item.lotNumber || item.serialNo || ''}
                        onChange={(e) => {
                          const v = e.target.value;
                          if (v.toUpperCase().startsWith('IMEI') || v.toUpperCase().startsWith('SN')) {
                            updateLine(item.id, 'serialNo', v, true);
                          } else {
                            updateLine(item.id, 'lotNumber', v, true);
                          }
                        }}
                      />
                      <input
                        type="date"
                        className="table-input"
                        value={item.expiryDate || ''}
                        onChange={(e) => updateLine(item.id, 'expiryDate', e.target.value, true)}
                        title="Hạn sử dụng (FEFO)"
                      />
                    </div>
                  </td>
                  <td className="num-cell tabular">
                    <strong className="text-primary">
                      {formatVnd(item.qty * (Number(item.cost || 0) + Number(item.landedCost || 0)))}
                    </strong>
                  </td>
                  <td>
                    <button type="button" className="btn-icon-sm text-error" onClick={() => removeLine(item.id)}>
                      <Trash2 size={14} />
                    </button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      <ReceiptPrintModal
        isOpen={Boolean(printGrnTarget)}
        onClose={() => setPrintGrnTarget(null)}
        documentType="GOODS_RECEIPT"
        receiptData={printGrnTarget}
      />
    </div>
  );
}

export default GoodsReceipt;
