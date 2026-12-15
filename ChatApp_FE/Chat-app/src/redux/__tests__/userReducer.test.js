import test from 'node:test';
import assert from 'node:assert/strict';

import userReducer from '../reducer/userReducer.js';
import {
    Fetch_user_login_success,
    User_logout_success,
    User_refreshToken_success,
} from '../action/userAction.js';

test('refresh success stores the backend token field', () => {
    const state = userReducer(undefined, {
        type: User_refreshToken_success,
        payload: {
            ec: 0,
            dt: {
                token: 'new-access',
                refreshToken: 'new-refresh',
                userId: 42,
                fullName: 'Nguyen Van A',
                systemRole: 'User'
            }
        }
    });

    assert.equal(state.account.access_token, 'new-access');
    assert.equal(state.account.refresh_token, 'new-refresh');
    assert.equal(state.account.userId, 42);
    assert.equal(state.account.fullName, 'Nguyen Van A');
    assert.equal(state.account.roleName, 'User');
});

test('login success stores the backend avatar URL', () => {
    const state = userReducer(undefined, {
        type: Fetch_user_login_success,
        payload: {
            ec: 0,
            dt: {
                token: 'access',
                refreshToken: 'refresh',
                userId: 42,
                fullName: 'Nguyen Van A',
                avatarUrl: '/images/default-user-avatar.png',
                systemRole: 'Member'
            }
        }
    });

    assert.equal(state.account.avatarUrl, '/images/default-user-avatar.png');
});

test('refresh success keeps the existing avatar when the payload omits it', () => {
    const loggedIn = userReducer(undefined, {
        type: Fetch_user_login_success,
        payload: { dt: { token: 'access', avatarUrl: '/avatars/me.png' } }
    });

    const state = userReducer(loggedIn, {
        type: User_refreshToken_success,
        payload: { dt: { token: 'new-access' } }
    });

    assert.equal(state.account.avatarUrl, '/avatars/me.png');
});

test('logout clears the stored avatar', () => {
    const loggedIn = userReducer(undefined, {
        type: Fetch_user_login_success,
        payload: { dt: { token: 'access', avatarUrl: '/avatars/me.png' } }
    });

    const state = userReducer(loggedIn, { type: User_logout_success });

    assert.equal(state.account.avatarUrl, '');
});

test('refresh success keeps legacy accessToken payloads working', () => {
    const state = userReducer(undefined, {
        type: User_refreshToken_success,
        payload: { dt: { accessToken: 'legacy-access', refreshToken: 'legacy-refresh' } }
    });

    assert.equal(state.account.access_token, 'legacy-access');
    assert.equal(state.account.refresh_token, 'legacy-refresh');
});
