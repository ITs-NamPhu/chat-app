import test from 'node:test'
import assert from 'node:assert/strict'

import { resolveAvatarUrl, toBackendFilePath } from '../assetUrl.js'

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

test('toBackendFilePath returns the protected files path for relative URLs', () => {
    assert.equal(
        toBackendFilePath('/api/v1/files/avatars/a.png'),
        '/api/v1/files/avatars/a.png'
    )
})

test('toBackendFilePath returns the protected files path for absolute backend URLs', () => {
    assert.equal(
        toBackendFilePath('http://localhost:5002/api/v1/files/avatars/a.png'),
        '/api/v1/files/avatars/a.png'
    )
})

test('toBackendFilePath skips direct and non-files URLs', () => {
    assert.equal(toBackendFilePath('/images/default-user-avatar.png'), '')
    assert.equal(toBackendFilePath('/uploads/avatars/me.png'), '')
    assert.equal(toBackendFilePath('https://cdn.example.com/avatar.png'), '')
    assert.equal(toBackendFilePath('data:image/png;base64,abc'), '')
    assert.equal(toBackendFilePath('blob:http://localhost/abc'), '')
    assert.equal(toBackendFilePath(''), '')
})
