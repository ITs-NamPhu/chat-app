import { useCallback, useRef } from 'react';
import { useDispatch, useSelector } from 'react-redux';

import { store } from '../redux/store';
import {
    fetchMessagesError,
    fetchMessagesStart,
    fetchMessagesSuccess,
    fetchRecentError,
    fetchRecentStart,
    fetchRecentSuccess,
    selectConversation,
    sendMessageError,
    sendMessageStart,
    sendMessageSuccess,
    updateMediaUrls,
    searchMessagesStart,
    searchMessagesSuccess,
    searchMessagesError,
    clearSearchMessages,
    setSearchActiveIndex,
    searchConversationsStart,
    searchConversationsSuccess,
    searchConversationsError,
    clearSearchConversations,
    upsertConversation
} from '../redux/action/chatAction';
import {
    getMessages,
    getRecentConversations,
    sendMessage as sendMessageApi,
    searchMessages as searchMessagesApi,
    getMessagesAround as getMessagesAroundApi,
    searchConversations as searchConversationsApi,
    createDirectConversation as createDirectConversationApi,
    getPresignedUploadUrl,
    confirmMediaMessage,
    refreshMediaUrls as refreshMediaUrlsApi
} from '../services/apiCall';
import { orderMessagesForDisplay, toConversationVM, toMessageVM, toSearchConversationVM } from '../utils/chatMapper';
import { createInFlightGuard } from '../utils/inFlightGuard';
import { resolveContentType, resolveMediaType, uploadFileToPresignedUrl } from '../utils/mediaUpload';

export const CONVERSATION_PAGE_SIZE = 10;
const MESSAGE_PAGE_SIZE = 20;
const chatRequestGuard = createInFlightGuard();

const errorText = (res, fallback) => res?.em || fallback;

const useChat = () => {
    const dispatch = useDispatch();
    const chat = useSelector((state) => state.chat);
    const currentUserId = useSelector((state) => state.user.account.userId);
    const searchReqRef = useRef(0);

    const loadRecent = useCallback(async ({
        append = false,
        cursorUpdatedAt,
        cursorConversationId
    } = {}) => {
        const cursor = store.getState().chat.recentCursor;
        const hasCursorOverride = cursorUpdatedAt != null && cursorConversationId != null;
        if (append && !hasCursorOverride && !cursor.hasMore) return { ok: false, skipped: true };

        const outcome = await chatRequestGuard.run('recent', async () => {
            dispatch(fetchRecentStart());
            try {
                const params = append
                    ? {
                        limit: CONVERSATION_PAGE_SIZE,
                        cursorUpdatedAt: hasCursorOverride ? cursorUpdatedAt : cursor.nextCursorUpdatedAt,
                        cursorConversationId: hasCursorOverride ? cursorConversationId : cursor.nextCursorConversationId
                    }
                    : { limit: CONVERSATION_PAGE_SIZE };

                const res = await getRecentConversations(params);
                if (res?.ec === 0) {
                    const items = (res.dt || []).map(toConversationVM);
                    dispatch(fetchRecentSuccess({
                        items,
                        meta: res.meta || {},
                        append
                    }));
                    return { ok: true, skipped: false, count: items.length };
                }

                dispatch(fetchRecentError(errorText(res, 'Không tải được danh sách hội thoại.')));
                return { ok: false, skipped: false };
            } catch (error) {
                dispatch(fetchRecentError(error?.message || 'Không tải được danh sách hội thoại.'));
                return { ok: false, skipped: false };
            }
        });

        return outcome.skipped ? { ok: false, skipped: true } : outcome.value;
    }, [dispatch]);

    const loadMessages = useCallback(async (conversationId, { older = false, newer = false } = {}) => {
        const slice = store.getState().chat.messagesByConversation[conversationId];
        if (older && (!slice || !slice.hasMore)) return { ok: false, skipped: true };
        if (newer && (!slice || !slice.hasMoreNewer || !slice.cursor?.nextCursorMessageIdNewer)) return { ok: false, skipped: true };

        return await chatRequestGuard.run(`messages:${conversationId}:${newer ? 'newer' : older ? 'older' : 'init'}`, async () => {
            dispatch(fetchMessagesStart(conversationId));
            try {
                const params = newer
                    ? {
                        limit: MESSAGE_PAGE_SIZE,
                        cursorCreatedAt: slice.cursor.nextCursorCreatedAtNewer,
                        cursorMessageId: slice.cursor.nextCursorMessageIdNewer,
                        direction: 'newer'
                    }
                    : older
                        ? {
                            limit: MESSAGE_PAGE_SIZE,
                            cursorCreatedAt: slice.cursor.nextCursorCreatedAt,
                            cursorMessageId: slice.cursor.nextCursorMessageId
                        }
                        : { limit: MESSAGE_PAGE_SIZE };

                const res = await getMessages(conversationId, params);
                if (res?.ec === 0) {
                    const items = orderMessagesForDisplay(res.dt || [])
                        .map((dto) => toMessageVM(dto, currentUserId));
                    dispatch(fetchMessagesSuccess({
                        conversationId,
                        items,
                        meta: res.meta || {},
                        prepend: older,
                        appendNewer: newer,
                        replace: !older && !newer
                    }));
                    return { ok: true };
                }

                dispatch(fetchMessagesError({
                    conversationId,
                    error: errorText(res, 'Không tải được tin nhắn.')
                }));
                return { ok: false };
            } catch (error) {
                dispatch(fetchMessagesError({
                    conversationId,
                    error: error?.message || 'Không tải được tin nhắn.'
                }));
                return { ok: false };
            }
        });
    }, [dispatch, currentUserId]);

    const openConversation = useCallback((conversationId) => {
        dispatch(selectConversation(conversationId));
        const slice = store.getState().chat.messagesByConversation[conversationId];
        if (!slice?.loaded) {
            loadMessages(conversationId);
        }
    }, [dispatch, loadMessages]);

    const sendMessage = useCallback(async (conversationId, content) => {
        const text = String(content ?? '').trim();
        if (!text) return null;

        const outcome = await chatRequestGuard.run(`send:${conversationId}`, async () => {
            dispatch(sendMessageStart());
            try {
                const res = await sendMessageApi(conversationId, { content: text });
                const dto = res?.dt && res.dt.id != null ? res.dt : res;
                if (!dto || dto.id == null) {
                    dispatch(sendMessageError(errorText(res, 'Không gửi được tin nhắn.')));
                    return null;
                }

                const message = toMessageVM(dto, currentUserId);
                dispatch(sendMessageSuccess({ conversationId, message }));
                return message;
            } catch (error) {
                dispatch(sendMessageError(error?.message || 'Không gửi được tin nhắn.'));
                return null;
            }
        });

        return outcome.skipped ? null : outcome.value;
    }, [dispatch, currentUserId]);

    // Gửi file đính kèm: xin presigned URL -> PUT file lên storage -> xác nhận tạo tin nhắn media.
    const sendMediaMessage = useCallback(async (conversationId, file, caption = '') => {
        if (!file) return null;

        const contentType = resolveContentType(file);
        const mediaType = resolveMediaType(contentType);
        if (!mediaType) {
            dispatch(sendMessageError('Định dạng file không được hỗ trợ.'));
            return null;
        }

        const outcome = await chatRequestGuard.run(`send:${conversationId}`, async () => {
            dispatch(sendMessageStart());
            try {
                const presignRes = await getPresignedUploadUrl(conversationId, {
                    fileName: file.name,
                    contentType,
                    fileSize: file.size
                });
                const uploadInfo = presignRes?.dt;
                if (presignRes?.ec !== 0 || !uploadInfo?.uploadUrl || !uploadInfo?.objectKey) {
                    dispatch(sendMessageError(errorText(presignRes, 'Không xin được URL tải file lên.')));
                    return null;
                }

                await uploadFileToPresignedUrl(uploadInfo.uploadUrl, file, contentType);

                const res = await confirmMediaMessage(conversationId, {
                    objectKey: uploadInfo.objectKey,
                    originalFileName: file.name,
                    contentType,
                    fileSize: file.size,
                    mediaType,
                    caption: caption || null
                });
                const dto = res?.dt && res.dt.id != null ? res.dt : null;
                if (res?.ec !== 0 || !dto) {
                    dispatch(sendMessageError(errorText(res, 'Không gửi được file đính kèm.')));
                    return null;
                }

                const message = toMessageVM(dto, currentUserId);
                dispatch(sendMessageSuccess({ conversationId, message }));
                return message;
            } catch (error) {
                dispatch(sendMessageError(error?.message || 'Không gửi được file đính kèm.'));
                return null;
            }
        });

        return outcome.skipped ? null : outcome.value;
    }, [dispatch, currentUserId]);

    // Xin ký lại presigned GET URL cho các tin nhắn media sắp/đã hết hạn.
    const refreshMediaUrls = useCallback(async (conversationId, messageIds = []) => {
        const ids = [...new Set(messageIds)].filter((id) => id != null);
        if (conversationId == null || ids.length === 0) return [];

        try {
            const res = await refreshMediaUrlsApi(conversationId, ids);
            if (res?.ec !== 0) return [];

            const items = (res.dt || [])
                .filter((item) => item?.messageId != null && item.mediaUrl)
                .map((item) => ({
                    messageId: item.messageId,
                    mediaUrl: item.mediaUrl,
                    mediaUrlExpiresAt: item.expiresAt ?? ''
                }));

            if (items.length > 0) {
                dispatch(updateMediaUrls({ conversationId, items }));
            }
            return items;
        } catch {
            return [];
        }
    }, [dispatch]);

    // Tìm kiếm hội thoại theo filter (gọi khi nhấn Enter).
    const searchConversations = useCallback(async (keyword, filter) => {
        const normalized = String(keyword ?? '').trim();
        if (!normalized) {
            dispatch(clearSearchConversations());
            return { ok: false, skipped: true };
        }

        const params = {
            keyWord: normalized,
            convName: filter === 'group',
            fullName: filter === 'direct',
            stranger: filter === 'stranger',
            limit: CONVERSATION_PAGE_SIZE
        };

        dispatch(searchConversationsStart({ keyword: normalized, filter }));
        try {
            const res = await searchConversationsApi(params);
            if (res?.ec === 0) {
                const items = (res.dt || []).map(toSearchConversationVM);
                dispatch(searchConversationsSuccess({ keyword: normalized, filter, items, meta: res.meta || {} }));
                return { ok: true };
            }
            dispatch(searchConversationsError({ error: errorText(res, 'Không tìm được hội thoại.') }));
            return { ok: false };
        } catch (error) {
            dispatch(searchConversationsError({ error: error?.message || 'Không tìm được hội thoại.' }));
            return { ok: false };
        }
    }, [dispatch]);

    // Xóa kết quả search hội thoại (hiển thị lại list conversations từ redux).
    const clearConversationSearch = useCallback(() => {
        dispatch(clearSearchConversations());
    }, [dispatch]);

    // Mở hội thoại từ kết quả search: nếu là stranger thì tạo/lấy direct conversation trước.
    const openSearchedConversation = useCallback(async (item) => {
        if (!item)
            return { ok: false };

        // Người lạ: gọi API tạo/lấy hội thoại direct rồi upsert vào redux.
        if (item.type === 'stranger') {
            if (!item.userId)
                return { ok: false };
            try {
                const res = await createDirectConversationApi(item.userId);
                if (res?.ec === 0 && res.dt) {
                    const conversation = toConversationVM(res.dt);
                    dispatch(upsertConversation({ conversation }));
                    dispatch(selectConversation(conversation.id));
                    const slice = store.getState().chat.messagesByConversation[conversation.id];
                    if (!slice?.loaded) {
                        loadMessages(conversation.id);
                    }
                    return { ok: true, conversationId: conversation.id };
                }
                return { ok: false, error: errorText(res, 'Không tạo được hội thoại.') };
            } catch (error) {
                return { ok: false, error: error?.message || 'Không tạo được hội thoại.' };
            }
        }

        // Group/direct đã có conversationId.
        if (item.conversationId) {
            openConversation(item.conversationId);
            return { ok: true, conversationId: item.conversationId };
        }

        return { ok: false };
    }, [dispatch, loadMessages, openConversation]);

    const searchConversationMessages = useCallback(async (conversationId, keyword, { append = false } = {}) => {
        const normalized = String(keyword ?? '').trim();
        if (normalized.length < 2) {
            dispatch(clearSearchMessages());
            return { ok: false, skipped: true };
        }

        const searchState = store.getState().chat.search;
        const cursorCreatedAt = append ? searchState.nextCursorCreatedAt : null;
        const cursorMessageId = append ? searchState.nextCursorMessageId : null;
        // trường hợp append nhưng hết data -> skip
        if (append && (!searchState.hasMore || searchState.conversationId !== conversationId)) {
            return { ok: false, skipped: true };
        }


        const reqId = ++searchReqRef.current;
        dispatch(searchMessagesStart({ conversationId, keyword: normalized, append }));
        try {
            const res = await searchMessagesApi(
                conversationId,
                {
                    keyword: normalized,
                    limit: MESSAGE_PAGE_SIZE,
                    cursorCreatedAt,
                    cursorMessageId
                }
            );

            if (reqId !== searchReqRef.current)
                return { ok: false, stale: true };

            if (res?.ec === 0) {
                const items = (res.dt || []).map((dto) => toMessageVM(dto, currentUserId));
                dispatch(searchMessagesSuccess({
                    conversationId,
                    keyword: normalized,
                    items,
                    meta: res.meta || {},
                    append
                }));
                return { ok: true };
            }
            dispatch(searchMessagesError({
                conversationId,
                error: errorText(res, 'Không tìm được tin nhắn.')
            }));
            return { ok: false };
        } catch (error) {
            if (reqId !== searchReqRef.current) return { ok: false, stale: true };
            dispatch(searchMessagesError({
                conversationId,
                error: error?.message || 'Không tìm được tin nhắn.'
            }));
            return { ok: false };
        }
    }, [dispatch, currentUserId]);

    const jumpToMessage = useCallback(async (conversationId, messageId) => {
        const slice = store.getState().chat.messagesByConversation[conversationId];
        const exists = slice?.items?.some((item) => item.id === messageId);
        if (exists)
            return { ok: true, jumped: true, local: true };

        const outcome = await chatRequestGuard.run(`around:${conversationId}:${messageId}`, async () => {
            dispatch(fetchMessagesStart(conversationId));
            try {
                const res = await getMessagesAroundApi(conversationId, messageId, { limit: MESSAGE_PAGE_SIZE });
                if (res?.ec === 0) {
                    const items = orderMessagesForDisplay(res.dt || [])
                        .map((dto) => toMessageVM(dto, currentUserId));
                    dispatch(fetchMessagesSuccess({
                        conversationId,
                        items,
                        meta: res.meta || {},
                        replace: true
                    }));
                    return { ok: true, jumped: true, targetMessageId: res.meta?.targetMessageId ?? messageId };
                }
                dispatch(fetchMessagesError({
                    conversationId,
                    error: errorText(res, 'Không tải được vị trí tin nhắn.')
                }));
                return { ok: false };
            } catch (error) {
                dispatch(fetchMessagesError({
                    conversationId,
                    error: error?.message || 'Không tải được vị trí tin nhắn.'
                }));
                return { ok: false };
            }
        });

        return outcome.skipped ? { ok: false, skipped: true } : outcome.value;
    }, [dispatch, currentUserId]);

    const clearSearch = useCallback(() => {
        dispatch(clearSearchMessages());
    }, [dispatch]);

    const setActiveSearchIndex = useCallback((index) => {
        dispatch(setSearchActiveIndex(index));
    }, [dispatch]);

    return {
        chat,
        currentUserId,
        loadRecent,
        loadMessages,
        openConversation,
        sendMessage,
        sendMediaMessage,
        refreshMediaUrls,
        searchConversations,
        clearConversationSearch,
        openSearchedConversation,
        searchConversationMessages,
        jumpToMessage,
        clearSearch,
        setActiveSearchIndex
    };
};

export default useChat;
