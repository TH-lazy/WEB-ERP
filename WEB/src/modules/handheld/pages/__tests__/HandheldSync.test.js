import { describe, expect, it, vi } from 'vitest';
import { syncHandheldQueue } from '../handheldSyncQueue';

describe('HandheldSync (GAP-P10)', () => {
  it('retains synced: false and captures error when submitHandheldCounts rejects or returns 500', async () => {
    const queue = [
      { clientMutationId: 'HH-1', sku: 'SKU-001', countedQty: 5, synced: false },
      { clientMutationId: 'HH-2', sku: 'SKU-002', countedQty: 3, synced: false },
    ];
    const submitFn = vi.fn().mockRejectedValue(new Error('HTTP 500 Internal Server Error'));

    const result = await syncHandheldQueue(queue, submitFn);

    expect(submitFn).toHaveBeenCalledTimes(1);
    expect(result.syncedCount).toBe(0);
    expect(result.lastError).toContain('500');
    expect(result.queue.every((q) => q.synced === false)).toBe(true);
    expect(result.queue[0].syncError).toContain('500');
  });

  it('marks item synced: true ONLY when POST returns success and forwards idempotencyKey', async () => {
    const queue = [
      { clientMutationId: 'HH-10', sku: 'SKU-010', countedQty: 2, synced: false },
    ];
    const submitFn = vi.fn().mockResolvedValue({ success: true });

    const result = await syncHandheldQueue(queue, submitFn);

    expect(submitFn).toHaveBeenCalledTimes(1);
    expect(submitFn.mock.calls[0][0].idempotencyKey).toBe('HH-10');
    expect(result.syncedCount).toBe(1);
    expect(result.queue[0].synced).toBe(true);
    expect(result.queue[0].syncedAt).toBeTruthy();
  });
});
