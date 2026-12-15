import test from 'node:test'
import assert from 'node:assert/strict'

import { toConversationVM, toMessageVM, orderMessagesForDisplay } from '../chatMapper.js'

test('toMessageVM marks own messages using string user id from redux', () => {
    const vm = toMessageVM(
        { id: 1, senderId: 42, content: 'hello', timestamp: '2026-01-02T03:04:05Z' },
        '42'
    )

    assert.equal(vm.id, 1)
    assert.equal(vm.content, 'hello')
    assert.equal(vm.me, true)
})

test('toMessageVM marks messages from other users as not mine', () => {
    const vm = toMessageVM(
        { id: 2, senderId: 7, content: 'hi', timestamp: '2026-01-02T03:04:05Z' },
        '42'
    )

    assert.equal(vm.me, false)
})

test('toMessageVM resolves the sender avatar for group chats', () => {
    const vm = toMessageVM(
        {
            id: 3,
            senderId: 7,
            senderName: 'Nguyễn Văn A',
            senderAvatarUrl: '/uploads/avatars/a.png',
            content: 'hi',
            timestamp: '2026-01-02T03:04:05Z'
        },
        '42'
    )

    assert.equal(vm.senderAvatarUrl, 'http://localhost:5002/uploads/avatars/a.png')
})

test('toConversationVM maps unread count and last message', () => {
    const vm = toConversationVM({
        id: 7,
        name: 'Team',
        avatarUrl: null,
        isGroup: true,
        updateAt: '2026-01-02T03:04:05Z',
        unreadCount: 3,
        lastMessage: { id: 9, senderId: 42, content: 'bye', createdAt: '2026-01-02T03:05:05Z' }
    })

    assert.equal(vm.unread, 3)
    assert.equal(vm.lastMessage.content, 'bye')
    assert.equal(vm.lastMessage.senderId, 42)
})

test('toConversationVM resolves the backend avatar path', () => {
    const vm = toConversationVM({
        id: 7,
        name: 'Team',
        avatarUrl: '/images/default-group-avatar.png'
    })

    assert.equal(vm.avatarUrl, 'http://localhost:5002/images/default-group-avatar.png')
})

test('orderMessagesForDisplay converts newest-first api order to oldest-first', () => {
    const ordered = orderMessagesForDisplay([{ id: 3 }, { id: 2 }, { id: 1 }])

    assert.deepEqual(ordered.map((message) => message.id), [1, 2, 3])
})
