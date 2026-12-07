import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertCircle,
  ArrowRightLeft,
  CheckCircle,
  Cpu,
  Edit3,
  Image as ImageIcon,
  Layers,
  LayoutTemplate,
  MapPin,
  Package,
  Plus,
  RefreshCw,
  Search,
  ShieldCheck,
  Trash2,
  X,
} from 'lucide-react';
import { catalogService } from '../../../services/catalogService';
import { inventoryService } from '../../../services/inventoryService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';
import { formatVnd } from '../../../data/multiIndustrySeed';
import {
  TRACKING_TYPE_LABELS,
  WARRANTY_TYPE_LABELS,
  getIndustryMasterConfig,
  parseJsonSafe,
  validateMasterCode,
} from '../../../utils/masterDataIndustryConfig';
import {
  createEmptyRichProfile,
  parseProductSpecificationsEnvelope,
  serializeProductSpecificationsEnvelope,
} from '../../../utils/productRichProfile';
import RichProductContentEditor from '../components/RichProductContentEditor';

function ProductManagement() {
  const { activeOrg, activeOrgId } = useTenantAuth();
  const indCfg = useMemo(() => getIndustryMasterConfig(activeOrg?.primaryIndustryCode), [activeOrg?.primaryIndustryCode]);

  const orgIndustries = useMemo(
    () => [
      { code: 'ALL', label: `Tất cả (${(activeOrg?.industries || []).length} ngành)` },
      ...(activeOrg?.industries || []).map((i) => ({ code: i.industryCode, label: i.industryName })),
    ],
    [activeOrg]
  );

  const [products, setProducts] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [categories, setCategories] = useState([]);
  const [brands, setBrands] = useState([]);
  const [units, setUnits] = useState([]);
  const [loading, setLoading] = useState(true);
  const [apiMode, setApiMode] = useState('checking');
  const [search, setSearch] = useState('');
  const [selectedIndustry, setSelectedIndustry] = useState('ALL');
  const [selectedCategoryId, setSelectedCategoryId] = useState('');
  const [trackingFilter, setTrackingFilter] = useState('');
  const [lifecycleFilter, setLifecycleFilter] = useState('');
  const [visibilityFilter, setVisibilityFilter] = useState('');
  const [manualCodeMode, setManualCodeMode] = useState(false);
  const [feedback, setFeedback] = useState(null);

  const [showForm, setShowForm] = useState(false);
  const [formTab, setFormTab] = useState('basic'); // basic | specs | media | location | warranty
  const [saving, setSaving] = useState(false);
  const [storageLocations, setStorageLocations] = useState([]);
  const [productBinRows, setProductBinRows] = useState([]);
  const [detailBinRows, setDetailBinRows] = useState([]);
  const [form, setForm] = useState({
    productId: null,
    productCode: '',
    productName: '',
    categoryId: '',
    brandId: '',
    baseUnitId: '',
    inventoryTrackingType: 'STANDARD',
    sku: '',
    barcode: '',
    manufacturerPartNo: '',
    defaultPrice: 0,
    warrantyMonths: 12,
    warrantyType: 'MANUFACTURER',
    reorderPoint: 5,
    description: '',
    isActive: true,
    lifecycleStatus: 'ACTIVE',
    storefrontVisibility: 'PUBLISHED',
    statusReason: '',
    specs: {},
    customSpecs: [],
    richProfile: createEmptyRichProfile(),
    convFromUnitId: '',
    convMultiplyValue: '',
    convNotes: '',
  });

  const [detailData, setDetailData] = useState(null);
  const [convForm, setConvForm] = useState({ fromUnitCode: '', toUnitCode: '', qty: 1 });
  const [convResult, setConvResult] = useState(null);

  const effectiveIndustry = useMemo(() => {
    if (selectedIndustry === 'ALL') return 'ALL';
    const valid = (activeOrg?.industries || []).some((x) => x.industryCode === selectedIndustry);
    return valid ? selectedIndustry : 'ALL';
  }, [activeOrg, selectedIndustry]);

  const activeIndustryFilter = useMemo(() => {
    if (effectiveIndustry !== 'ALL') return effectiveIndustry;
    if (activeOrg?.primaryIndustryCode) return activeOrg.primaryIndustryCode;
    if ((activeOrg?.industries || []).length === 1) return activeOrg.industries[0].industryCode;
    return undefined;
  }, [effectiveIndustry, activeOrg]);

  const loadData = useCallback(async () => {
    setLoading(true);
    try {
      const [paged, cats, brs, uns] = await Promise.all([
        catalogService.getProductsPaged({
          search: search.trim() || undefined,
          categoryId: selectedCategoryId || undefined,
          industryCode: effectiveIndustry !== 'ALL' ? effectiveIndustry : undefined,
          inventoryTrackingType: trackingFilter || undefined,
          lifecycleStatus: lifecycleFilter || undefined,
          storefrontVisibility: visibilityFilter || undefined,
          isActive: lifecycleFilter === 'DISCONTINUED' ? false : lifecycleFilter ? undefined : undefined,
          page,
          pageSize,
        }),
        catalogService.getCategories(),
        catalogService.getBrands({ industryCode: activeIndustryFilter }),
        catalogService.getUnits({ industryCode: activeIndustryFilter }),
      ]);
      const items = Array.isArray(paged?.items) ? paged.items : [];
      setProducts(items);
      setTotalCount(Number(paged?.totalCount ?? items.length));

      const filteredCats = Array.isArray(cats)
        ? (activeIndustryFilter
            ? cats.filter((c) => (!c.industryCode && !c.IndustryCode ? true : (c.industryCode || c.IndustryCode) === activeIndustryFilter))
            : cats)
        : [];
      const nextCats = filteredCats.length > 0 ? filteredCats : (Array.isArray(cats) ? cats : []);
      setCategories(nextCats);
      setBrands(Array.isArray(brs) ? brs : []);
      setUnits(Array.isArray(uns) ? uns : []);
      setApiMode('live');

      // Nạp sơ đồ vị trí kệ kho (không chặn load sản phẩm nếu InventoryService chưa bật)
      inventoryService
        .getStorageLocations('', false)
        .then((locs) => setStorageLocations(Array.isArray(locs) ? locs : []))
        .catch(() => setStorageLocations([]));
    } catch {
      setProducts([]);
      setTotalCount(0);
      setApiMode('error');
    } finally {
      setLoading(false);
    }
  }, [search, selectedCategoryId, effectiveIndustry, activeIndustryFilter, trackingFilter, lifecycleFilter, visibilityFilter, page, pageSize]);

  useEffect(() => {
    const t = setTimeout(() => {
      loadData();
    }, 180);
    return () => clearTimeout(t);
  }, [loadData, activeOrgId]);

  const selectedCategoryObj = useMemo(
    () => categories.find((c) => (c.categoryId || c.CategoryId) === form.categoryId) || null,
    [categories, form.categoryId]
  );

  // Tự động lấy danh sách trường thông số kỹ thuật từ Danh mục ngành (hoặc mặc định theo ngành)
  const activeAttributeFields = useMemo(() => {
    const catSchema = parseJsonSafe(selectedCategoryObj?.attributeSchemaJson || selectedCategoryObj?.AttributeSchemaJson, null);
    if (Array.isArray(catSchema) && catSchema.length > 0) return catSchema;
    return indCfg.product.defaultAttributes || [];
  }, [selectedCategoryObj, indCfg.product.defaultAttributes]);

  const openCreateForm = () => {
    setProductBinRows([]);
    setManualCodeMode(false);
    setForm({
      productId: null,
      productCode: '',
      productName: '',
      categoryId: selectedCategoryId || categories[0]?.categoryId || categories[0]?.CategoryId || '',
      brandId: brands[0]?.brandId || brands[0]?.BrandId || '',
      baseUnitId: units[0]?.unitId || units[0]?.UnitId || '',
      inventoryTrackingType: indCfg.product.defaultTrackingType || 'STANDARD',
      sku: '',
      barcode: '',
      manufacturerPartNo: '',
      defaultPrice: 0,
      warrantyMonths: indCfg.product.defaultWarrantyMonths ?? 12,
      warrantyType: indCfg.product.defaultWarrantyType || 'MANUFACTURER',
      reorderPoint: 5,
      description: '',
      isActive: true,
      lifecycleStatus: 'ACTIVE',
      storefrontVisibility: 'PUBLISHED',
      statusReason: '',
      specs: {},
      customSpecs: [],
      richProfile: createEmptyRichProfile(),
      convFromUnitId: '',
      convMultiplyValue: '',
      convNotes: '',
    });
    setFormTab('basic');
    setShowForm(true);
    setFeedback(null);
  };

  const openEditForm = async (prd) => {
    const pid = prd.productId || prd.ProductId;
    const { flatSpecs, richProfile } = parseProductSpecificationsEnvelope(prd.specificationsJson || prd.SpecificationsJson);
    const catObj = categories.find((c) => (c.categoryId || c.CategoryId) === (prd.categoryId || prd.CategoryId));
    const catSchema = parseJsonSafe(catObj?.attributeSchemaJson || catObj?.AttributeSchemaJson, null);
    const schemaFields = (Array.isArray(catSchema) && catSchema.length > 0) ? catSchema : (indCfg.product.defaultAttributes || []);
    const knownKeys = new Set(schemaFields.map((f) => f.key));
    const customSpecs = Object.entries(flatSpecs)
      .filter(([k]) => !knownKeys.has(k))
      .map(([key, value]) => ({ key, value: String(value ?? '') }));

    // Nếu chưa có ảnh trong richProfile, tự thêm ảnh đại diện đang có
    const primaryUrl = prd.primaryImageUrl || prd.PrimaryImageUrl;
    const hydratedRich =
      richProfile.galleryImages.length === 0 && primaryUrl
        ? {
            ...richProfile,
            galleryImages: [{ url: primaryUrl, caption: 'Ảnh đại diện hiện tại', tag: 'PRIMARY', isPrimary: true }],
          }
        : richProfile;

    setManualCodeMode(true);
    setForm({
      productId: pid,
      productCode: prd.productCode || prd.ProductCode || '',
      productName: prd.productName || prd.ProductName || '',
      categoryId: prd.categoryId || prd.CategoryId || '',
      brandId: prd.brandId || prd.BrandId || '',
      baseUnitId: prd.baseUnitId || prd.BaseUnitId || '',
      inventoryTrackingType: prd.inventoryTrackingType || prd.InventoryTrackingType || indCfg.product.defaultTrackingType || 'STANDARD',
      sku: prd.sku || prd.SKU || '',
      barcode: prd.barcode || prd.Barcode || '',
      manufacturerPartNo: prd.manufacturerPartNo || prd.ManufacturerPartNo || '',
      defaultPrice: Number(prd.minPrice ?? prd.MinPrice ?? 0),
      warrantyMonths: Number(prd.warrantyMonths ?? prd.WarrantyMonths ?? indCfg.product.defaultWarrantyMonths ?? 0),
      warrantyType: prd.warrantyType || prd.WarrantyType || indCfg.product.defaultWarrantyType || 'MANUFACTURER',
      reorderPoint: Number(prd.reorderPoint ?? prd.ReorderPoint ?? 5),
      description: prd.description || prd.Description || '',
      isActive: prd.isActive ?? prd.IsActive ?? true,
      lifecycleStatus: prd.lifecycleStatus || prd.LifecycleStatus || ((prd.isActive ?? prd.IsActive ?? true) ? 'ACTIVE' : 'DISCONTINUED'),
      storefrontVisibility: prd.storefrontVisibility || prd.StorefrontVisibility || 'PUBLISHED',
      statusReason: prd.statusReason || prd.StatusReason || '',
      specs: flatSpecs,
      customSpecs,
      richProfile: hydratedRich,
      convFromUnitId: '',
      convMultiplyValue: '',
      convNotes: '',
    });
    setFormTab('basic');
    setShowForm(true);
    setFeedback(null);

    // Tải vị trí kho thực tế & danh sách ảnh từ cat.ProductImages cho sản phẩm đang sửa
    if (pid) {
      inventoryService
        .getProductWarehouseLocations(pid)
        .then((rows) => setProductBinRows(Array.isArray(rows) ? rows : []))
        .catch(() => setProductBinRows([]));

      catalogService
        .getProductImages(pid)
        .then((imgs) => {
          if (Array.isArray(imgs) && imgs.length > 0 && richProfile.galleryImages.length === 0) {
            setForm((prev) =>
              prev.productId !== pid
                ? prev
                : {
                    ...prev,
                    richProfile: {
                      ...prev.richProfile,
                      galleryImages: imgs.map((im, idx) => ({
                        imageId: im.productImageId || im.ProductImageId,
                        url: im.imageUrl || im.ImageUrl,
                        caption: idx === 0 ? 'Ảnh đại diện' : `Góc chụp ${idx + 1}`,
                        tag: idx === 0 ? 'PRIMARY' : 'ANGLE',
                        isPrimary: idx === 0,
                      })),
                    },
                  }
            );
          }
        })
        .catch(() => {});
    }
  };

  const handleSaveProduct = async (e) => {
    e.preventDefault();
    setFeedback(null);

    if (!form.productId && manualCodeMode) {
      const codeErr = validateMasterCode(form.productCode, 'Mã sản phẩm');
      if (codeErr) {
        setFormTab('basic');
        return setFeedback({ type: 'error', text: codeErr });
      }
    }
    if (!form.productName.trim() || !form.categoryId) {
      setFormTab('basic');
      return setFeedback({ type: 'error', text: 'Vui lòng nhập đầy đủ Tên sản phẩm và Danh mục ngành.' });
    }
    if (Number(form.warrantyMonths) < 0 || Number(form.reorderPoint) < 0 || Number(form.defaultPrice) < 0) {
      setFormTab('warranty');
      return setFeedback({ type: 'error', text: 'Giá bán, thời hạn bảo hành và mức tồn kho tối thiểu không được âm.' });
    }

    // Gom thông số kỹ thuật cấu trúc + mở rộng + Hồ sơ chi tiết v2 (_richProfile)
    const mergedSpecs = {};
    activeAttributeFields.forEach((f) => {
      const v = String(form.specs?.[f.key] ?? '').trim();
      if (v) mergedSpecs[f.key] = v;
    });
    (form.customSpecs || []).forEach((cs) => {
      const k = String(cs.key || '').trim();
      const v = String(cs.value || '').trim();
      if (k && v) mergedSpecs[k] = v;
    });
    const specificationsJson = serializeProductSpecificationsEnvelope(mergedSpecs, form.richProfile);

    setSaving(true);
    try {
      let savedProductId = form.productId;
      let generatedCode = form.productCode.trim().toUpperCase();
      const common = {
        productName: form.productName.trim(),
        categoryId: form.categoryId,
        brandId: form.brandId || null,
        baseUnitId: form.baseUnitId || null,
        sku: form.sku.trim() || (manualCodeMode || form.productId ? form.productCode.trim().toUpperCase() : null),
        barcode: form.barcode.trim() || null,
        manufacturerPartNo: form.manufacturerPartNo.trim() || null,
        inventoryTrackingType: form.inventoryTrackingType || 'STANDARD',
        warrantyMonths: Math.max(0, Number(form.warrantyMonths) || 0),
        warrantyType: form.warrantyType || 'MANUFACTURER',
        reorderPoint: Math.max(0, Number(form.reorderPoint) || 0),
        specificationsJson,
        description: form.description.trim() || null,
        lifecycleStatus: form.lifecycleStatus || 'ACTIVE',
        storefrontVisibility: form.storefrontVisibility || 'PUBLISHED',
        statusReason: form.statusReason?.trim() || null,
      };

      if (form.productId) {
        await catalogService.updateProduct(form.productId, {
          ...common,
          isActive: form.lifecycleStatus !== 'DISCONTINUED',
          isSellable: form.lifecycleStatus === 'ACTIVE',
          isPurchasable: form.lifecycleStatus === 'ACTIVE' || form.lifecycleStatus === 'INCOMING_HOLD',
        });
      } else {
        const created = await catalogService.createProduct({
          productCode: manualCodeMode ? form.productCode.trim().toUpperCase() : '',
          industryCode: activeOrg?.primaryIndustryCode || undefined,
          productType: form.inventoryTrackingType === 'COMBO_BUNDLE' ? 'Bundle' : 'Simple',
          hasVariant: false,
          defaultPrice: Math.max(0, Number(form.defaultPrice) || 0),
          ...common,
        });
        savedProductId = created?.productId || created?.ProductId;
        generatedCode = created?.productCode || created?.ProductCode || generatedCode;
      }

      // Lưu ảnh mới lên bảng cat.ProductImages (nếu có URL mới chưa có imageId)
      const partialWarnings = [];
      if (savedProductId && Array.isArray(form.richProfile?.galleryImages) && form.richProfile.galleryImages.length > 0) {
        const unsynced = form.richProfile.galleryImages.filter((im) => im.url && !im.imageId);
        for (let i = 0; i < unsynced.length; i += 1) {
          try {
            await catalogService.addProductImage(savedProductId, {
              imageUrl: unsynced[i].url,
              displayOrder: i,
              setAsPrimary: i === 0 && Boolean(unsynced[i].isPrimary),
            });
          } catch (imgErr) {
            partialWarnings.push(`Ảnh #${i + 1}: ${imgErr?.message || 'lỗi lưu ảnh'}`);
          }
        }
      }

      // Lưu quy đổi đơn vị tính nếu người dùng có khai báo ở Tab Bảo hành & Quy đổi
      if (
        savedProductId &&
        form.convFromUnitId &&
        form.baseUnitId &&
        form.convFromUnitId !== form.baseUnitId &&
        Number(form.convMultiplyValue) > 0
      ) {
        try {
          await catalogService.upsertUnitConversion(savedProductId, {
            fromUnitId: form.convFromUnitId,
            toUnitId: form.baseUnitId,
            multiplyValue: Number(form.convMultiplyValue),
            notes: form.convNotes.trim() || null,
          });
        } catch (convErr) {
          partialWarnings.push(`Quy đổi đơn vị: ${convErr?.message || 'lỗi lưu quy đổi'}`);
        }
      }

      const baseSuccess = form.productId
        ? `Đã cập nhật sản phẩm "${common.productName}".`
        : `Đã tạo sản phẩm mới ${generatedCode} trên Shop_CatalogDb.`;
      setFeedback({
        type: partialWarnings.length > 0 ? 'warning' : 'success',
        text: partialWarnings.length > 0
          ? `${baseSuccess} (Cảnh báo đồng bộ phụ: ${partialWarnings.join('; ')})`
          : baseSuccess,
      });
      setShowForm(false);
      await loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Không thể lưu sản phẩm. Kiểm tra ProductService (:5102).' });
    } finally {
      setSaving(false);
    }
  };

  const handleDeactivate = async (productId, name) => {
    setFeedback(null);
    try {
      await catalogService.deactivateProduct(productId);
      setFeedback({ type: 'success', text: `Đã ngừng kinh doanh mặt hàng "${name}".` });
      await loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Thao tác thất bại.' });
    }
  };

  const handleLifecycleChange = async (productId, name, nextLifecycle, nextVisibility) => {
    setFeedback(null);
    try {
      await catalogService.updateProductLifecycle(productId, {
        lifecycleStatus: nextLifecycle,
        storefrontVisibility: nextVisibility,
      });
      setFeedback({
        type: 'success',
        text: `Đã chuyển "${name}" sang trạng thái ${nextLifecycle} (${nextVisibility}).`,
      });
      await loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể cập nhật vòng đời sản phẩm.' });
    }
  };

  const handleInspectProduct = async (productId) => {
    setConvResult(null);
    setDetailBinRows([]);
    try {
      const detail = await catalogService.getProductById(productId);
      setDetailData(detail);
      if (detail?.unitConversions?.length > 0) {
        setConvForm({
          fromUnitCode: detail.unitConversions[detail.unitConversions.length - 1].FromUnitCode || detail.unitConversions[0].fromUnitCode || '',
          toUnitCode: detail.unitConversions[0].ToUnitCode || detail.unitConversions[0].toUnitCode || '',
          qty: 1,
        });
      }
      inventoryService
        .getProductWarehouseLocations(productId)
        .then((rows) => setDetailBinRows(Array.isArray(rows) ? rows : []))
        .catch(() => setDetailBinRows([]));
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể tải chi tiết sản phẩm từ API.' });
    }
  };

  const handleConvertUnit = async () => {
    if (!detailData?.product) return;
    const pid = detailData.product.ProductId || detailData.product.productId;
    try {
      const res = await catalogService.convertUnit(pid, convForm.fromUnitCode, convForm.toUnitCode, Number(convForm.qty) || 1);
      setConvResult(res);
    } catch (err) {
      setConvResult({ error: err.message });
    }
  };

  const detailParsedEnvelope = useMemo(() => {
    const raw = detailData?.product?.SpecificationsJson || detailData?.product?.specificationsJson;
    return parseProductSpecificationsEnvelope(raw);
  }, [detailData]);
  const detailSpecs = detailParsedEnvelope.flatSpecs;
  const detailRich = detailParsedEnvelope.richProfile;

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Danh mục Sản phẩm — {activeOrg?.organizationName}</h1>
          <p>
            Quản lý hàng hóa ngành <strong>{indCfg.industryName}</strong> (<code>{activeOrg?.organizationCode}</code>):
            quản lý tồn kho theo Serial/Lô/Trọng lượng, thông số kỹ thuật động theo danh mục, bảo hành, quy đổi ĐVT và điểm đặt hàng tối thiểu.
          </p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${apiMode === 'live' ? 'badge-success' : 'badge-warning'}`}>
            {apiMode === 'live' ? 'Live Catalog API (:5102)' : 'Mất kết nối API'}
          </span>
          <button className="btn-outline" type="button" onClick={loadData}>
            <RefreshCw size={15} /> Làm mới
          </button>
          <Link to="/admin/master/storefront-display" className="btn-outline">
            <LayoutTemplate size={15} /> Quản lý hiển thị Storefront
          </Link>
          <button className="btn-primary" type="button" onClick={openCreateForm}>
            <Plus size={16} /> Thêm sản phẩm
          </button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={17} /> : <AlertCircle size={17} />}
          <span>{feedback.text}</span>
        </div>
      )}

      {orgIndustries.length > 2 && (
        <div className="tabs-bar">
          {orgIndustries.map((ind) => (
            <button
              key={ind.code}
              type="button"
              className={`tab-btn ${effectiveIndustry === ind.code ? 'active' : ''}`}
              onClick={() => {
                setSelectedIndustry(ind.code);
                setPage(1);
              }}
            >
              {ind.label}
            </button>
          ))}
        </div>
      )}

      {showForm && (
        <form onSubmit={handleSaveProduct} className="card form-section">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <h3 style={{ border: 'none', padding: 0 }}>
              {form.productId ? `Chỉnh sửa Sản phẩm (${form.productCode})` : `Tạo Sản phẩm mới — ${indCfg.industryName}`}
            </h3>
            <button type="button" className="btn-icon-sm" onClick={() => setShowForm(false)}><X size={15} /></button>
          </div>

          <div className="tabs-bar" style={{ marginBottom: '0.75rem' }}>
            <button type="button" className={`tab-btn ${formTab === 'basic' ? 'active' : ''}`} onClick={() => setFormTab('basic')}>
              <Package size={14} /> 1. Phân loại & Nhận diện (*)
            </button>
            <button type="button" className={`tab-btn ${formTab === 'specs' ? 'active' : ''}`} onClick={() => setFormTab('specs')}>
              <Cpu size={14} /> 2. Thông số & Bảng chi tiết ({activeAttributeFields.length})
            </button>
            <button type="button" className={`tab-btn ${formTab === 'media' ? 'active' : ''}`} onClick={() => setFormTab('media')}>
              <ImageIcon size={14} /> 3. Hình ảnh ({form.richProfile?.galleryImages?.length || 0}) & Mô tả bài viết
            </button>
            <button type="button" className={`tab-btn ${formTab === 'location' ? 'active' : ''}`} onClick={() => setFormTab('location')}>
              <MapPin size={14} /> 4. Vị trí trong kho ({productBinRows.length})
            </button>
            <button type="button" className={`tab-btn ${formTab === 'warranty' ? 'active' : ''}`} onClick={() => setFormTab('warranty')}>
              <ShieldCheck size={14} /> 5. Bảo hành, Size & Quy đổi
            </button>
          </div>

          {formTab === 'basic' && (
            <div className="input-group-grid">
              <div className="input-field">
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                  <label>Mã sản phẩm</label>
                  {!form.productId && (
                    <label style={{ fontSize: '0.74rem', display: 'inline-flex', alignItems: 'center', gap: 4, cursor: 'pointer', color: 'var(--primary)' }}>
                      <input
                        type="checkbox"
                        checked={manualCodeMode}
                        onChange={(e) => {
                          setManualCodeMode(e.target.checked);
                          if (!e.target.checked) setForm((prev) => ({ ...prev, productCode: '' }));
                        }}
                      />
                      Tự nhập mã
                    </label>
                  )}
                </div>
                {form.productId || manualCodeMode ? (
                  <input
                    required={manualCodeMode}
                    disabled={Boolean(form.productId)}
                    value={form.productCode}
                    onChange={(e) => setForm({ ...form, productCode: e.target.value.toUpperCase() })}
                    placeholder={indCfg.product.codePlaceholder}
                  />
                ) : (
                  <input
                    disabled
                    readOnly
                    value="Tự động tạo mã (SP-000001)"
                    style={{ background: 'var(--bg-muted)', color: 'var(--text-muted)' }}
                  />
                )}
              </div>
              <div className="input-field">
                <label>Tên sản phẩm *</label>
                <input
                  required
                  value={form.productName}
                  onChange={(e) => setForm({ ...form, productName: e.target.value })}
                  placeholder={indCfg.product.namePlaceholder}
                />
              </div>
              <div className="input-field">
                <label>
                  Danh mục ngành *
                  {selectedCategoryObj && (
                    <span className="text-muted" style={{ fontWeight: 400, marginLeft: 6 }}>
                      (VAT {Number(selectedCategoryObj.defaultVatRate ?? selectedCategoryObj.DefaultVatRate ?? 10)}%)
                    </span>
                  )}
                </label>
                <select required value={form.categoryId} onChange={(e) => setForm({ ...form, categoryId: e.target.value })}>
                  <option value="">-- Chọn danh mục --</option>
                  {categories.map((c) => {
                    const id = c.categoryId || c.CategoryId;
                    const name = c.categoryName || c.CategoryName;
                    return <option key={id} value={id}>{name}</option>;
                  })}
                </select>
              </div>
              <div className="input-field">
                <label>Thương hiệu / Hãng sản xuất</label>
                <select value={form.brandId} onChange={(e) => setForm({ ...form, brandId: e.target.value })}>
                  <option value="">-- Chưa chọn thương hiệu --</option>
                  {brands.map((b) => {
                    const id = b.brandId || b.BrandId;
                    const name = b.brandName || b.BrandName;
                    return <option key={id} value={id}>{name}</option>;
                  })}
                </select>
              </div>
              <div className="input-field">
                <label>Loại quản lý tồn kho *</label>
                <select
                  value={form.inventoryTrackingType}
                  onChange={(e) => setForm({ ...form, inventoryTrackingType: e.target.value })}
                >
                  {indCfg.product.trackingOptions.map((code) => (
                    <option key={code} value={code}>{TRACKING_TYPE_LABELS[code] || code}</option>
                  ))}
                </select>
              </div>
              <div className="input-field">
                <label>Đơn vị tính gốc</label>
                <select value={form.baseUnitId} onChange={(e) => setForm({ ...form, baseUnitId: e.target.value })}>
                  {units.map((u) => {
                    const id = u.unitId || u.UnitId;
                    const code = u.unitCode || u.UnitCode;
                    const name = u.unitName || u.UnitName;
                    return <option key={id} value={id}>{code} — {name}</option>;
                  })}
                </select>
              </div>
              <div className="input-field">
                <label>Mã SKU nội bộ</label>
                <input
                  value={form.sku}
                  onChange={(e) => setForm({ ...form, sku: e.target.value.toUpperCase() })}
                  placeholder="Để trống sẽ tự lấy theo Mã sản phẩm"
                />
              </div>
              <div className="input-field">
                <label>{indCfg.product.mpnLabel}</label>
                <input
                  value={form.manufacturerPartNo}
                  onChange={(e) => setForm({ ...form, manufacturerPartNo: e.target.value })}
                  placeholder={indCfg.product.mpnPlaceholder}
                />
              </div>
              <div className="input-field">
                <label>Barcode (EAN-13 / UPC)</label>
                <input
                  value={form.barcode}
                  onChange={(e) => setForm({ ...form, barcode: e.target.value })}
                  placeholder="893850..."
                />
              </div>
              {!form.productId && (
                <div className="input-field">
                  <label>Giá bán niêm yết ban đầu (₫)</label>
                  <input
                    type="number"
                    min="0"
                    className="tabular"
                    value={form.defaultPrice}
                    onChange={(e) => setForm({ ...form, defaultPrice: e.target.value })}
                  />
                </div>
              )}
              <div className="input-field">
                <label>Trạng thái vòng đời (Lifecycle)</label>
                <select
                  value={form.lifecycleStatus}
                  onChange={(e) => {
                    const nextLife = e.target.value;
                    const defaultVis =
                      nextLife === 'ACTIVE'
                        ? 'PUBLISHED'
                        : nextLife === 'INCOMING_HOLD'
                          ? 'COMING_SOON'
                          : 'HIDDEN';
                    setForm({ ...form, lifecycleStatus: nextLife, storefrontVisibility: defaultVis });
                  }}
                >
                  <option value="DRAFT">Bản nháp (DRAFT)</option>
                  <option value="INCOMING_HOLD">Tạm giữ nhập kho (INCOMING_HOLD)</option>
                  <option value="ACTIVE">Đang mở bán (ACTIVE)</option>
                  <option value="SUSPENDED">Tạm ngưng bán (SUSPENDED)</option>
                  <option value="DISCONTINUED">Ngừng kinh doanh (DISCONTINUED)</option>
                </select>
              </div>
              <div className="input-field">
                <label>Hiển thị Storefront</label>
                <select
                  value={form.storefrontVisibility}
                  onChange={(e) => setForm({ ...form, storefrontVisibility: e.target.value })}
                >
                  <option value="PUBLISHED">Hiển thị & Cho đặt mua (PUBLISHED)</option>
                  <option value="COMING_SOON">Sắp ra mắt — Chỉ xem (COMING_SOON)</option>
                  <option value="POS_ONLY">Chỉ bán tại quầy POS (POS_ONLY)</option>
                  <option value="HIDDEN">Ẩn trên Storefront (HIDDEN)</option>
                </select>
              </div>
            </div>
          )}

          {formTab === 'specs' && (
            <div style={{ display: 'grid', gap: '0.85rem' }}>
              <div className="text-muted" style={{ fontSize: '0.82rem' }}>
                Các trường thông số bên dưới được tự động nạp theo Danh mục ngành đang chọn (<strong>{selectedCategoryObj?.categoryName || indCfg.industryName}</strong>).
              </div>
              <div className="input-group-grid">
                {activeAttributeFields.map((field) => (
                  <div className="input-field" key={field.key}>
                    <label>{field.label}</label>
                    <input
                      value={form.specs?.[field.key] || ''}
                      onChange={(e) => setForm({ ...form, specs: { ...form.specs, [field.key]: e.target.value } })}
                      placeholder={field.placeholder || `Nhập ${field.label}...`}
                    />
                  </div>
                ))}
              </div>

              {form.customSpecs.map((cs, idx) => (
                <div key={idx} style={{ display: 'grid', gridTemplateColumns: '1fr 1.5fr 36px', gap: 8, alignItems: 'center' }}>
                  <input
                    placeholder="Tên thông số bổ sung"
                    value={cs.key}
                    onChange={(e) => {
                      const next = [...form.customSpecs];
                      next[idx] = { ...next[idx], key: e.target.value };
                      setForm({ ...form, customSpecs: next });
                    }}
                  />
                  <input
                    placeholder="Giá trị thông số"
                    value={cs.value}
                    onChange={(e) => {
                      const next = [...form.customSpecs];
                      next[idx] = { ...next[idx], value: e.target.value };
                      setForm({ ...form, customSpecs: next });
                    }}
                  />
                  <button
                    type="button"
                    className="btn-icon-sm text-error"
                    onClick={() => setForm({ ...form, customSpecs: form.customSpecs.filter((_, i) => i !== idx) })}
                  >
                    <Trash2 size={14} />
                  </button>
                </div>
              ))}

              <div>
                <button
                  type="button"
                  className="btn-outline btn-sm"
                  onClick={() => setForm({ ...form, customSpecs: [...form.customSpecs, { key: '', value: '' }] })}
                >
                  <Plus size={14} /> Thêm thông số mở rộng
                </button>
              </div>

              <RichProductContentEditor
                richProfile={form.richProfile}
                onChange={(nextRich) => setForm({ ...form, richProfile: nextRich })}
                industryCode={activeOrg?.primaryIndustryCode || 'IND-PC'}
                productName={form.productName}
                sections={['highlights', 'tables']}
              />
            </div>
          )}

          {formTab === 'media' && (
            <div style={{ display: 'grid', gap: '0.95rem' }}>
              <div className="input-field">
                <label>Tóm tắt mô tả ngắn (Hiển thị phần mở đầu mô tả & SEO)</label>
                <textarea
                  rows={2}
                  value={form.description}
                  onChange={(e) => setForm({ ...form, description: e.target.value })}
                  placeholder="Tóm tắt ngắn gọn công dụng, cấu hình nổi bật hoặc điểm nhấn chế tác của sản phẩm..."
                />
              </div>

              <RichProductContentEditor
                richProfile={form.richProfile}
                onChange={(nextRich) => setForm({ ...form, richProfile: nextRich })}
                industryCode={activeOrg?.primaryIndustryCode || 'IND-PC'}
                productName={form.productName}
                sections={['gallery', 'story']}
              />
            </div>
          )}

          {formTab === 'location' && (
            <div style={{ display: 'grid', gap: '1rem' }}>
              <div className="surface-muted" style={{ padding: '0.85rem', borderRadius: 8, display: 'grid', gap: '0.75rem' }}>
                <div>
                  <strong style={{ fontSize: '0.88rem', display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                    <MapPin size={15} className="text-primary" /> Vị trí kệ lưu trữ mặc định của sản phẩm (Nội bộ Backoffice)
                  </strong>
                  <div className="text-muted" style={{ fontSize: '0.78rem', marginTop: 2 }}>
                    Thông tin vị trí kệ/ngăn chỉ phục vụ thủ kho & nhân viên nhặt hàng, tuyệt đối không công khai lên Storefront.
                  </div>
                </div>
                <div className="input-group-grid">
                  <div className="input-field">
                    <label>Chọn nhanh từ Sơ đồ vị trí kệ của kho</label>
                    <select
                      value={form.richProfile?.defaultWarehouseBin?.locationCode || ''}
                      onChange={(e) => {
                        const code = e.target.value;
                        const picked = storageLocations.find((l) => l.locationCode === code);
                        setForm({
                          ...form,
                          richProfile: {
                            ...form.richProfile,
                            defaultWarehouseBin: {
                              warehouseCode: picked?.warehouseCode || form.richProfile?.defaultWarehouseBin?.warehouseCode || '',
                              locationCode: code,
                              locationNote: picked?.locationName || form.richProfile?.defaultWarehouseBin?.locationNote || '',
                            },
                          },
                        });
                      }}
                    >
                      <option value="">-- Chọn vị trí kệ đã khai báo --</option>
                      {storageLocations.map((loc) => (
                        <option key={loc.locationId} value={loc.locationCode}>
                          [{loc.warehouseCode}] {loc.locationCode} — {loc.locationName} ({loc.locationType})
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="input-field">
                    <label>Mã vị trí kệ mặc định (nhập tay nếu chưa khai báo)</label>
                    <input
                      value={form.richProfile?.defaultWarehouseBin?.locationCode || ''}
                      onChange={(e) =>
                        setForm({
                          ...form,
                          richProfile: {
                            ...form.richProfile,
                            defaultWarehouseBin: {
                              ...form.richProfile?.defaultWarehouseBin,
                              locationCode: e.target.value.toUpperCase(),
                            },
                          },
                        })
                      }
                      placeholder={activeOrg?.primaryIndustryCode === 'IND-JEWELRY' ? 'VD: KET-01-KHAY-NHAN' : 'VD: KHU-A-KE01-T2'}
                    />
                  </div>
                  <div className="input-field">
                    <label>Ghi chú lấy hàng / Bảo quản tại kệ</label>
                    <input
                      value={form.richProfile?.defaultWarehouseBin?.locationNote || ''}
                      onChange={(e) =>
                        setForm({
                          ...form,
                          richProfile: {
                            ...form.richProfile,
                            defaultWarehouseBin: {
                              ...form.richProfile?.defaultWarehouseBin,
                              locationNote: e.target.value,
                            },
                          },
                        })
                      }
                      placeholder="VD: Kệ chống tĩnh điện / Két bảo mật tầng 2"
                    />
                  </div>
                </div>
              </div>

              <div>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 }}>
                  <strong style={{ fontSize: '0.88rem' }}>Tồn kho thực tế theo từng Kho & Vị trí kệ ({productBinRows.length} dòng)</strong>
                  <Link to="/admin/master/warehouses" className="btn-outline btn-sm">
                    Quản lý sơ đồ kệ kho
                  </Link>
                </div>
                {productBinRows.length > 0 ? (
                  <div className="table-container">
                    <table className="data-table">
                      <thead>
                        <tr>
                          <th>Kho hàng</th>
                          <th>Mã vị trí kệ</th>
                          <th>Tên vị trí</th>
                          <th>SKU</th>
                          <th className="num-cell">Tồn thực tế</th>
                          <th className="num-cell">Khả dụng</th>
                        </tr>
                      </thead>
                      <tbody>
                        {productBinRows.map((row) => (
                          <tr key={row.inventoryBalanceId || `${row.warehouseCode}-${row.locationCode}-${row.skuCode}`}>
                            <td><code>{row.warehouseCode}</code> · {row.warehouseName}</td>
                            <td><span className="badge badge-info">{row.locationCode}</span></td>
                            <td>{row.locationName}</td>
                            <td><code>{row.skuCode}</code></td>
                            <td className="num-cell tabular">{Number(row.qtyOnHand || 0).toLocaleString('vi-VN')}</td>
                            <td className="num-cell tabular"><strong className="text-success">{Number(row.qtyAvailable || 0).toLocaleString('vi-VN')}</strong></td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                ) : (
                  <div className="text-muted" style={{ fontSize: '0.82rem' }}>
                    {form.productId
                      ? 'Sản phẩm này chưa có tồn kho phân bổ theo vị trí kệ trên InventoryService (hoặc chưa nhập kho).'
                      : 'Sau khi lưu sản phẩm mới và nhập kho (GRN), vị trí tồn kho thực tế theo từng kệ sẽ hiển thị tại đây.'}
                  </div>
                )}
              </div>
            </div>
          )}

          {formTab === 'warranty' && (
            <div style={{ display: 'grid', gap: '1rem' }}>
              <div className="input-group-grid">
                <div className="input-field">
                  <label>Thời hạn bảo hành (tháng)</label>
                  <input
                    type="number"
                    min="0"
                    max="240"
                    value={form.warrantyMonths}
                    onChange={(e) => setForm({ ...form, warrantyMonths: e.target.value })}
                  />
                </div>
                <div className="input-field">
                  <label>Hình thức bảo hành / hậu mãi</label>
                  <select value={form.warrantyType} onChange={(e) => setForm({ ...form, warrantyType: e.target.value })}>
                    {indCfg.product.warrantyOptions.map((code) => (
                      <option key={code} value={code}>{WARRANTY_TYPE_LABELS[code] || code}</option>
                    ))}
                  </select>
                </div>
                <div className="input-field">
                  <label>Mức tồn kho tối thiểu — Reorder point</label>
                  <input
                    type="number"
                    min="0"
                    step="0.5"
                    value={form.reorderPoint}
                    onChange={(e) => setForm({ ...form, reorderPoint: e.target.value })}
                  />
                </div>
              </div>

              <div className="surface-muted" style={{ padding: '0.85rem', borderRadius: 8 }}>
                <div style={{ fontWeight: 600, fontSize: '0.85rem', marginBottom: 8 }}>
                  Khai báo nhanh Quy đổi Đơn vị tính (Tùy chọn — VD: 1 Thùng = 24 Lon / 1 Hộp = 10 Cái)
                </div>
                <div className="input-group-grid">
                  <div className="input-field">
                    <label>Đơn vị lớn (Nhập / Quy đổi từ)</label>
                    <select value={form.convFromUnitId} onChange={(e) => setForm({ ...form, convFromUnitId: e.target.value })}>
                      <option value="">-- Không thêm quy đổi --</option>
                      {units
                        .filter((u) => (u.unitId || u.UnitId) !== form.baseUnitId)
                        .map((u) => {
                          const id = u.unitId || u.UnitId;
                          return <option key={id} value={id}>{u.unitCode || u.UnitCode} — {u.unitName || u.UnitName}</option>;
                        })}
                    </select>
                  </div>
                  <div className="input-field">
                    <label>Tỷ lệ quy đổi ra ĐVT gốc</label>
                    <input
                      type="number"
                      min="0"
                      step="0.001"
                      value={form.convMultiplyValue}
                      onChange={(e) => setForm({ ...form, convMultiplyValue: e.target.value })}
                      placeholder="VD: 24"
                    />
                  </div>
                  <div className="input-field">
                    <label>Ghi chú quy đổi</label>
                    <input
                      value={form.convNotes}
                      onChange={(e) => setForm({ ...form, convNotes: e.target.value })}
                      placeholder="VD: 1 Thùng gồm 24 đơn vị lẻ"
                    />
                  </div>
                </div>
              </div>

              <RichProductContentEditor
                richProfile={form.richProfile}
                onChange={(nextRich) => setForm({ ...form, richProfile: nextRich })}
                industryCode={activeOrg?.primaryIndustryCode || 'IND-PC'}
                productName={form.productName}
                sections={['policies', 'sizeGuide']}
              />
            </div>
          )}

          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.5rem', marginTop: '0.5rem' }}>
            <button type="button" className="btn-outline" onClick={() => setShowForm(false)}>Hủy</button>
            <button type="submit" className="btn-primary" disabled={saving}>
              {saving ? 'Đang lưu...' : form.productId ? 'Cập nhật Sản phẩm' : 'Lưu vào Danh mục'}
            </button>
          </div>
        </form>
      )}

      <div className="card table-filters">
        <div className="search-box">
          <Search size={17} />
          <input
            type="text"
            value={search}
            onChange={(e) => { setSearch(e.target.value); setPage(1); }}
            placeholder="Tìm theo tên hàng, mã SP, SKU, MPN hoặc Barcode..."
          />
        </div>
        <div className="filter-actions">
          <select
            className="filter-select"
            value={selectedCategoryId}
            onChange={(e) => { setSelectedCategoryId(e.target.value); setPage(1); }}
          >
            <option value="">Tất cả danh mục ngành</option>
            {categories.map((c) => {
              const id = c.categoryId || c.CategoryId;
              const name = c.categoryName || c.CategoryName;
              return <option key={id} value={id}>{name}</option>;
            })}
          </select>
          <select
            className="filter-select"
            value={trackingFilter}
            onChange={(e) => { setTrackingFilter(e.target.value); setPage(1); }}
          >
            <option value="">Tất cả loại tồn kho</option>
            {indCfg.product.trackingOptions.map((code) => (
              <option key={code} value={code}>{TRACKING_TYPE_LABELS[code] || code}</option>
            ))}
          </select>
          <select
            className="filter-select"
            value={lifecycleFilter}
            onChange={(e) => { setLifecycleFilter(e.target.value); setPage(1); }}
          >
            <option value="">Tất cả vòng đời</option>
            <option value="DRAFT">Bản nháp (DRAFT)</option>
            <option value="INCOMING_HOLD">Tạm giữ nhập kho (HOLD)</option>
            <option value="ACTIVE">Đang mở bán (ACTIVE)</option>
            <option value="SUSPENDED">Tạm ngưng (SUSPENDED)</option>
            <option value="DISCONTINUED">Ngừng KD (DISCONTINUED)</option>
          </select>
          <select
            className="filter-select"
            value={visibilityFilter}
            onChange={(e) => { setVisibilityFilter(e.target.value); setPage(1); }}
          >
            <option value="">Tất cả kênh hiển thị</option>
            <option value="PUBLISHED">Storefront công khai</option>
            <option value="COMING_SOON">Sắp ra mắt</option>
            <option value="POS_ONLY">Chỉ bán POS</option>
            <option value="HIDDEN">Ẩn Storefront</option>
          </select>
        </div>
      </div>

      <div className="card table-container">
        <table className="data-table">
          <thead>
            <tr>
              <th width="54">Ảnh</th>
              <th>Sản phẩm / Mã hàng / MPN</th>
              <th>Thương hiệu & Quản lý kho</th>
              <th>Danh mục & ĐVT</th>
              <th>Bảo hành & Min tồn</th>
              <th className="num-cell">Giá niêm yết (₫)</th>
              <th>Trạng thái</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td colSpan={8} style={{ textAlign: 'center', padding: '2rem' }} className="text-muted">Đang tải dữ liệu danh mục...</td></tr>
            ) : products.length === 0 ? (
              <tr><td colSpan={8} style={{ textAlign: 'center', padding: '2rem' }} className="text-muted">Không có sản phẩm khớp điều kiện lọc.</td></tr>
            ) : (
              products.map((prd) => {
                const id = prd.productId || prd.ProductId;
                const code = prd.productCode || prd.ProductCode;
                const name = prd.productName || prd.ProductName;
                const sku = prd.sku || prd.SKU || code;
                const mpn = prd.manufacturerPartNo || prd.ManufacturerPartNo;
                const brand = prd.brandName || prd.BrandName || '—';
                const cat = prd.categoryName || prd.CategoryName || '—';
                const vat = prd.defaultVatRate ?? prd.DefaultVatRate;
                const unit = prd.baseUnitCode || prd.BaseUnitCode || 'PCS';
                const track = prd.inventoryTrackingType || prd.InventoryTrackingType || 'STANDARD';
                const wMonths = Number(prd.warrantyMonths ?? prd.WarrantyMonths ?? 0);
                const wType = prd.warrantyType || prd.WarrantyType || 'MANUFACTURER';
                const reorder = Number(prd.reorderPoint ?? prd.ReorderPoint ?? 5);
                const minPrice = prd.minPrice ?? prd.MinPrice ?? 0;
                const maxPrice = prd.maxPrice ?? prd.MaxPrice ?? minPrice;
                const img = prd.primaryImageUrl || prd.PrimaryImageUrl;
                const active = prd.isActive ?? prd.IsActive ?? true;
                const life = prd.lifecycleStatus || prd.LifecycleStatus || (active ? 'ACTIVE' : 'DISCONTINUED');
                const vis = prd.storefrontVisibility || prd.StorefrontVisibility || (active ? 'PUBLISHED' : 'HIDDEN');
                const lifeMeta = {
                  DRAFT: { label: 'Bản nháp', cls: 'badge-neutral' },
                  INCOMING_HOLD: { label: 'Tạm giữ nhập', cls: 'badge-warning' },
                  ACTIVE: { label: 'Đang mở bán', cls: 'badge-success' },
                  SUSPENDED: { label: 'Tạm ngưng', cls: 'badge-warning' },
                  DISCONTINUED: { label: 'Ngừng KD', cls: 'badge-error' },
                }[life] || { label: life, cls: 'badge-neutral' };
                const visLabel = {
                  PUBLISHED: 'Storefront',
                  COMING_SOON: 'Sắp ra mắt',
                  POS_ONLY: 'Chỉ POS',
                  HIDDEN: 'Ẩn Web',
                }[vis] || vis;

                return (
                  <tr key={id}>
                    <td>
                      <div className="product-img-sm" style={{ background: '#ffffff' }}>
                        {img ? (
                          <img src={img} alt={name} style={{ width: '100%', height: '100%', objectFit: 'contain' }} />
                        ) : (
                          <ImageIcon size={17} className="text-muted" />
                        )}
                      </div>
                    </td>
                    <td>
                      <div className="product-info-mini">
                        <strong>{name}</strong>
                        <span>
                          <code>{code}</code>
                          {sku && sku !== code ? ` · SKU: ${sku}` : ''}
                          {mpn ? ` · MPN: ${mpn}` : ''}
                        </span>
                      </div>
                    </td>
                    <td>
                      <div className="sku-cell">
                        <span className="badge badge-neutral">{brand}</span>
                        <span className="badge badge-info" style={{ fontSize: '0.72rem' }}>
                          {TRACKING_TYPE_LABELS[track] || track}
                        </span>
                      </div>
                    </td>
                    <td>
                      <div>{cat}</div>
                      <small className="text-muted">
                        ĐVT: <strong>{unit}</strong>
                        {vat !== undefined && vat !== null ? ` · VAT ${Number(vat)}%` : ''}
                      </small>
                    </td>
                    <td>
                      <div style={{ fontSize: '0.8rem' }}>
                        {wMonths > 0 ? <strong>{wMonths} tháng</strong> : <span>{WARRANTY_TYPE_LABELS[wType] || '—'}</span>}
                      </div>
                      <small className="text-muted">
                        {wMonths > 0 ? `${WARRANTY_TYPE_LABELS[wType] || ''} · ` : ''}
                        Min tồn: <strong>{reorder}</strong>
                      </small>
                    </td>
                    <td className="num-cell tabular">
                      <strong className="text-primary">
                        {minPrice === maxPrice ? formatVnd(minPrice) : `${formatVnd(minPrice)} – ${formatVnd(maxPrice)}`}
                      </strong>
                    </td>
                    <td>
                      <div style={{ display: 'flex', flexDirection: 'column', gap: 4, alignItems: 'flex-start' }}>
                        <span className={`badge ${lifeMeta.cls}`}>{lifeMeta.label}</span>
                        <span className="badge badge-info" style={{ fontSize: '0.68rem' }}>{visLabel}</span>
                      </div>
                    </td>
                    <td>
                      <div className="actions-cell">
                        <button type="button" className="btn-icon-sm" title="Chỉnh sửa sản phẩm" onClick={() => openEditForm(prd)}>
                          <Edit3 size={14} />
                        </button>
                        <button type="button" className="btn-icon-sm" title="Thông số, Biến thể & Quy đổi UoM" onClick={() => handleInspectProduct(id)}>
                          <ArrowRightLeft size={14} />
                        </button>
                        {life !== 'ACTIVE' && life !== 'DISCONTINUED' && (
                          <button
                            type="button"
                            className="btn-icon-sm text-success"
                            title="Mở bán ngay (ACTIVE / PUBLISHED)"
                            onClick={() => handleLifecycleChange(id, name, 'ACTIVE', 'PUBLISHED')}
                          >
                            <CheckCircle size={14} />
                          </button>
                        )}
                        {life === 'ACTIVE' && (
                          <button
                            type="button"
                            className="btn-icon-sm text-warning"
                            title="Tạm ngưng bán (SUSPENDED / HIDDEN)"
                            onClick={() => handleLifecycleChange(id, name, 'SUSPENDED', 'HIDDEN')}
                          >
                            <AlertCircle size={14} />
                          </button>
                        )}
                        {active && (
                          <button type="button" className="btn-icon-sm text-error" title="Ngừng kinh doanh" onClick={() => handleDeactivate(id, name)}>
                            <Trash2 size={14} />
                          </button>
                        )}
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
          onPageSizeChange={(n) => { setPageSize(n); setPage(1); }}
        />
      </div>

      {/* Chi tiết Biến thể, Thông số kỹ thuật & Công cụ Quy đổi ĐVT BFS */}
      {detailData?.product && (
        <div className="card" style={{ marginTop: '1.25rem', display: 'grid', gap: '1rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <div>
              <h3 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 8 }}>
                <Layers size={18} /> {detailData.product.ProductName || detailData.product.productName}
              </h3>
              <span className="text-muted" style={{ fontSize: '0.8rem' }}>
                <code>{detailData.product.ProductCode || detailData.product.productCode}</code>
                {' · '}Quản lý kho: <strong>{TRACKING_TYPE_LABELS[detailData.product.InventoryTrackingType || detailData.product.inventoryTrackingType] || 'Số lượng thường'}</strong>
                {' · '}Min tồn: <strong>{detailData.product.ReorderPoint ?? detailData.product.reorderPoint ?? 5}</strong>
              </span>
            </div>
            <button type="button" className="btn-icon-sm" onClick={() => setDetailData(null)}><X size={15} /></button>
          </div>

          {Object.keys(detailSpecs).length > 0 && (
            <div className="surface-muted" style={{ padding: '0.75rem', borderRadius: 8 }}>
              <strong style={{ fontSize: '0.84rem', display: 'block', marginBottom: 6 }}>Thông số kỹ thuật cốt lõi</strong>
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: 8, fontSize: '0.82rem' }}>
                {Object.entries(detailSpecs).map(([k, v]) => (
                  <div key={k}>
                    <span className="text-muted">{k}: </span><strong>{String(v)}</strong>
                  </div>
                ))}
              </div>
            </div>
          )}

          {/* Thư viện nhiều ảnh & Vị trí trong kho */}
          {(detailRich.galleryImages.length > 0 || (detailData.images?.length || 0) > 0) && (
            <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center' }}>
              {(detailRich.galleryImages.length > 0
                ? detailRich.galleryImages
                : detailData.images.map((im) => ({ url: im.imageUrl || im.ImageUrl, caption: '' }))
              ).map((im, idx) => (
                <div key={idx} style={{ width: 72, height: 72, border: '1px solid var(--border-subtle)', borderRadius: 6, background: '#fff', padding: 3 }}>
                  <img src={im.url} alt={im.caption || `Ảnh ${idx + 1}`} style={{ width: '100%', height: '100%', objectFit: 'contain' }} />
                </div>
              ))}
            </div>
          )}

          {(detailBinRows.length > 0 || detailRich.defaultWarehouseBin?.locationCode) && (
            <div className="surface-muted" style={{ padding: '0.75rem', borderRadius: 8 }}>
              <strong style={{ fontSize: '0.84rem', display: 'inline-flex', alignItems: 'center', gap: 6, marginBottom: 6 }}>
                <MapPin size={14} className="text-primary" /> Vị trí lưu trữ trong kho (Nội bộ)
              </strong>
              {detailRich.defaultWarehouseBin?.locationCode && (
                <div style={{ fontSize: '0.8rem', marginBottom: detailBinRows.length > 0 ? 6 : 0 }}>
                  Kệ mặc định: <code>{detailRich.defaultWarehouseBin.locationCode}</code>
                  {detailRich.defaultWarehouseBin.locationNote ? ` — ${detailRich.defaultWarehouseBin.locationNote}` : ''}
                </div>
              )}
              {detailBinRows.length > 0 && (
                <div style={{ display: 'grid', gap: 4, fontSize: '0.8rem' }}>
                  {detailBinRows.map((b, i) => (
                    <div key={i} style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: 8 }}>
                      <span>
                        <code>{b.warehouseCode}</code> · Kệ <strong>{b.locationCode}</strong> ({b.locationName}) · SKU <code>{b.skuCode}</code>
                      </span>
                      <span className="badge badge-success">
                        Tồn: {Number(b.qtyOnHand || 0)} · Khả dụng: {Number(b.qtyAvailable || 0)}
                      </span>
                    </div>
                  ))}
                </div>
              )}
            </div>
          )}

          {detailData.unitConversions?.length > 0 && (
            <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'end' }}>
              <div className="input-field" style={{ width: 110 }}>
                <label>Số lượng</label>
                <input type="number" min="0.01" step="0.1" value={convForm.qty} onChange={(e) => setConvForm({ ...convForm, qty: e.target.value })} />
              </div>
              <div className="input-field" style={{ width: 140 }}>
                <label>Từ đơn vị</label>
                <input value={convForm.fromUnitCode} onChange={(e) => setConvForm({ ...convForm, fromUnitCode: e.target.value.toUpperCase() })} />
              </div>
              <div className="input-field" style={{ width: 140 }}>
                <label>Sang đơn vị</label>
                <input value={convForm.toUnitCode} onChange={(e) => setConvForm({ ...convForm, toUnitCode: e.target.value.toUpperCase() })} />
              </div>
              <button type="button" className="btn-primary" onClick={handleConvertUnit}>
                <ArrowRightLeft size={14} /> Quy đổi BFS
              </button>
              {convResult && (
                <span className={`badge ${convResult.error ? 'badge-danger' : 'badge-success'}`}>
                  {convResult.error
                    ? convResult.error
                    : `${convResult.inputQty} ${convResult.fromUnitCode} = ${convResult.outputQty} ${convResult.toUnitCode} (${(convResult.path || []).join(' → ')})`}
                </span>
              )}
            </div>
          )}
        </div>
      )}
    </div>
  );
}

export default ProductManagement;
