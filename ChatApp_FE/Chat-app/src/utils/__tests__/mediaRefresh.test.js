import test from 'node:test'
import assert from 'node:assert/strict'

import { createMediaUrlRefresher } from '../mediaRefresh.js'

const NOW = Date.parse('2026-12-26T10:00:00Z')
const staleAt = new Date(NOW - 1000).toISOString()
const freshAt = new Date(NOW + 10 * 60_000).toISOString()

const mediaMessage = (id, extra = {}) => ({
    id,
    mediaUrl: `https://s3.local/${id}.png?sign=old`,
    mediaUrlExpiresAt: staleAt,
    ...extra
})

const refreshResult = (id) => ({
    messageId: id,
    mediaUrl: `https://s3.local/${id}.png?sign=new`,
    mediaUrlExpiresAt: new Date(NOW + 15 * 60_000).toISOString()
})

test('refreshStale refreshes only unloaded stale media and chunks batches at 100', async () => {
    const batches = []
    const refresher = createMediaUrlRefresher(async (ids) => {
        batches.push(ids)
        return ids.map(refreshResult)
    })
    const messages = [
        ...Array.from({ length: 101 }, (_, index) => mediaMessage(index + 1)),
        mediaMessage(500, { mediaUrlExpiresAt: freshAt }),
        mediaMessage(501, { mediaUrl: 'data:image/png;base64,abc' }),
        { id: 502, mediaUrl: '', content: 'text' }
    ]

    const result = await refresher.refreshStale(messages, NOW)

    assert.deepEqual(batches.map((batch) => batch.length), [100, 1])
    assert.equal(batches[1][0], 101)
    assert.equal(result.size, 101)
    assert.equal(result.get(101).mediaUrl, 'https://s3.local/101.png?sign=new')
    assert.equal(result.has(500), false)
})

test('refreshStale skips media that has already loaded successfully', async () => {
    const requested = []
    const refresher = createMediaUrlRefresher(async (ids) => {
        requested.push(ids)
        return ids.map(refreshResult)
    })

    refresher.markLoaded(2)
    const result = await refresher.refreshStale([mediaMessage(1), mediaMessage(2)], NOW)

    assert.deepEqual(requested, [[1]])
    assert.deepEqual([...result.keys()], [1])
})

test('requestIds deduplicates ids and reuses an in-flight request', async () => {
    const calls = []
    let release
    const gate = new Promise((resolve) => { release = resolve })
    const refresher = createMediaUrlRefresher(async (ids) => {
        calls.push(ids)
        await gate
        return ids.map(refreshResult)
    })

    const first = refresher.requestIds([5, 5, 6])
    const second = refresher.requestIds([6])

    assert.deepEqual(calls, [[5, 6]])

    release()
    const [firstResult, secondResult] = await Promise.all([first, second])

    assert.equal(calls.length, 1)
    assert.deepEqual([...firstResult.keys()], [5, 6])
    assert.deepEqual([...secondResult.keys()], [6])
    assert.equal(secondResult.get(6).mediaUrl, 'https://s3.local/6.png?sign=new')
})

test('retryAfterError refreshes once per message until it loads successfully again', async () => {
    let callCount = 0
    const refresher = createMediaUrlRefresher(async (ids) => {
        callCount += 1
        return ids.map(refreshResult)
    })
    const message = mediaMessage(1)

    const first = await refresher.retryAfterError(message)
    const second = await refresher.retryAfterError(message)

    assert.equal(callCount, 1)
    assert.equal(first.get(1).mediaUrl, 'https://s3.local/1.png?sign=new')
    assert.equal(second.size, 0)

    refresher.markLoaded(1)
    const third = await refresher.retryAfterError(message)

    assert.equal(callCount, 2)
    assert.equal(third.get(1).mediaUrl, 'https://s3.local/1.png?sign=new')
})

test('retryAfterError ignores messages that cannot be refreshed via http', async () => {
    let callCount = 0
    const refresher = createMediaUrlRefresher(async (ids) => {
        callCount += 1
        return ids.map(refreshResult)
    })

    await refresher.retryAfterError({ id: 1, mediaUrl: 'data:image/png;base64,abc' })
    await refresher.retryAfterError({ id: 2, mediaUrl: '' })
    await refresher.retryAfterError(null)

    assert.equal(callCount, 0)
})

test('requestIds swallows refresh failures and clears in-flight so later retries work', async () => {
    let callCount = 0
    const refresher = createMediaUrlRefresher(async (ids) => {
        callCount += 1
        if (callCount === 1) {
            throw new Error('network down')
        }
        return ids.map(refreshResult)
    })

    const failed = await refresher.requestIds([1])
    const retried = await refresher.requestIds([1])

    assert.equal(failed.size, 0)
    assert.equal(retried.get(1).mediaUrl, 'https://s3.local/1.png?sign=new')
    assert.equal(callCount, 2)
})

test('requestIds keeps successful batches when another batch throws', async () => {
    const refresher = createMediaUrlRefresher(async (ids) => {
        if (ids.includes(1)) {
            throw new Error('batch failed')
        }
        return ids.map(refreshResult)
    }, 1)

    const result = await refresher.requestIds([1, 2])

    assert.deepEqual([...result.keys()], [2])
})
