import test from 'node:test'
import assert from 'node:assert/strict'

import { toConversationVM, toMessageVM, orderMessagesForDisplay, mediaKindFromFileName } from '../chatMapper.js'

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

test('toMessageVM maps media fields and classifies media kind', () => {
    const image = toMessageVM(
        {
            id: 4,
            senderId: 7,
            content: '',
            mediaUrl: 'https://s3.local/chat/1/image/a.png?X-Amz-Signature=abc',
            originalFileName: 'photo.png',
            timestamp: '2026-01-02T03:04:05Z'
        },
        '42'
    )
    const video = toMessageVM(
        {
            id: 5,
            senderId: 7,
            content: null,
            mediaUrl: 'https://s3.local/chat/1/video/b.mp4?X-Amz-Signature=abc',
            originalFileName: 'clip.mp4',
            timestamp: '2026-01-02T03:04:05Z'
        },
        '42'
    )

    assert.equal(image.mediaUrl, 'https://s3.local/chat/1/image/a.png?X-Amz-Signature=abc')
    assert.equal(image.mediaUrlExpiresAt, '')
    assert.equal(image.originalFileName, 'photo.png')
    assert.equal(image.mediaKind, 'image')
    assert.equal(video.mediaKind, 'video')
})

test('toMessageVM maps media URL expiry when the backend provides it', () => {
    const image = toMessageVM(
        {
            id: 4,
            senderId: 7,
            content: '',
            mediaUrl: 'https://s3.local/chat/1/image/a.png?X-Amz-Signature=abc',
            mediaUrlExpiresAt: '2026-12-26T10:15:00Z',
            originalFileName: 'photo.png',
            timestamp: '2026-12-26T10:00:00Z'
        },
        '42'
    )

    assert.equal(image.mediaUrlExpiresAt, '2026-12-26T10:15:00Z')
})

test('toMessageVM leaves media fields empty for text messages', () => {
    const vm = toMessageVM(
        { id: 6, senderId: 7, content: 'hello', timestamp: '2026-01-02T03:04:05Z' },
        '42'
    )

    assert.equal(vm.mediaUrl, '')
    assert.equal(vm.originalFileName, '')
    assert.equal(vm.mediaKind, '')
})

test('mediaKindFromFileName falls back to file for unknown extensions', () => {
    assert.equal(mediaKindFromFileName('report.pdf'), 'file')
    assert.equal(mediaKindFromFileName(''), 'file')
    assert.equal(mediaKindFromFileName('https://s3.local/a.webp?x=1'), 'image')
})
