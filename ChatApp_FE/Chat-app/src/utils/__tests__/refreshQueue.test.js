import test from 'node:test';
import assert from 'node:assert/strict';

import { createRefreshQueue } from '../refreshQueue.js';

test('resolveAll retries queued requests with the fresh access token', async () => {
    const retried = [];
    const queue = createRefreshQueue((request) => {
        retried.push(request);
        return `retried:${request.url}`;
    });
    const originalRequest = { url: '/api/chat/1/messages', headers: {} };

    const pending = new Promise((resolve, reject) => {
        queue.add(originalRequest, resolve, reject);
    });

    queue.resolveAll('fresh-token');

    assert.equal(await pending, 'retried:/api/chat/1/messages');
    assert.equal(originalRequest.headers.Authorization, 'Bearer fresh-token');
    assert.equal(originalRequest._retry, true);
    assert.equal(retried.length, 1);
    assert.equal(queue.size(), 0);
});

test('rejectAll rejects queued requests instead of leaving them hanging', async () => {
    const queue = createRefreshQueue(() => 'should-not-run');
    const originalRequest = { url: '/api/chat/1/messages', headers: {} };

    const pending = new Promise((resolve, reject) => {
        queue.add(originalRequest, resolve, reject);
    });

    queue.rejectAll(new Error('refresh failed'));

    await assert.rejects(pending, /refresh failed/);
    assert.equal(queue.size(), 0);
});
