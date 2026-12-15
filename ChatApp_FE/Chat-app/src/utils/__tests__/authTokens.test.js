import test from 'node:test';
import assert from 'node:assert/strict';

import { accessTokenFrom, refreshTokenFrom } from '../authTokens.js';

test('accessTokenFrom reads the backend token field', () => {
    assert.equal(accessTokenFrom({ token: 'new-access', refreshToken: 'new-refresh' }), 'new-access');
});

test('accessTokenFrom also accepts the legacy accessToken field', () => {
    assert.equal(accessTokenFrom({ accessToken: 'legacy-access' }), 'legacy-access');
});

test('accessTokenFrom returns empty string for missing payloads', () => {
    assert.equal(accessTokenFrom(undefined), '');
    assert.equal(accessTokenFrom(null), '');
    assert.equal(accessTokenFrom({}), '');
});

test('refreshTokenFrom reads the backend refreshToken field', () => {
    assert.equal(refreshTokenFrom({ refreshToken: 'new-refresh' }), 'new-refresh');
    assert.equal(refreshTokenFrom(null), '');
});
