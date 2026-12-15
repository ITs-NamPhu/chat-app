const DEFAULT_API_BASE_URL = 'http://localhost:5002';

const apiBaseUrl = () => {
    const env = import.meta.env;
    // const configured = DEFAULT_API_BASE_URL; // local hard-code
    const configured = (env && env.VITE_API_URL) ? env.VITE_API_URL : DEFAULT_API_BASE_URL;
    return String(configured).replace(/\/+$/, '');
};

export const resolveAvatarUrl = (value) => {
    const url = String(value ?? '').trim();
    if (!url) return '';
    if (/^(https?:)?\/\//i.test(url) || /^(data|blob):/i.test(url)) return url;

    return `${apiBaseUrl()}${url.startsWith('/') ? '' : '/'}${url}`;
};
