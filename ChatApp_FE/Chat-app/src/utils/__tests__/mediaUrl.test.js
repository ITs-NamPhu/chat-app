import test from 'node:test'
import assert from 'node:assert/strict'

import {
    MEDIA_URL_REFRESH_MARGIN_MS,
    chunkIds,
    collectStaleMediaIds,
    isMediaUrlStale,
    parseMediaUrlExpiry
} from '../mediaUrl.js'

const NOW = Date.parse('2026-12-26T10:00:00Z')
const at = (offsetMs) => new Date(NOW + offsetMs).toISOString()

test('parseMediaUrlExpiry parses ISO strings and numeric timestamps', () => {
    assert.equal(parseMediaUrlExpiry('2026-12-26T10:15:00Z'), Date.parse('2026-12-26T10:15:00Z'))
    assert.equal(parseMediaUrlExpiry(Date.parse('2026-12-26T10:15:00Z')), Date.parse('2026-12-26T10:15:00Z'))
    assert.equal(parseMediaUrlExpiry(''), 0)
    assert.equal(parseMediaUrlExpiry(null), 0)
    assert.equal(parseMediaUrlExpiry(undefined), 0)
    assert.equal(parseMediaUrlExpiry('not-a-date'), 0)
})

test('isMediaUrlStale treats missing, invalid or expired expiry as stale', () => {
    const base = { id: 1, mediaUrl: 'https://s3.local/a.png?sign=1' }

    assert.equal(isMediaUrlStale({ ...base, mediaUrlExpiresAt: at(10 * 60_000) }, NOW), false)
    assert.equal(isMediaUrlStale({ ...base, mediaUrlExpiresAt: at(MEDIA_URL_REFRESH_MARGIN_MS + 1) }, NOW), false)
    assert.equal(isMediaUrlStale({ ...base, mediaUrlExpiresAt: at(MEDIA_URL_REFRESH_MARGIN_MS) }, NOW), true)
    assert.equal(isMediaUrlStale({ ...base, mediaUrlExpiresAt: at(30_000) }, NOW), true)
    assert.equal(isMediaUrlStale({ ...base, mediaUrlExpiresAt: at(-1) }, NOW), true)
    assert.equal(isMediaUrlStale({ ...base, mediaUrlExpiresAt: '' }, NOW), true)
    assert.equal(isMediaUrlStale({ ...base }, NOW), true)
    assert.equal(isMediaUrlStale({ ...base, mediaUrlExpiresAt: 'not-a-date' }, NOW), true)
})

test('isMediaUrlStale ignores non-http media and messages without id', () => {
    assert.equal(isMediaUrlStale({ id: 1, mediaUrl: 'data:image/png;base64,abc' }, NOW), false)
    assert.equal(isMediaUrlStale({ id: 1, mediaUrl: 'blob:http://localhost/1' }, NOW), false)
    assert.equal(isMediaUrlStale({ id: null, mediaUrl: 'https://s3.local/a.png' }, NOW), false)
    assert.equal(isMediaUrlStale({ id: 1, mediaUrl: '' }, NOW), false)
    assert.equal(isMediaUrlStale({ id: 1, mediaUrl: 'https://s3.local/a.png' }, NOW), true)
    assert.equal(isMediaUrlStale(null, NOW), false)
    assert.equal(isMediaUrlStale(undefined, NOW), false)
})

test('collectStaleMediaIds returns ids of stale media messages only', () => {
    const messages = [
        { id: 1, mediaUrl: '', content: 'text' },
        { id: 2, mediaUrl: 'https://s3.local/a.png', mediaUrlExpiresAt: at(-1000) },
        { id: 3, mediaUrl: 'https://s3.local/b.png', mediaUrlExpiresAt: at(5 * 60_000) },
        { id: 4, mediaUrl: 'https://s3.local/c.mp4' },
        { id: 5, mediaUrl: 'https://s3.local/d.pdf', mediaUrlExpiresAt: at(10 * 60_000) },
        { id: 6, mediaUrl: 'data:image/png;base64,abc' }
    ]

    assert.deepEqual(collectStaleMediaIds(messages, NOW), [2, 4])
    assert.deepEqual(collectStaleMediaIds([], NOW), [])
    assert.deepEqual(collectStaleMediaIds(undefined, NOW), [])
})

test('chunkIds splits ids into batches of at most 100', () => {
    const ids = Array.from({ length: 205 }, (_, index) => index + 1)
    const chunks = chunkIds(ids)

    assert.deepEqual(chunks.map((chunk) => chunk.length), [100, 100, 5])
    assert.equal(chunks[0][0], 1)
    assert.equal(chunks[2][0], 201)
    assert.deepEqual(chunkIds(ids, 2).length, 103)
    assert.deepEqual(chunkIds([1, 2, 3], 2), [[1, 2], [3]])
    assert.deepEqual(chunkIds([], 100), [])
    assert.deepEqual(chunkIds(undefined, 100), [])
})
