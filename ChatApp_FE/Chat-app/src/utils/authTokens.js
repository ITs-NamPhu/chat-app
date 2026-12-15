export const accessTokenFrom = (payload) => payload?.token || payload?.accessToken || '';

export const refreshTokenFrom = (payload) => payload?.refreshToken || '';
