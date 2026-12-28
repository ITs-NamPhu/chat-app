import { resolveAvatarUrl } from './assetUrl.js';

const pad = (value) => String(value).padStart(2, '0');

export const formatTime = (value) => {
    if (!value) return '';
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return '';

    const now = new Date();
    const sameDay =
        date.getFullYear() === now.getFullYear() &&
        date.getMonth() === now.getMonth() &&
        date.getDate() === now.getDate();

    if (sameDay) {
        return `${pad(date.getHours())}:${pad(date.getMinutes())}`;
    }

    return `${pad(date.getDate())}/${pad(date.getMonth() + 1)}`;
};

export const orderMessagesForDisplay = (items = []) => [...items].reverse();

const IMAGE_EXTENSIONS = /\.(jpe?g|png|gif|webp)$/i;
const VIDEO_EXTENSIONS = /\.(mp4|webm|mov)$/i;

// Phân loại media để render: ảnh, video hay file khác.
export const mediaKindFromFileName = (fileName = '') => {
    const name = String(fileName ?? '').split('?')[0];
    if (IMAGE_EXTENSIONS.test(name)) return 'image';
    if (VIDEO_EXTENSIONS.test(name)) return 'video';
    return 'file';
};

export const toMessageVM = (dto = {}, currentUserId) => {
    const mediaUrl = dto.mediaUrl ?? '';
    const originalFileName = dto.originalFileName ?? '';

    return {
        id: dto.id,
        conversationId: dto.conversationId,
        senderName: dto.senderName,
        senderAvatarUrl: resolveAvatarUrl(dto.senderAvatarUrl),
        senderId: dto.senderId,
        content: dto.content ?? '',
        mediaUrl,
        mediaUrlExpiresAt: dto.mediaUrlExpiresAt ?? '',
        originalFileName,
        mediaKind: mediaUrl
            ? mediaKindFromFileName(originalFileName || mediaUrl)
            : '',
        timestamp: dto.timestamp,
        timeLabel: formatTime(dto.timestamp),
        me: Number(dto.senderId) === Number(currentUserId)
    };
};

export const toConversationVM = (dto = {}) => ({
    id: dto.id,
    name: dto.name || 'Cuộc trò chuyện',
    avatarUrl: resolveAvatarUrl(dto.avatarUrl),
    isGroup: Boolean(dto.isGroup),
    updateAt: dto.updateAt,
    unread: dto.unreadCount ?? 0,
    lastMessage: dto.lastMessage
        ? {
            id: dto.lastMessage.id,
            senderId: dto.lastMessage.senderId,
            senderName: dto.lastMessage.senderName,
            content: dto.lastMessage.content ?? '',
            createdAt: dto.lastMessage.createdAt,
            timeLabel: formatTime(dto.lastMessage.createdAt)
        }
        : null
});

// Map item search hội thoại từ BE -> view model cho FE.
export const toSearchConversationVM = (dto = {}) => ({
    conversationId: dto.conversationId ?? dto.conversationID ?? null,
    userId: dto.userId ?? dto.userID ?? null,
    name: dto.name || 'Cuộc trò chuyện',
    avatarUrl: resolveAvatarUrl(dto.avatarUrl),
    isGroup: Boolean(dto.isGroup),
    // type dùng cho UI/logic click
    type: dto.userId != null ? 'stranger' : (dto.isGroup ? 'group' : 'direct')
});
