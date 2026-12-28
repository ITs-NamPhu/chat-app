import { useCallback, useEffect, useMemo, useRef } from 'react';

import { createMediaUrlRefresher } from '../utils/mediaRefresh';
import { isMediaUrlStale } from '../utils/mediaUrl';

const AUTO_REFRESH_INTERVAL_MS = 60 * 1000;

// Tự ký lại presigned GET URL media khi cần:
// - mở/đổi hội thoại hoặc số tin nhắn thay đổi (gồm state cũ phục hồi từ localStorage)
// - tab quay lại foreground và định kỳ mỗi 60 giây (chỉ tin chưa load xong)
// - media lỗi tải (thử lại 1 lần cho tới khi load thành công)
// - bấm thẻ tệp khi URL đã hết hạn
export const useMediaUrlRefresh = ({ conversationId, messages, refreshMediaUrls }) => {
    const messagesRef = useRef(messages);
    useEffect(() => {
        messagesRef.current = messages;
    }, [messages]);

    const refresher = useMemo(
        () => createMediaUrlRefresher((ids) => {
            if (!refreshMediaUrls) {
                return Promise.resolve([]);
            }
            return refreshMediaUrls(conversationId, ids);
        }),
        [conversationId, refreshMediaUrls]
    );

    const refreshStale = useCallback(() => {
        if (!refreshMediaUrls || conversationId == null) {
            return Promise.resolve(new Map());
        }
        return refresher.refreshStale(messagesRef.current || []);
    }, [conversationId, refreshMediaUrls, refresher]);

    const messageCount = messages?.length ?? 0;

    useEffect(() => {
        void refreshStale();
    }, [refreshStale, messageCount]);

    useEffect(() => {
        if (conversationId == null) return undefined;

        const timer = setInterval(() => {
            void refreshStale();
        }, AUTO_REFRESH_INTERVAL_MS);

        const handleVisibilityChange = () => {
            if (document.visibilityState === 'visible') {
                void refreshStale();
            }
        };
        const handleFocus = () => {
            void refreshStale();
        };

        document.addEventListener('visibilitychange', handleVisibilityChange);
        window.addEventListener('focus', handleFocus);
        return () => {
            clearInterval(timer);
            document.removeEventListener('visibilitychange', handleVisibilityChange);
            window.removeEventListener('focus', handleFocus);
        };
    }, [conversationId, refreshStale]);

    const handleMediaError = useCallback((message) => {
        if (!refreshMediaUrls) return;
        void refresher.retryAfterError(message);
    }, [refreshMediaUrls, refresher]);

    const handleMediaLoadSuccess = useCallback((message) => {
        refresher.markLoaded(message?.id);
    }, [refresher]);

    const handleFileOpen = useCallback(async (event, message) => {
        if (!message || !refreshMediaUrls || !isMediaUrlStale(message)) {
            return;
        }
        event?.preventDefault?.();
        const refreshed = await refresher.requestIds([message.id]);
        const targetUrl = refreshed.get(message.id)?.mediaUrl || message.mediaUrl;
        if (targetUrl && typeof window !== 'undefined') {
            window.open(targetUrl, '_blank', 'noopener,noreferrer');
        }
    }, [refreshMediaUrls, refresher]);

    return { handleMediaError, handleMediaLoadSuccess, handleFileOpen };
};

export default useMediaUrlRefresh;
