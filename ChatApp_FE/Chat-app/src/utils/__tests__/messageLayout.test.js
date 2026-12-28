import test from 'node:test';
import assert from 'node:assert/strict';

import {
    buildFileInfo,
    buildVideoInfo,
    formatVideoDuration,
    getFileExtension,
    getFileFormatLabel,
    groupMessagesForRender,
    imageGroupVariant,
    isNearScrollBottom
} from '../messageLayout.js';

const image = (id, senderId, overrides = {}) => ({
    id,
    senderId,
    me: false,
    content: '',
    mediaUrl: `https://s3.local/chat/1/image/${id}.png?sign=1`,
    originalFileName: `${id}.png`,
    mediaKind: 'image',
    timeLabel: '10:00',
    ...overrides
});

const text = (id, senderId, content = 'hi') => ({
    id,
    senderId,
    me: false,
    content,
    mediaUrl: '',
    originalFileName: '',
    mediaKind: '',
    timeLabel: '10:00'
});

const video = (id, senderId) => ({
    id,
    senderId,
    me: false,
    content: '',
    mediaUrl: `https://s3.local/chat/1/video/${id}.mp4?sign=1`,
    originalFileName: 'clip.mp4',
    mediaKind: 'video',
    timeLabel: '10:00'
});

test('imageGroupVariant picks single, pair and grid sizes', () => {
    assert.equal(imageGroupVariant(1), 'single');
    assert.equal(imageGroupVariant(2), 'pair');
    assert.equal(imageGroupVariant(3), 'grid');
    assert.equal(imageGroupVariant(6), 'grid');
});

test('groupMessagesForRender keeps a lone image as a single group', () => {
    const rows = groupMessagesForRender([image(1, 7)]);

    assert.equal(rows.length, 1);
    assert.equal(rows[0].type, 'image-group');
    assert.equal(rows[0].variant, 'single');
    assert.deepEqual(rows[0].items.map((item) => item.index), [0]);
});

test('groupMessagesForRender groups two consecutive images from the same sender', () => {
    const rows = groupMessagesForRender([image(1, 7), image(2, 7)]);

    assert.equal(rows.length, 1);
    assert.equal(rows[0].variant, 'pair');
    assert.deepEqual(rows[0].items.map((item) => item.message.id), [1, 2]);
    assert.deepEqual(rows[0].items.map((item) => item.index), [0, 1]);
});

test('groupMessagesForRender groups 3+ consecutive images for a 3-column grid', () => {
    const rows = groupMessagesForRender([
        image(1, 7),
        image(2, 7),
        image(3, 7),
        image(4, 7)
    ]);

    assert.equal(rows.length, 1);
    assert.equal(rows[0].variant, 'grid');
    assert.deepEqual(rows[0].items.map((item) => item.message.id), [1, 2, 3, 4]);
});

test('groupMessagesForRender splits groups on sender change and non-image messages', () => {
    const rows = groupMessagesForRender([
        image(1, 7),
        image(2, 7),
        text(3, 7, 'chen ngang'),
        image(4, 7),
        image(5, 42, { me: true })
    ]);

    assert.deepEqual(
        rows.map((row) => (row.type === 'image-group'
            ? `${row.variant}:${row.items.length}`
            : `text:${row.index}`)),
        ['pair:2', 'text:2', 'single:1', 'single:1']
    );
    assert.equal(rows[3].me, true);
});

test('groupMessagesForRender keeps video and file messages as regular rows', () => {
    const rows = groupMessagesForRender([video(1, 7), image(2, 7)]);

    assert.equal(rows[0].type, 'message');
    assert.equal(rows[0].message.mediaKind, 'video');
    assert.equal(rows[1].type, 'image-group');
});

test('formatVideoDuration formats seconds, minutes and hours', () => {
    assert.equal(formatVideoDuration(5.2), '0:05');
    assert.equal(formatVideoDuration(65), '1:05');
    assert.equal(formatVideoDuration(3723), '1:02:03');
    assert.equal(formatVideoDuration(0), '');
    assert.equal(formatVideoDuration(Number.NaN), '');
    assert.equal(formatVideoDuration(Infinity), '');
    assert.equal(formatVideoDuration(null), '');
});

test('file extension helpers handle names, urls, queries and missing extensions', () => {
    assert.equal(getFileExtension('clip.MP4'), 'mp4');
    assert.equal(getFileExtension('https://s3.local/chat/1/video/abc.webm?X-Amz=1'), 'webm');
    assert.equal(getFileExtension('no-ext'), '');
    assert.equal(getFileFormatLabel('bao-cao.pdf'), 'PDF');
    assert.equal(getFileFormatLabel(''), '');
});

test('buildVideoInfo includes type, format and duration when available', () => {
    assert.equal(
        buildVideoInfo({ fileName: 'clip.mp4', duration: '0:42' }),
        'Video · MP4 · 0:42'
    );
    assert.equal(buildVideoInfo({ fileName: 'clip.webm', duration: '' }), 'Video · WEBM');
    assert.equal(buildVideoInfo({ fileName: '', duration: '' }), 'Video');
});

test('buildFileInfo labels attachments with their format', () => {
    assert.equal(buildFileInfo('hop-dong.docx'), 'Tệp · DOCX');
    assert.equal(buildFileInfo('Program.cs'), 'Tệp · CS');
    assert.equal(buildFileInfo(''), 'Tệp đính kèm');
});

test('isNearScrollBottom detects whether the message list is pinned to the bottom', () => {
    assert.equal(isNearScrollBottom({ scrollHeight: 1000, scrollTop: 400, clientHeight: 600 }), true);
    assert.equal(isNearScrollBottom({ scrollHeight: 1000, scrollTop: 350, clientHeight: 600 }), true);
    assert.equal(isNearScrollBottom({ scrollHeight: 1000, scrollTop: 300, clientHeight: 600 }), false);
    assert.equal(isNearScrollBottom({ scrollHeight: 1500, scrollTop: 400, clientHeight: 600 }), false);
    assert.equal(isNearScrollBottom(), true);
});
