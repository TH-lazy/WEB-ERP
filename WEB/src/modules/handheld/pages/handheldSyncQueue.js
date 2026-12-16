/**
 * V17.2 (GAP-P10): Real idempotent POST sync engine for Handheld Scanner PWA offline queue.
 * Marks an item synced=true ONLY when submitFn resolves with HTTP 2xx; retains synced=false & syncError on failure.
 */
export async function syncHandheldQueue(queue, submitFn) {
  const updated = Array.isArray(queue) ? queue.map((item) => ({ ...item })) : [];
  let syncedCount = 0;
  let lastError = '';

  for (let i = 0; i < updated.length; i++) {
    const item = updated[i];
    if (!item || item.synced) continue;
    const idempotencyKey = item.idempotencyKey || item.clientMutationId || `HH-${Date.now()}-${i}`;
    try {
      await submitFn({
        idempotencyKey,
        organizationId: item.organizationId,
        warehouseId: item.warehouseId || null,
        warehouseRef: item.warehouseRef || 'HCM-MAIN',
        variantRef: item.variantId || null,
        skuCode: item.sku,
        countedQty: Number(item.countedQty || 0),
        reason: item.note || 'Kiểm đếm Handheld PWA',
        capturedAt: item.capturedAt,
      });
      updated[i] = {
        ...item,
        idempotencyKey,
        synced: true,
        syncError: null,
        syncedAt: new Date().toISOString(),
      };
      syncedCount++;
    } catch (err) {
      const msg = err?.message || 'Lỗi kết nối máy chủ kho';
      lastError = msg;
      updated[i] = {
        ...item,
        idempotencyKey,
        synced: false,
        syncError: msg,
      };
      break;
    }
  }

  return { queue: updated, syncedCount, lastError };
}
