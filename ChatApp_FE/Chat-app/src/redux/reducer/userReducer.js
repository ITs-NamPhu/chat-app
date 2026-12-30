import {
    Fetch_user_login_success,
    User_logout_success,
    User_refreshToken_success,
    User_update_profile_success,
} from "../action/userAction.js";
import { accessTokenFrom, refreshTokenFrom } from "../../utils/authTokens.js";

const init_state = {
    account: {
        access_token: '',
        refresh_token: '',
        userId: '',
        fullName: '',
        avatarUrl: '',
        roleName: '',
    },
    isAuthentication: false,
}

const userReducer = (state = init_state, action) => {
    switch (action.type) {
        case Fetch_user_login_success: {
            const dt = action?.payload?.dt;
            return {
                ...state,
                account: {
                    access_token: accessTokenFrom(dt),
                    refresh_token: refreshTokenFrom(dt),
                    userId: dt?.userId || '',
                    fullName: dt?.fullName || '',
                    avatarUrl: dt?.avatarUrl || '',
                    roleName: dt?.systemRole || '',
                },
                isAuthentication: true
            };
        }
        case User_logout_success:
            return {
                ...state,
                account: {
                    access_token: '',
                    refresh_token: '',
                    userId: '',
                    fullName: '',
                    avatarUrl: '',
                    roleName: '',

                },
                isAuthentication: false
            };
        case User_refreshToken_success: {
            const dt = action?.payload?.dt;
            return {
                ...state,
                account: {
                    ...state.account,
                    access_token: accessTokenFrom(dt),
                    refresh_token: refreshTokenFrom(dt) || state.account.refresh_token,
                    userId: dt?.userId ?? state.account.userId,
                    fullName: dt?.fullName ?? state.account.fullName,
                    avatarUrl: dt?.avatarUrl ?? state.account.avatarUrl,
                    roleName: dt?.systemRole ?? state.account.roleName,
                }
            };
        }
        case User_update_profile_success: {
            const dt = action?.payload?.dt ?? {};
            return {
                ...state,
                account: {
                    ...state.account,
                    fullName: dt.fullName ?? state.account.fullName,
                    avatarUrl: dt.avatarUrl ?? state.account.avatarUrl,
                }
            };
        }
        default:
            return state;
    }
}
export default userReducer
