const DEFAULT_API_BASE_URL = 'http://localhost:5002';

const apiBaseUrl = () => {
    const env = import.meta.env;
    // const configured = DEFAULT_API_BASE_URL; // local hard-code
    const configured = (env && env.VITE_API_URL) ? env.VITE_API_URL : DEFAULT_API_BASE_URL;
    return String(configured).replace(/\/+$/, '');
};

const FILES_ROUTE = '/api/v1/files/';

export const resolveAvatarUrl = (value) => {
    const url = String(value ?? '').trim();
    if (!url) return '';
    if (/^(https?:)?\/\//i.test(url) || /^(data|blob):/i.test(url)) return url;

    return `${apiBaseUrl()}${url.startsWith('/') ? '' : '/'}${url}`;
};

// Trả về path nội bộ của các file cần tải qua axios (kèm Bearer token),
// hoặc '' nếu URL có thể dùng trực tiếp cho <img>.
export const toBackendFilePath = (value) => {
    const raw = String(value ?? '').trim();
    if (!raw) return '';
    if (/^(data|blob):/i.test(raw)) return '';

    if (/^(https?:)?\/\//i.test(raw)) {
        const base = apiBaseUrl();
        if (!raw.startsWith(base)) return '';
        const path = raw.slice(base.length);
        return path.startsWith(FILES_ROUTE) ? path : '';
    }

    const normalized = raw.startsWith('/') ? raw : `/${raw}`;
    return normalized.startsWith(FILES_ROUTE) ? normalized : '';
};
