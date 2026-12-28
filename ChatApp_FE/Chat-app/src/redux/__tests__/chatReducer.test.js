import test from 'node:test'
import assert from 'node:assert/strict'

import { User_logout_success } from '../action/userAction.js'
import {
    fetchMessagesSuccess,
    fetchRecentSuccess,
    receiveMessage,
    searchMessagesSuccess,
    selectConversation,
    sendMessageSuccess,
    updateMediaUrls,
    upsertConversation
} from '../action/chatAction.js'
import chatReducer, { initialChatState } from '../reducer/chatReducer.js'

test('fetchRecentSuccess appends older conversations and stores cursor', () => {
    const first = chatReducer(
        initialChatState,
        fetchRecentSuccess({
            items: [{ id: 1, updateAt: '2026-01-02T00:00:00Z' }],
            meta: { nextCursorUpdatedAt: 'a', nextCursorConversationId: 1, hasMore: true }
        })
    )
    const second = chatReducer(
        first,
        fetchRecentSuccess({
            append: true,
            items: [{ id: 2, updateAt: '2026-01-01T00:00:00Z' }],
            meta: { nextCursorUpdatedAt: 'b', nextCursorConversationId: 2, hasMore: false }
        })
    )

    assert.deepEqual(second.conversations.map((item) => item.id), [1, 2])
    assert.equal(second.recentCursor.nextCursorConversationId, 2)
    assert.equal(second.recentCursor.hasMore, false)
})

test('fetchMessagesSuccess prepends older page and stores message cursor', () => {
    const first = chatReducer(
        initialChatState,
        fetchMessagesSuccess({
            conversationId: 7,
            items: [{ id: 3 }, { id: 2 }],
            meta: { nextCursorCreatedAt: 'a', nextCursorMessageId: 2, hasMore: true }
        })
    )
    const second = chatReducer(
        first,
        fetchMessagesSuccess({
            conversationId: 7,
            prepend: true,
            items: [{ id: 1 }],
            meta: { nextCursorCreatedAt: 'b', nextCursorMessageId: 1, hasMore: false }
        })
    )

    assert.deepEqual(second.messagesByConversation[7].items.map((item) => item.id), [1, 3, 2])
    assert.equal(second.messagesByConversation[7].cursor.nextCursorMessageId, 1)
    assert.equal(second.messagesByConversation[7].hasMore, false)
})

test('sendMessageSuccess appends a new message without duplicating it', () => {
    const first = chatReducer(
        initialChatState,
        fetchMessagesSuccess({
            conversationId: 7,
            items: [{ id: 1 }],
            meta: {}
        })
    )
    const appended = chatReducer(
        first,
        sendMessageSuccess({ conversationId: 7, message: { id: 2 } })
    )
    const deduped = chatReducer(
        appended,
        sendMessageSuccess({ conversationId: 7, message: { id: 2 } })
    )

    assert.deepEqual(deduped.messagesByConversation[7].items.map((item) => item.id), [1, 2])
})

test('sendMessageSuccess updates the matching conversation preview', () => {
    const withConversations = chatReducer(
        initialChatState,
        fetchRecentSuccess({
            items: [{ id: 7, lastMessage: { id: 1, content: 'old' } }],
            meta: {}
        })
    )
    const next = chatReducer(
        withConversations,
        sendMessageSuccess({
            conversationId: 7,
            message: { id: 2, senderId: 42, content: 'new', timestamp: '2026-01-02T03:04:05Z' }
        })
    )

    assert.equal(next.conversations[0].lastMessage.content, 'new')
})

test('selectConversation sets the active id and logout resets chat state', () => {
    const selected = chatReducer(initialChatState, selectConversation(7))
    assert.equal(selected.activeConversationId, 7)

    const reset = chatReducer(selected, { type: User_logout_success })
    assert.equal(reset.activeConversationId, null)
    assert.deepEqual(reset.conversations, [])
})

const liveMessage = (overrides = {}) => ({
    id: 2,
    conversationId: 7,
    senderId: 42,
    content: 'hello',
    timestamp: '2026-01-02T03:04:05Z',
    timeLabel: '10:04',
    me: false,
    ...overrides
})

test('receiveMessage appends a live message and dedupes the own echo', () => {
    const withConversation = chatReducer(
        initialChatState,
        fetchRecentSuccess({ items: [{ id: 7 }], meta: {} })
    )
    const withThread = chatReducer(
        withConversation,
        fetchMessagesSuccess({ conversationId: 7, items: [{ id: 1 }], meta: {} })
    )

    const appended = chatReducer(
        withThread,
        receiveMessage({ message: liveMessage({ id: 2 }) })
    )
    const deduped = chatReducer(
        appended,
        receiveMessage({ message: liveMessage({ id: 2 }) })
    )

    assert.deepEqual(deduped.messagesByConversation[7].items.map((item) => item.id), [1, 2])
})

test('sendMessageSuccess then receiveMessage keeps one copy of the own echo', () => {
    const withConversation = chatReducer(
        initialChatState,
        fetchRecentSuccess({ items: [{ id: 7, unread: 0 }], meta: {} })
    )
    const sent = chatReducer(
        withConversation,
        sendMessageSuccess({
            conversationId: 7,
            message: liveMessage({ id: 2, senderId: 99, me: true })
        })
    )
    const echoed = chatReducer(
        sent,
        receiveMessage({ message: liveMessage({ id: 2, senderId: 99, me: true }) })
    )

    assert.deepEqual(echoed.messagesByConversation[7].items.map((item) => item.id), [2])
    assert.equal(echoed.conversations[0].unread, 0)
})

test('receiveMessage keeps a live message that arrives during the initial fetch', () => {
    const withConversation = chatReducer(
        initialChatState,
        fetchRecentSuccess({ items: [{ id: 7 }], meta: {} })
    )
    const withLive = chatReducer(
        withConversation,
        receiveMessage({ message: liveMessage({ id: 4 }) })
    )
    const afterFetch = chatReducer(
        withLive,
        fetchMessagesSuccess({
            conversationId: 7,
            items: [{ id: 2 }, { id: 3 }],
            meta: {}
        })
    )

    assert.deepEqual(afterFetch.messagesByConversation[7].items.map((item) => item.id), [2, 3, 4])
})

test('receiveMessage updates the preview, moves the conversation to top, and increments unread', () => {
    const withConversations = chatReducer(
        initialChatState,
        fetchRecentSuccess({
            items: [
                { id: 8, unread: 0, lastMessage: { id: 10, content: 'old' } },
                { id: 7, unread: 0, lastMessage: { id: 1, content: 'older' } }
            ],
            meta: {}
        })
    )
    const next = chatReducer(
        withConversations,
        receiveMessage({ message: liveMessage({ id: 2, content: 'new' }) })
    )

    assert.deepEqual(next.conversations.map((item) => item.id), [7, 8])
    assert.equal(next.conversations[0].lastMessage.content, 'new')
    assert.equal(next.conversations[0].updateAt, '2026-01-02T03:04:05Z')
    assert.equal(next.conversations[0].unread, 1)
})

test('receiveMessage does not increment unread for the active conversation or own message', () => {
    const withConversations = chatReducer(
        initialChatState,
        fetchRecentSuccess({
            items: [{ id: 7, unread: 3, lastMessage: { id: 1, content: 'older' } }],
            meta: {}
        })
    )
    const active = chatReducer(withConversations, selectConversation(7))
    const incoming = chatReducer(
        active,
        receiveMessage({ message: liveMessage({ id: 2 }) })
    )
    const own = chatReducer(
        active,
        receiveMessage({ message: liveMessage({ id: 3, senderId: 99, me: true }) })
    )

    assert.equal(active.conversations[0].unread, 0)
    assert.equal(incoming.conversations[0].unread, 0)
    assert.equal(own.conversations[0].unread, 0)
})

test('receiveMessage does not increment unread twice for a duplicate live message', () => {
    const withConversations = chatReducer(
        initialChatState,
        fetchRecentSuccess({
            items: [{ id: 7, unread: 0, lastMessage: { id: 1, content: 'older' } }],
            meta: {}
        })
    )
    const first = chatReducer(
        withConversations,
        receiveMessage({ message: liveMessage({ id: 2, content: 'new' }) })
    )
    const duplicate = chatReducer(
        first,
        receiveMessage({ message: liveMessage({ id: 2, content: 'new' }) })
    )

    assert.equal(first.conversations[0].unread, 1)
    assert.equal(duplicate.conversations[0].unread, 1)
})

test('receiveMessage creates a placeholder conversation that is not in the recent list', () => {
    const next = chatReducer(
        initialChatState,
        receiveMessage({ message: liveMessage({ id: 2, conversationId: 99 }) })
    )

    assert.equal(next.conversations.length, 1)
    assert.equal(next.conversations[0].id, 99)
    assert.equal(next.conversations[0].unread, 1)
    assert.deepEqual(
        next.messagesByConversation[99].items.map((item) => item.id),
        [2]
    )
})

test('upsertConversation fills placeholder metadata without losing the live preview', () => {
    const live = chatReducer(
        initialChatState,
        receiveMessage({ message: liveMessage({ id: 2, conversationId: 99 }) })
    )
    const enriched = chatReducer(
        live,
        upsertConversation({
            conversation: {
                id: 99,
                name: 'Nguyen Van B',
                avatarUrl: '/avatars/b.png',
                isGroup: false,
                updateAt: '2026-01-02T03:04:00Z',
                unread: 0,
                lastMessage: null
            }
        })
    )

    const conversation = enriched.conversations[0]
    assert.equal(conversation.name, 'Nguyen Van B')
    assert.equal(conversation.avatarUrl, '/avatars/b.png')
    assert.equal(conversation.unread, 1)
    assert.equal(conversation.lastMessage.content, 'hello')
})

test('upsertConversation adds a conversation that is not present yet', () => {
    const next = chatReducer(
        initialChatState,
        upsertConversation({
            conversation: { id: 5, name: 'Group', avatarUrl: '/g.png', isGroup: true }
        })
    )

    assert.deepEqual(next.conversations.map((item) => item.id), [5])
    assert.equal(next.conversations[0].name, 'Group')
    assert.equal(next.conversations[0].isGroup, true)
})

test('updateMediaUrls refreshes matching media URLs in conversation and search results', () => {
    const withMessages = chatReducer(
        initialChatState,
        fetchMessagesSuccess({
            conversationId: 7,
            items: [
                { id: 1, mediaUrl: 'https://s3/old-1', mediaUrlExpiresAt: '2026-12-26T09:00:00Z', content: '' },
                { id: 2, mediaUrl: '', mediaUrlExpiresAt: '', content: 'text' },
                { id: 3, mediaUrl: 'https://s3/old-3', mediaUrlExpiresAt: '2026-12-26T09:00:00Z', content: '' }
            ],
            meta: {}
        })
    )
    const withSearch = chatReducer(
        withMessages,
        searchMessagesSuccess({
            conversationId: 7,
            keyword: 'a',
            items: [
                { id: 3, mediaUrl: 'https://s3/old-3', mediaUrlExpiresAt: '2026-12-26T09:00:00Z', content: 'a' },
                { id: 9, mediaUrl: 'https://s3/other', mediaUrlExpiresAt: '2026-12-26T09:00:00Z', content: 'a' }
            ],
            meta: { total: 2 }
        })
    )

    const updated = chatReducer(
        withSearch,
        updateMediaUrls({
            conversationId: 7,
            items: [
                { messageId: 1, mediaUrl: 'https://s3/new-1', mediaUrlExpiresAt: '2026-12-26T10:15:00Z' },
                { messageId: 3, mediaUrl: 'https://s3/new-3', mediaUrlExpiresAt: '2026-12-26T10:15:00Z' }
            ]
        })
    )

    const items = updated.messagesByConversation[7].items
    assert.equal(items[0].mediaUrl, 'https://s3/new-1')
    assert.equal(items[0].mediaUrlExpiresAt, '2026-12-26T10:15:00Z')
    assert.equal(items[1].mediaUrl, '')
    assert.equal(items[2].mediaUrl, 'https://s3/new-3')
    assert.equal(updated.search.results[0].mediaUrl, 'https://s3/new-3')
    assert.equal(updated.search.results[0].mediaUrlExpiresAt, '2026-12-26T10:15:00Z')
    assert.equal(updated.search.results[1].mediaUrl, 'https://s3/other')
})

test('updateMediaUrls leaves unrelated state unchanged', () => {
    const base = chatReducer(
        initialChatState,
        fetchMessagesSuccess({
            conversationId: 7,
            items: [{ id: 1, mediaUrl: 'https://s3/old', mediaUrlExpiresAt: '2026-12-26T09:00:00Z' }],
            meta: {}
        })
    )

    const unknownConversation = chatReducer(
        base,
        updateMediaUrls({
            conversationId: 99,
            items: [{ messageId: 1, mediaUrl: 'https://s3/new', mediaUrlExpiresAt: '2026-12-26T10:15:00Z' }]
        })
    )
    const noMatchingMessage = chatReducer(
        base,
        updateMediaUrls({
            conversationId: 7,
            items: [{ messageId: 404, mediaUrl: 'https://s3/new', mediaUrlExpiresAt: '2026-12-26T10:15:00Z' }]
        })
    )

    assert.equal(unknownConversation, base)
    assert.equal(noMatchingMessage, base)
    assert.equal(base.messagesByConversation[7].items[0].mediaUrl, 'https://s3/old')
})
