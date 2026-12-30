export const Fetch_user_login_success = 'Fetch_user_login_success'
export const User_logout_success = 'User_logout_success'
export const User_refreshToken_success = 'User_refreshToken_success'
export const User_update_profile_success = 'User_update_profile_success'

export const doLogin = (res) => {
    return { type: Fetch_user_login_success, payload: res };
}

export const doLogout = () => {
    return { type: User_logout_success };
}

export const doRefreshToken = (res) => {
    return { type: User_refreshToken_success, payload: res };
}

export const doUpdateProfile = (res) => {
    return { type: User_update_profile_success, payload: res };
}
