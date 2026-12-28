export const MEDIA_URL_REFRESH_MARGIN_MS = 60 * 1000;
export const MEDIA_URL_REFRESH_BATCH_SIZE = 100;

// Đọc thời điểm hết hạn (ISO string hoặc timestamp ms); giá trị không hợp lệ trả về 0.
export const parseMediaUrlExpiry = (value) => {
    if (value == null || value === '') return 0;
    if (typeof value === 'number') return Number.isFinite(value) ? value : 0;
    const parsed = Date.parse(value);
    return Number.isFinite(parsed) ? parsed : 0;
};

// URL media cần ký lại nếu đã/chắp hết hạn hoặc thiếu thời điểm hết hạn (state cũ đã persist).
export const isMediaUrlStale = (message, now = Date.now(), marginMs = MEDIA_URL_REFRESH_MARGIN_MS) => {
    if (!message || message.id == null || !message.mediaUrl) return false;
    if (!/^https?:\/\//i.test(message.mediaUrl)) return false;
    const expiresAt = parseMediaUrlExpiry(message.mediaUrlExpiresAt);
    return expiresAt <= 0 || expiresAt - now <= marginMs;
};

export const collectStaleMediaIds = (messages = [], now = Date.now()) =>
    (Array.isArray(messages) ? messages : [])
        .filter((message) => isMediaUrlStale(message, now))
        .map((message) => message.id);

export const chunkIds = (ids, size = MEDIA_URL_REFRESH_BATCH_SIZE) => {
    if (!Array.isArray(ids) || ids.length === 0) return [];
    const batchSize = Math.max(1, Number(size) || MEDIA_URL_REFRESH_BATCH_SIZE);
    const chunks = [];
    for (let index = 0; index < ids.length; index += batchSize) {
        chunks.push(ids.slice(index, index + batchSize));
    }
    return chunks;
};
