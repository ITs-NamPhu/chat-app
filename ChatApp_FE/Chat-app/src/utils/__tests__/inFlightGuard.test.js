import test from 'node:test';
import assert from 'node:assert/strict';

import { createInFlightGuard } from '../inFlightGuard.js';

test('run blocks a second task with the same key while the first is pending', async () => {
    const guard = createInFlightGuard();
    let release;
    let calls = 0;

    const first = guard.run('recent', () => {
        calls += 1;
        return new Promise((resolve) => {
            release = resolve;
        });
    });

    const second = await guard.run('recent', () => {
        calls += 1;
        return 'second';
    });

    assert.equal(second.skipped, true);
    assert.equal(calls, 1);

    release('first');
    const firstResult = await first;
    assert.equal(firstResult.skipped, false);
    assert.equal(firstResult.value, 'first');
});

test('run allows different keys and releases the key after completion', async () => {
    const guard = createInFlightGuard();

    const recent = await guard.run('recent', async () => 'recent-result');
    const messages = await guard.run('messages:1', async () => 'messages-result');
    const recentAgain = await guard.run('recent', async () => 'recent-again');

    assert.equal(recent.value, 'recent-result');
    assert.equal(messages.value, 'messages-result');
    assert.equal(recentAgain.value, 'recent-again');
});

test('run releases the key when the task throws', async () => {
    const guard = createInFlightGuard();

    await assert.rejects(
        guard.run('send:1', async () => {
            throw new Error('boom');
        }),
        /boom/
    );

    const retry = await guard.run('send:1', async () => 'ok');
    assert.equal(retry.skipped, false);
    assert.equal(retry.value, 'ok');
});
