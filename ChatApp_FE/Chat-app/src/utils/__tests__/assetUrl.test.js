import test from 'node:test'
import assert from 'node:assert/strict'

import { resolveAvatarUrl } from '../assetUrl.js'

test('resolveAvatarUrl prefixes relative backend paths with the API base URL', () => {
    assert.equal(
        resolveAvatarUrl('/images/default-user-avatar.png'),
        'http://localhost:5002/images/default-user-avatar.png'
    )
})

test('resolveAvatarUrl adds a leading slash to relative paths', () => {
    assert.equal(
        resolveAvatarUrl('uploads/avatars/me.png'),
        'http://localhost:5002/uploads/avatars/me.png'
    )
})

test('resolveAvatarUrl keeps absolute URLs unchanged', () => {
    assert.equal(
        resolveAvatarUrl('https://cdn.example.com/avatar.png'),
        'https://cdn.example.com/avatar.png'
    )
})

test('resolveAvatarUrl returns an empty string for missing values', () => {
    assert.equal(resolveAvatarUrl(null), '')
    assert.equal(resolveAvatarUrl(''), '')
})
