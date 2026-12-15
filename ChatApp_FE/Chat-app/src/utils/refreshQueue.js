export const createRefreshQueue = (retry) => {
    let subscribers = [];

    return {
        add(originalRequest, resolve, reject) {
            subscribers.push({ originalRequest, resolve, reject });
        },

        resolveAll(accessToken) {
            const pending = subscribers;
            subscribers = [];

            pending.forEach(({ originalRequest, resolve, reject }) => {
                originalRequest.headers = originalRequest.headers || {};
                originalRequest.headers.Authorization = `Bearer ${accessToken}`;
                originalRequest._retry = true;

                try {
                    resolve(retry(originalRequest));
                } catch (error) {
                    reject(error);
                }
            });
        },

        rejectAll(error) {
            const pending = subscribers;
            subscribers = [];
            pending.forEach(({ reject }) => reject(error));
        },

        size() {
            return subscribers.length;
        }
    };
};
