import test from 'node:test';
import assert from 'node:assert/strict';

import {
    ACCEPTED_UPLOAD_EXTENSIONS,
    resolveContentType,
    resolveMediaType,
    uploadFileToPresignedUrl
} from '../mediaUpload.js';

test('resolveMediaType returns Image for image content types', () => {
    assert.equal(resolveMediaType('image/jpeg'), 'Image');
    assert.equal(resolveMediaType('IMAGE/PNG'), 'Image');
});

test('resolveMediaType returns Video for video content types', () => {
    assert.equal(resolveMediaType('video/mp4'), 'Video');
});

test('resolveMediaType returns File for document and code content types', () => {
    assert.equal(resolveMediaType('application/pdf'), 'File');
    assert.equal(resolveMediaType('text/x-csharp'), 'File');
    assert.equal(resolveMediaType('text/csv'), 'File');
});

test('resolveMediaType returns null for empty content type', () => {
    assert.equal(resolveMediaType(''), null);
    assert.equal(resolveMediaType(null), null);
});

test('resolveContentType maps document and code extensions to canonical types', () => {
    assert.equal(resolveContentType({ name: 'report.pdf', type: '' }), 'application/pdf');
    assert.equal(
        resolveContentType({ name: 'hop-dong.DOCX', type: 'application/octet-stream' }),
        'application/vnd.openxmlformats-officedocument.wordprocessingml.document'
    );
    assert.equal(
        resolveContentType({ name: 'bao-cao.xlsx', type: '' }),
        'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'
    );
    assert.equal(resolveContentType({ name: 'data.csv', type: '' }), 'text/csv');
    assert.equal(resolveContentType({ name: 'Program.cs', type: '' }), 'text/x-csharp');
    assert.equal(resolveContentType({ name: 'index.html', type: '' }), 'text/html');
    assert.equal(resolveContentType({ name: 'app.py', type: '' }), 'text/x-python');
});

test('resolveContentType keeps image and video extensions canonical', () => {
    assert.equal(resolveContentType({ name: 'photo.JPG', type: '' }), 'image/jpeg');
    assert.equal(resolveContentType({ name: 'clip.mp4', type: '' }), 'video/mp4');
});

test('resolveContentType falls back to file.type for unknown extensions', () => {
    assert.equal(resolveContentType({ name: 'archive.zip', type: 'application/zip' }), 'application/zip');
    assert.equal(resolveContentType({ name: 'no-ext', type: '' }), '');
});

test('accepted extensions include documents and common code files', () => {
    const accepted = ACCEPTED_UPLOAD_EXTENSIONS.split(',');
    ['.pdf', '.docx', '.xlsx', '.csv', '.cs', '.html', '.js', '.ts', '.py', '.json', '.sql', '.md']
        .forEach((ext) => assert.ok(accepted.includes(ext), `missing ${ext}`));
});

test('uploadFileToPresignedUrl PUTs the file with the resolved content type', async () => {
    const calls = [];
    const fakeFetch = async (url, options) => {
        calls.push({ url, options });
        return { ok: true, status: 200 };
    };
    const file = { name: 'Program.cs', type: '', size: 3 };

    await uploadFileToPresignedUrl('https://storage.local/upload?sign=1', file, 'text/x-csharp', fakeFetch);

    assert.equal(calls.length, 1);
    assert.equal(calls[0].url, 'https://storage.local/upload?sign=1');
    assert.equal(calls[0].options.method, 'PUT');
    assert.deepEqual(calls[0].options.headers, { 'Content-Type': 'text/x-csharp' });
    assert.equal(calls[0].options.body, file);
});

test('uploadFileToPresignedUrl defaults to the file type when no content type is given', async () => {
    const calls = [];
    const fakeFetch = async (url, options) => {
        calls.push({ url, options });
        return { ok: true, status: 200 };
    };
    const file = { name: 'a.png', type: 'image/png', size: 3 };

    await uploadFileToPresignedUrl('https://storage.local/upload', file, undefined, fakeFetch);

    assert.deepEqual(calls[0].options.headers, { 'Content-Type': 'image/png' });
});

test('uploadFileToPresignedUrl throws when storage rejects the upload', async () => {
    const fakeFetch = async () => ({ ok: false, status: 403 });

    await assert.rejects(
        uploadFileToPresignedUrl('https://storage.local/upload', { type: 'image/png' }, 'image/png', fakeFetch),
        /Không thể tải file lên/
    );
});
