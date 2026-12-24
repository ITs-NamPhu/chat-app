import instance from './axiosCustom';

const blobUrlCache = new Map(); // path -> Promise<string>

// Tải file nội bộ (/api/v1/files/...) qua axios để có Bearer token,
// sau đó đổi Blob thành blob: URL dùng được cho <img>.
export const fetchAuthImageUrl = (path) => {
    const key = String(path ?? '');
    if (!key) return Promise.reject(new Error('Thiếu đường dẫn ảnh.'));

    if (blobUrlCache.has(key)) return blobUrlCache.get(key);

    const promise = instance
        .get(key, { responseType: 'blob' })
        .then((data) => {
            const blob = data instanceof Blob ? data : new Blob([data]);
            if (
                blob.size === 0 ||
                blob.type.includes('application/json') ||
                blob.type.startsWith('text/')
            ) {
                throw new Error('Không tải được ảnh.');
            }
            return URL.createObjectURL(blob);
        })
        .catch((error) => {
            blobUrlCache.delete(key);
            throw error;
        });

    blobUrlCache.set(key, promise);
    return promise;
};

export const clearAuthImageCache = () => {
    for (const promise of blobUrlCache.values()) {
        promise.then((url) => URL.revokeObjectURL(url)).catch(() => {});
    }
    blobUrlCache.clear();
};
