import {
    MEDIA_URL_REFRESH_BATCH_SIZE,
    chunkIds,
    collectStaleMediaIds
} from './mediaUrl.js';

const isHttpUrl = (value) => /^https?:\/\//i.test(String(value ?? ''));

// Bộ điều phối việc ký lại presigned URL media:
// - gom/tách batch, dedup các request đang bay theo messageId
// - chỉ tự refresh tin chưa load xong (tránh đổi src ảnh/video đang hiển thị)
// - cho phép retry khi media lỗi tải tối đa 1 lần cho tới khi load thành công trở lại
// - nuốt lỗi mạng để không làm gián đoạn chat
export const createMediaUrlRefresher = (refresh, batchSize = MEDIA_URL_REFRESH_BATCH_SIZE) => {
    const inFlight = new Map();
    const retryCounts = new Map();
    const loadedIds = new Set();

    const requestIds = async (ids = []) => {
        const unique = [...new Set(ids)].filter((id) => id != null);
        if (unique.length === 0) {
            return new Map();
        }

        const waits = [];
        const fresh = [];
        unique.forEach((id) => {
            const pending = inFlight.get(id);
            if (pending) {
                waits.push(pending);
            } else {
                fresh.push(id);
            }
        });

        if (fresh.length > 0) {
            const promise = (async () => {
                const result = new Map();
                for (const batch of chunkIds(fresh, batchSize)) {
                    try {
                        const items = await refresh(batch);
                        (items || []).forEach((item) => {
                            if (item && item.messageId != null && item.mediaUrl) {
                                result.set(item.messageId, item);
                            }
                        });
                    } catch {
                        // Bỏ qua batch lỗi; các batch khác và lần refresh sau vẫn chạy tiếp.
                    }
                }
                return result;
            })();

            fresh.forEach((id) => inFlight.set(id, promise));
            waits.push(promise);
            promise.finally(() => {
                fresh.forEach((id) => {
                    if (inFlight.get(id) === promise) {
                        inFlight.delete(id);
                    }
                });
            });
        }

        const results = await Promise.all(waits);
        const wanted = new Set(unique);
        const merged = new Map();
        results.forEach((result) => {
            if (result) {
                result.forEach((value, key) => {
                    if (wanted.has(key)) {
                        merged.set(key, value);
                    }
                });
            }
        });
        return merged;
    };

    const refreshStale = (messages = [], now = Date.now()) => {
        const ids = collectStaleMediaIds(messages, now).filter((id) => !loadedIds.has(id));
        return requestIds(ids);
    };

    const retryAfterError = (message) => {
        const id = message?.id;
        if (id == null || !isHttpUrl(message?.mediaUrl)) {
            return Promise.resolve(new Map());
        }
        if ((retryCounts.get(id) ?? 0) >= 1) {
            return Promise.resolve(new Map());
        }
        retryCounts.set(id, 1);
        return requestIds([id]);
    };

    const markLoaded = (id) => {
        if (id == null) return;
        loadedIds.add(id);
        retryCounts.delete(id);
    };

    return { requestIds, refreshStale, retryAfterError, markLoaded };
};

export default createMediaUrlRefresher;
