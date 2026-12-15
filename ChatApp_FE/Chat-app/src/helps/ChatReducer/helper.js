export const emptyCursor = () => ({
    nextCursorUpdatedAt: null,
    nextCursorConversationId: null,
    hasMore: false
});

export const emptySearch = () => ({
    query: '',
    conversationId: null,
    results: [],
    loading: false,
    activeIndex: 0,
    total: 0,
    hasMore: false,
    nextCursorCreatedAt: null,
    nextCursorMessageId: null,
    error: null
});

// State mặc định cho tìm kiếm hội thoại ở sidebar.
export const emptyConversationSearch = () => ({
    query: '',
    filter: 'group', // group | direct | stranger
    items: [],
    loading: false,
    error: null
});

export const getConversationById = (state, conversationId) =>
    state.messagesByConversation[conversationId] || {
        items: [],
        cursor: {
            nextCursorCreatedAt: null,
            nextCursorMessageId: null,
            nextCursorCreatedAtNewer: null,
            nextCursorMessageIdNewer: null
        },
        hasMore: false,
        hasMoreNewer: false,
        loaded: false
    };

export const appendMessageUnique = (items, message) =>
    items.some((item) => item.id === message.id) ? items : [...items, message];

export const mergeUniqueById = (items, extra) => {
    const seen = new Set(items.map((item) => item.id));
    const merged = [...items];

    extra.forEach((item) => {
        if (!seen.has(item.id)) {
            seen.add(item.id);
            merged.push(item);
        }
    });

    return merged;
};

export const toTime = (value) => {
    const time = new Date(value).getTime();
    return Number.isNaN(time) ? 0 : time;
};

export const sortConversations = (items) =>
    [...items].sort((a, b) => {
        const diff = toTime(b?.updateAt) - toTime(a?.updateAt);
        if (diff !== 0)
            return diff;
        return Number(b?.id ?? 0) - Number(a?.id ?? 0);
    });

export const mergeConversations = (existing, incoming) => {
    const list = new Map();

    existing.forEach((item) => {
        if (item && item.id != null)
            list.set(item.id, item);
    });

    incoming.forEach((item) => {
        if (!item || item.id == null)
            return;

        const prev = list.get(item.id);
        if (!prev) {
            list.set(item.id, item);
            return;
        }

        const preferIncoming = toTime(item.updateAt) >= toTime(prev.updateAt);
        const primary = preferIncoming ? item : prev;
        const secondary = preferIncoming ? prev : item;

        // thêm vào list ưu tiên `primary` (bản mới),
        // nếu thiếu thì lấy dữ phòng từ `secondary`(bản cũ)
        list.set(item.id, {
            ...secondary,
            ...primary,
            name: primary.name || secondary.name,
            avatarUrl: primary.avatarUrl || secondary.avatarUrl,
            lastMessage: primary.lastMessage ?? secondary.lastMessage ?? null
        });
    });

    return sortConversations([...list.values()]);
};

// hàm trả get lastMessage để show 
export const lastMessageFrom = (message) => ({
    id: message.id,
    senderId: message.senderId,
    senderName: message.senderName,
    content: message.content,
    createdAt: message.timestamp,
    timeLabel: message.timeLabel
});

// metadata của conversation khi chưa có trong list, 
// tạo mới conversation khi nhận message từ server
export const conversationStub = (message, isActive) => ({
    id: message.conversationId,
    name: 'Cuộc trò chuyện',
    avatarUrl: '',
    isGroup: false,
    updateAt: message.timestamp,
    unread: !message.me && !isActive ? 1 : 0,
    lastMessage: lastMessageFrom(message)
});

// lấy lastMessage mới nhất giữa 2 bản
export const pickNewerLastMessage = (current, incoming) => {
    // 1. Nếu hiện tại chưa có lastMessage (null hoặc undefined)
    // -> lấy `incoming`; nếu `incoming` cũng không có thì trả về `null`
    if (!current) return incoming ?? null;

    // 2. Nếu đã có `current` nhưng `incoming` không có (null hoặc undefined)
    // -> giữ nguyên `current` để không bị mất dữ liệu cũ
    if (!incoming) return current;

    // 3. Nếu cả hai đều có -> đổi `createdAt` sang millisecond bằng `toTime(...)`
    // Nếu `incoming` mới hơn hoặc bằng `current` thì lấy `incoming`, ngược lại giữ `current`
    return toTime(incoming.createdAt) >= toTime(current.createdAt) ? incoming : current;
};
