import { User_logout_success } from '../action/userAction.js';
import {
    FETCH_MESSAGES_ERROR,
    FETCH_MESSAGES_START,
    FETCH_MESSAGES_SUCCESS,
    FETCH_RECENT_ERROR,
    FETCH_RECENT_START,
    FETCH_RECENT_SUCCESS,
    RECEIVE_MESSAGE,
    UPDATE_MEDIA_URLS,
    RESET_CHAT,
    SELECT_CONVERSATION,
    SEND_MESSAGE_ERROR,
    SEND_MESSAGE_START,
    SEND_MESSAGE_SUCCESS,
    UPSERT_CONVERSATION,
    SEARCH_MESSAGES_START,
    SEARCH_MESSAGES_SUCCESS,
    SEARCH_MESSAGES_ERROR,
    CLEAR_SEARCH_MESSAGES,
    SET_SEARCH_ACTIVE_INDEX,
    SEARCH_CONVERSATIONS_START,
    SEARCH_CONVERSATIONS_SUCCESS,
    SEARCH_CONVERSATIONS_ERROR,
    CLEAR_SEARCH_CONVERSATIONS
} from '../action/chatAction.js';

import {
    emptyCursor,
    emptySearch,
    emptyConversationSearch,
    getConversationById,
    appendMessageUnique,
    mergeUniqueById,
    toTime,
    sortConversations,
    mergeConversations,
    lastMessageFrom,
    conversationStub,
    pickNewerLastMessage
} from '../../helps/ChatReducer/helper.js';

export const initialChatState = {
    conversations: [],
    recentCursor: emptyCursor(),
    activeConversationId: null,
    messagesByConversation: {},
    loadingConversations: false,
    loadingMessages: {},
    sending: false,
    error: null,
    search: emptySearch(),
    // Tìm kiếm hội thoại ở sidebar
    conversationSearch: emptyConversationSearch()
};



const chatReducer = (state = initialChatState, action) => {
    switch (action.type) {
        case FETCH_RECENT_START:
            return { ...state, loadingConversations: true, error: null };

        case FETCH_RECENT_SUCCESS: {
            const { items, meta = {}, append } = action.payload;
            return {
                ...state,
                conversations: append
                    ? mergeConversations(state.conversations, items)
                    : mergeConversations([], items),
                recentCursor: {
                    nextCursorUpdatedAt: meta.nextCursorUpdatedAt ?? null,
                    nextCursorConversationId: meta.nextCursorConversationId ?? null,
                    hasMore: Boolean(meta.hasMore)
                },
                loadingConversations: false
            };
        }

        case FETCH_RECENT_ERROR:
            return {
                ...state,
                loadingConversations: false,
                error: action.payload.error
            };

        case SELECT_CONVERSATION:
            return {
                ...state,
                activeConversationId: action.payload.conversationId,
                conversations: state.conversations.map((conversation) =>
                    conversation.id === action.payload.conversationId
                        ? { ...conversation, unread: 0 }
                        : conversation
                ),
                search: emptySearch()
            };

        case UPSERT_CONVERSATION: {
            const { conversation } = action.payload;
            if (!conversation || conversation.id == null) {
                return state;
            }

            const existing = state.conversations.find((item) => item.id === conversation.id);
            if (!existing) {
                return {
                    ...state,
                    conversations: sortConversations([conversation, ...state.conversations])
                };
            }

            // Merge metadata mới (name/avatar/...) nhưng không làm mất lastMessage/unread đang có.
            const merged = {
                ...existing,
                ...conversation,
                name: conversation.name || existing.name,
                avatarUrl: conversation.avatarUrl || existing.avatarUrl,
                updateAt: toTime(conversation.updateAt) > toTime(existing.updateAt)
                    ? conversation.updateAt
                    : existing.updateAt,
                lastMessage: pickNewerLastMessage(existing.lastMessage, conversation.lastMessage),
                unread: existing.unread ?? conversation.unread ?? 0
            };

            return {
                ...state,
                conversations: sortConversations([
                    merged,
                    ...state.conversations.filter((item) => item.id !== conversation.id)
                ])
            };
        }

        case FETCH_MESSAGES_START:
            return {
                ...state,
                loadingMessages: {
                    ...state.loadingMessages,
                    [action.payload.conversationId]: true
                }
            };

        case FETCH_MESSAGES_SUCCESS: {
            const { conversationId, items, meta = {}, replace = false, appendNewer = false } = action.payload;
            const current = getConversationById(state, conversationId);

            const nextItems = replace
                ? items
                : (appendNewer ? mergeUniqueById(current.items, items) : mergeUniqueById(items, current.items));

            return {
                ...state,
                messagesByConversation: {
                    ...state.messagesByConversation,
                    [conversationId]: {
                        items: nextItems,
                        cursor: {
                            nextCursorCreatedAt: (replace || !appendNewer)
                                ? (meta.nextCursorCreatedAt ?? null)
                                : (current.cursor?.nextCursorCreatedAt ?? null),
                            nextCursorMessageId: (replace || !appendNewer)
                                ? (meta.nextCursorMessageId ?? null)
                                : (current.cursor?.nextCursorMessageId ?? null),
                            nextCursorCreatedAtNewer: (replace || appendNewer)
                                ? (meta.nextCursorCreatedAtNewer ?? null)
                                : (current.cursor?.nextCursorCreatedAtNewer ?? null),
                            nextCursorMessageIdNewer: (replace || appendNewer)
                                ? (meta.nextCursorMessageIdNewer ?? null)
                                : (current.cursor?.nextCursorMessageIdNewer ?? null)
                        },
                        hasMore: (replace || !appendNewer)
                            ? Boolean(meta.hasMore)
                            : Boolean(current.hasMore),
                        hasMoreNewer: (replace || appendNewer)
                            ? Boolean(meta.hasMoreNewer)
                            : Boolean(current.hasMoreNewer),
                        loaded: true
                    }
                },
                loadingMessages: {
                    ...state.loadingMessages,
                    [conversationId]: false
                }
            };
        }
        case FETCH_MESSAGES_ERROR: {
            const { conversationId, error } = action.payload;
            return {
                ...state,
                loadingMessages: {
                    ...state.loadingMessages,
                    [conversationId]: false
                },
                error
            };
        }

        case RECEIVE_MESSAGE: {
            const { message } = action.payload;

            if (!message || message.id == null || message.conversationId == null) {
                return state;
            }

            const conversationId = message.conversationId;
            const current = getConversationById(state, conversationId);
            // nếu message đã tồn tại trong list thì không cần update gì cả
            if (current.items.some((item) => item.id === message.id)) {
                return state;
            }

            const isActive = state.activeConversationId === conversationId;
            const existing = state.conversations.find((conversation) => conversation.id === conversationId);
            const updated = existing
                ? {
                    ...existing,
                    updateAt: message.timestamp,
                    // Nếu đang mở conv hoặc tin của mình thì reset unread, ngược lại tăng unread.
                    unread: message.me || isActive
                        ? 0
                        : (existing.unread ?? 0) + 1,
                    lastMessage: lastMessageFrom(message)
                }
                : conversationStub(message, isActive);

            return {
                ...state,
                // thêm message vào list messagesByConversation, nếu chưa có slice thì tạo mới
                messagesByConversation: {
                    ...state.messagesByConversation,
                    [conversationId]: {
                        ...current,
                        items: appendMessageUnique(current.items, message)
                    }
                },
                // sort conv để đưa conv vừa nhận message lên đầu list
                conversations: sortConversations([
                    updated,
                    ...state.conversations.filter((conversation) => conversation.id !== conversationId)
                ])
            };
        }

        case UPDATE_MEDIA_URLS: {
            const { conversationId, items = [] } = action.payload;
            const updates = new Map();
            items.forEach((item) => {
                if (item && item.messageId != null && item.mediaUrl) {
                    updates.set(item.messageId, {
                        mediaUrl: item.mediaUrl,
                        mediaUrlExpiresAt: item.mediaUrlExpiresAt ?? ''
                    });
                }
            });
            if (updates.size === 0) {
                return state;
            }

            const applyUpdates = (list) => {
                if (!Array.isArray(list) || list.length === 0) {
                    return list;
                }
                let changed = false;
                const next = list.map((message) => {
                    const update = updates.get(message.id);
                    if (!update) {
                        return message;
                    }
                    if (
                        message.mediaUrl === update.mediaUrl &&
                        (message.mediaUrlExpiresAt ?? '') === update.mediaUrlExpiresAt
                    ) {
                        return message;
                    }
                    changed = true;
                    return {
                        ...message,
                        mediaUrl: update.mediaUrl,
                        mediaUrlExpiresAt: update.mediaUrlExpiresAt
                    };
                });
                return changed ? next : list;
            };

            const slice = state.messagesByConversation[conversationId];
            const nextItems = slice ? applyUpdates(slice.items) : null;
            const nextSearchResults = state.search?.conversationId === conversationId
                ? applyUpdates(state.search.results)
                : null;

            const itemsChanged = Boolean(slice) && nextItems !== slice.items;
            const searchChanged = nextSearchResults != null && nextSearchResults !== state.search.results;
            if (!itemsChanged && !searchChanged) {
                return state;
            }

            return {
                ...state,
                messagesByConversation: itemsChanged
                    ? {
                        ...state.messagesByConversation,
                        [conversationId]: {
                            ...slice,
                            items: nextItems
                        }
                    }
                    : state.messagesByConversation,
                search: searchChanged
                    ? { ...state.search, results: nextSearchResults }
                    : state.search
            };
        }

        case SEND_MESSAGE_START:
            return { ...state, sending: true, error: null };

        case SEND_MESSAGE_SUCCESS: {
            const { conversationId, message } = action.payload;
            const current = getConversationById(state, conversationId);
            return {
                ...state,
                sending: false,
                messagesByConversation: {
                    ...state.messagesByConversation,
                    [conversationId]: {
                        ...current,
                        items: appendMessageUnique(current.items, message),
                        loaded: true
                    }
                },
                conversations: state.conversations.map((conversation) =>
                    conversation.id === conversationId
                        ? {
                            ...conversation,
                            updateAt: message.timestamp,
                            lastMessage: lastMessageFrom(message)
                        }
                        : conversation
                )
            };
        }

        case SEND_MESSAGE_ERROR:
            return { ...state, sending: false, error: action.payload.error };

        case SEARCH_MESSAGES_START: {
            const { conversationId, keyword, append } = action.payload;
            return {
                ...state,
                search: {
                    ...(append ? state.search : emptySearch()),
                    query: keyword,
                    conversationId,
                    loading: true,
                    error: null,
                    activeIndex: append ? state.search.activeIndex : 0
                }
            };
        }

        case SEARCH_MESSAGES_SUCCESS: {
            const { conversationId, keyword, items = [], meta = {}, append } = action.payload;
            const merged = append ? [...(state.search.results || []), ...items] : items;
            const deduped = [];
            const seen = new Set();

            merged.forEach((item) => {
                if (item && item.id != null && !seen.has(item.id)) {
                    seen.add(item.id);
                    deduped.push(item);
                }
            });

            return {
                ...state,
                search: {
                    query: keyword,
                    conversationId,
                    results: deduped,
                    loading: false,
                    activeIndex: append ? state.search.activeIndex : 0,
                    total: meta.total ?? deduped.length,
                    hasMore: Boolean(meta.hasMore),
                    nextCursorCreatedAt: meta.nextCursorCreatedAt ?? null,
                    nextCursorMessageId: meta.nextCursorMessageId ?? null,
                    error: null
                }
            };
        }

        case SEARCH_MESSAGES_ERROR:
            return {
                ...state,
                search: {
                    ...state.search,
                    loading: false,
                    error: action.payload.error
                }
            };

        case SET_SEARCH_ACTIVE_INDEX:
            return {
                ...state,
                search: {
                    ...state.search,
                    activeIndex: action.payload.activeIndex
                }
            };

        case CLEAR_SEARCH_MESSAGES:
            return { ...state, search: emptySearch() };

        // --- Search hội thoại (sidebar) ---
        case SEARCH_CONVERSATIONS_START: {
            const { keyword, filter } = action.payload;
            return {
                ...state,
                conversationSearch: {
                    ...state.conversationSearch,
                    query: keyword,
                    filter: filter || state.conversationSearch.filter || 'group',
                    loading: true,
                    error: null
                }
            };
        }

        case SEARCH_CONVERSATIONS_SUCCESS: {
            const { keyword, filter, items = [] } = action.payload;
            return {
                ...state,
                conversationSearch: {
                    ...state.conversationSearch,
                    query: keyword,
                    filter: filter || state.conversationSearch.filter || 'group',
                    items,
                    loading: false,
                    error: null
                }
            };
        }

        case SEARCH_CONVERSATIONS_ERROR:
            return {
                ...state,
                conversationSearch: {
                    ...state.conversationSearch,
                    loading: false,
                    error: action.payload.error
                }
            };

        case CLEAR_SEARCH_CONVERSATIONS:
            return {
                ...state,
                conversationSearch: {
                    ...emptyConversationSearch(),
                    // giữ lại filter đã chọn cho đến khi user đổi (theo yêu cầu)
                    filter: state.conversationSearch.filter || 'group'
                }
            };

        case RESET_CHAT:
        case User_logout_success:
            return initialChatState;

        default:
            return state;
    }
};

export default chatReducer;

