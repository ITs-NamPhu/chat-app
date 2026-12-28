// Gom các tin nhắn ảnh liên tiếp cùng người gửi thành một cụm để hiển thị dạng gallery.
// Kích thước cụm quyết định layout: 1 ảnh (lớn), 2 ảnh (2 cột), từ 3 ảnh (lưới tối đa 3 cột).
export const isImageMessage = (message) =>
    Boolean(message?.mediaUrl) && message?.mediaKind === 'image';

export const isVideoMessage = (message) =>
    Boolean(message?.mediaUrl) && message?.mediaKind === 'video';

const sameSender = (a, b) => {
    if (a?.senderId != null && b?.senderId != null) {
        return String(a.senderId) === String(b.senderId);
    }
    return Boolean(a?.me) === Boolean(b?.me);
};

export const imageGroupVariant = (size) => {
    if (size <= 1) return 'single';
    if (size === 2) return 'pair';
    return 'grid';
};

export const groupMessagesForRender = (messages = []) => {
    const rows = [];
    let index = 0;

    while (index < messages.length) {
        const message = messages[index];

        if (!isImageMessage(message)) {
            rows.push({ type: 'message', message, index });
            index += 1;
            continue;
        }

        const items = [{ message, index }];
        let next = index + 1;

        // nếu mess hiện tại là image
        // thì check các mess tiếp theo nếu là ảnh và cùng sender 
        // thì push vào list type: image-group
        while (
            next < messages.length &&
            isImageMessage(messages[next]) &&
            sameSender(message, messages[next])
        ) {
            items.push({ message: messages[next], index: next });
            next += 1;
        }

        rows.push({
            type: 'image-group',
            variant: imageGroupVariant(items.length),
            items,
            me: Boolean(message.me),
            firstIndex: index
        });
        index = next;
    }

    return rows;
};

const pad2 = (value) => String(value).padStart(2, '0');

export const formatVideoDuration = (seconds) => {
    const total = Number(seconds);
    if (!Number.isFinite(total) || total <= 0) return '';

    const rounded = Math.round(total);
    const hours = Math.floor(rounded / 3600);
    const minutes = Math.floor((rounded % 3600) / 60);
    const secs = rounded % 60;

    if (hours > 0) return `${hours}:${pad2(minutes)}:${pad2(secs)}`;
    return `${minutes}:${pad2(secs)}`;
};

export const getFileExtension = (fileName = '') => {
    const clean = String(fileName ?? '').split('?')[0].split('#')[0];
    const base = clean.slice(clean.lastIndexOf('/') + 1);
    const dot = base.lastIndexOf('.');
    return dot > 0 && dot < base.length - 1 ? base.slice(dot + 1).toLowerCase() : '';
};

export const getFileFormatLabel = (fileName = '') => getFileExtension(fileName).toUpperCase();

export const buildVideoInfo = ({ fileName = '', duration = '' } = {}) => {
    const format = getFileFormatLabel(fileName);
    return ['Video', format, duration].filter(Boolean).join(' · ');
};

export const buildFileInfo = (fileName = '') => {
    const format = getFileFormatLabel(fileName);
    return format ? `Tệp · ${format}` : 'Tệp đính kèm';
};

// Dùng để giữ danh sách tin nhắn bám đáy khi ảnh/video load xong làm chiều cao thay đổi.
export const isNearScrollBottom = (
    { scrollHeight = 0, scrollTop = 0, clientHeight = 0 } = {},
    threshold = 80
) => scrollHeight - scrollTop - clientHeight <= threshold;
