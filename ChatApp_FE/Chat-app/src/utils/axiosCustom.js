import axios from "axios";
import nProgress from "nprogress";
import { store } from '../redux/store';
import { accessTokenFrom } from "./authTokens";
import { createRefreshQueue } from "./refreshQueue";
import { doRefreshToken, doLogout } from "../redux/action/userAction";

nProgress.configure({
    showSpinner: false,
    trickleSpeed: 100
})

// const API_BASE_URL = 'http://localhost:5002'; // local
const API_BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5002';

const instance = axios.create({
    baseURL: API_BASE_URL
})

const refreshClient = axios.create({
    baseURL: API_BASE_URL
})

let isRefreshing = false;
const refreshQueue = createRefreshQueue((request) => instance(request));

const handle_refreshToken = async () => {
    const refreshToken = store?.getState().user.account.refresh_token;
    return await refreshClient.post('/api/v1/auth/refresh-token', { refreshToken });
}

const handleRefreshFailed = (error) => {
    isRefreshing = false;
    refreshQueue.rejectAll(
        error instanceof Error ? error : new Error('Phiên đăng nhập đã hết hạn.')
    );
    store.dispatch(doLogout());
    localStorage.clear();

    if (window.location.pathname !== "/login") {
        window.location.href = "/login";
    }
}

instance.interceptors.request.use(function (config) {
    const url = config.url || '';
    if (!url.includes("auth/refresh-token")) {
        const access_token = store?.getState().user.account.access_token;
        config.headers = config.headers || {};
        config.headers["Authorization"] = "Bearer " + access_token;
    }

    nProgress.start();
    return config;
}, function (error) {
    return Promise.reject(error);
});

instance.interceptors.response.use(function (response) {
    nProgress.done();
    return response && response.data ? response.data : response;
}, async function (error) {
    nProgress.done();

    const originalRequest = error.config;
    if (!originalRequest) {
        return Promise.reject(error);
    }

    const requestUrl = originalRequest.url || '';
    const shouldRefresh =
        !originalRequest._retry &&
        !requestUrl.includes("auth/refresh-token") &&
        (error.response?.status === 401 || error.response?.data?.ec === 401);

    if (!shouldRefresh) {
        return error?.response?.data
            ? error.response.data : Promise.reject(error);
    }

    if (isRefreshing) {
        return new Promise((resolve, reject) => {
            refreshQueue.add(originalRequest, resolve, reject);
        });
    }

    originalRequest._retry = true;
    isRefreshing = true;

    try {
        const response = await handle_refreshToken();
        const data = response?.data;

        if (data?.ec !== 0) {
            const failure = new Error(data?.em || 'Không thể làm mới phiên đăng nhập.');
            handleRefreshFailed(failure);
            return Promise.reject(failure);
        }

        store.dispatch(doRefreshToken(data));
        const accessToken = accessTokenFrom(data.dt);

        if (!accessToken) {
            const failure = new Error('Phản hồi làm mới phiên không có access token.');
            handleRefreshFailed(failure);
            return Promise.reject(failure);
        }

        isRefreshing = false;
        refreshQueue.resolveAll(accessToken);

        originalRequest.headers = originalRequest.headers || {};
        originalRequest.headers["Authorization"] = "Bearer " + accessToken;
        return instance(originalRequest);
    } catch (err) {
        handleRefreshFailed(err);
        return Promise.reject(err);
    }
});

export default instance;
