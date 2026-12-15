import test from 'node:test'
import assert from 'node:assert/strict'

import { messageQueryParams, recentQueryParams } from '../chatQuery.js'

test('recentQueryParams omits an incomplete cursor pair', () => {
    assert.deepEqual(recentQueryParams({ limit: 10 }), { limit: 10 })
    assert.deepEqual(
        recentQueryParams({ limit: 10, cursorUpdatedAt: '2026-01-02T03:04:05Z' }),
        { limit: 10 }
    )
})

test('recentQueryParams keeps a complete cursor pair', () => {
    assert.deepEqual(
        recentQueryParams({
            limit: 10,
            cursorUpdatedAt: '2026-01-02T03:04:05Z',
            cursorConversationId: 5
        }),
        { limit: 10, cursorUpdatedAt: '2026-01-02T03:04:05Z', cursorConversationId: 5 }
    )
})

test('messageQueryParams omits an incomplete cursor pair', () => {
    assert.deepEqual(
        messageQueryParams({ limit: 20, cursorCreatedAt: '2026-01-02T03:04:05Z' }),
        { limit: 20 }
    )
})

test('messageQueryParams keeps a complete cursor pair', () => {
    assert.deepEqual(
        messageQueryParams({
            limit: 20,
            cursorCreatedAt: '2026-01-02T03:04:05Z',
            cursorMessageId: 9
        }),
        { limit: 20, cursorCreatedAt: '2026-01-02T03:04:05Z', cursorMessageId: 9 }
    )
})
