import React, { useCallback, useEffect, useState } from 'react';
import { toast } from 'react-toastify';

import { store } from '../../../../redux/store';
import ConversationList from '../ConversationList/ConversationList';
import ChatWindow from '../ChatWindow/ChatWindow';
import useChat, { CONVERSATION_PAGE_SIZE } from '../../../../hooks/useChat';
import './ChatPage.scss';

const ChatPage = () => {
    const {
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
    } = useChat();

    const {
        conversations,
        activeConversationId,
        messagesByConversation,
        loadingConversations,
        loadingMessages,
        recentCursor,
        sending,
        error,
        search,
        conversationSearch
    } = chat;

    const [visibleCount, setVisibleCount] = useState(CONVERSATION_PAGE_SIZE);

    useEffect(() => {
        loadRecent();
    }, [loadRecent]);

    useEffect(() => {
        if (!activeConversationId && conversations.length > 0) {
            openConversation(conversations[0].id);
        }
    }, [activeConversationId, conversations, openConversation]);

    useEffect(() => {
        if (error) {
            toast.error(error);
        }
    }, [error]);

    const activeConversation =
        conversations.find((conversation) => conversation.id === activeConversationId) || null;
    const activeSlice = activeConversationId
        ? messagesByConversation[activeConversationId]
        : null;

    const visibleConversations = conversations.slice(0, visibleCount);
    const canLoadMore = visibleCount < conversations.length || Boolean(recentCursor?.hasMore);

    const handleSendMessage = (text) => {
        if (!activeConversation) return null;
        return sendMessage(activeConversation.id, text);
    };

    const handleSendMedia = (file) => {
        if (!activeConversation) return null;
        return sendMediaMessage(activeConversation.id, file);
    };

    const handleLoadOlder = () => {
        if (activeConversation) {
            loadMessages(activeConversation.id, { older: true });
        }
    };

    const handleLoadNewer = () => {
        if (activeConversation) {
            loadMessages(activeConversation.id, { newer: true });
        }
    };

    const handleSearchMessages = (keyword, options) => {
        if (!activeConversation) return null;
        return searchConversationMessages(activeConversation.id, keyword, options);
    };

    const handleJumpToMessage = (messageId) => {
        if (!activeConversation) return null;
        return jumpToMessage(activeConversation.id, messageId);
    };

    // Search hội thoại (Enter). Kết quả được lưu vào Redux.
    const handleSearchConversations = (keyword, filter) => {
        return searchConversations(keyword, filter);
    };

    // Xóa search hội thoại -> hiển thị lại list conversations từ Redux.
    const handleClearConversationSearch = () => {
        clearConversationSearch();
    };

    // Click 1 kết quả search: chọn conv hoặc tạo direct với người lạ.
    const handleSelectSearchResult = async (item) => {
        const result = await openSearchedConversation(item);
        if (result && result.ok === false && result.error) {
            toast.error(result.error);
        }
    };

    const handleLoadMoreConversations = useCallback(async () => {
        if (loadingConversations) return;

        const items = store.getState().chat.conversations;
        const nextVisibleCount = visibleCount + CONVERSATION_PAGE_SIZE;

        // nếu list hiện tại có đủ số lượng để hiển thị thì chỉ cần tăng visibleCount lên
        if (items.length >= nextVisibleCount) {
            setVisibleCount(nextVisibleCount);
            return;
        }

        // nếu cursor đã hết thì up visibleCount = số lượng hiện tại trong list conv
        const hasMore = store.getState().chat.recentCursor?.hasMore;
        if (!hasMore) {
            setVisibleCount(items.length);
            return;
        }

        // nếu còn cursor thì load thêm conv từ server
        const lastLoadedItem = items[items.length - 1];
        if (!lastLoadedItem) return;

        const result = await loadRecent({
            append: true,
            cursorUpdatedAt: lastLoadedItem.updateAt,
            cursorConversationId: lastLoadedItem.id
        });

        if (result?.ok) {
            const mergedLength = store.getState().chat.conversations.length;
            setVisibleCount(Math.min(nextVisibleCount, mergedLength));
        }
    }, [loadingConversations, visibleCount, loadRecent]);

    return (
        <>
            <ConversationList
                conversations={visibleConversations}
                activeId={activeConversationId}
                currentUserId={currentUserId}
                loading={loadingConversations}
                hasMore={canLoadMore}
                conversationSearch={conversationSearch}
                onSelect={openConversation}
                onLoadMore={handleLoadMoreConversations}
                onSearch={handleSearchConversations}
                onClearSearch={handleClearConversationSearch}
                onSelectSearchResult={handleSelectSearchResult}
            />

            {activeConversation ? (
                <ChatWindow
                    conversation={activeConversation}
                    messages={activeSlice?.items || []}
                    loading={Boolean(loadingMessages?.[activeConversation.id])}
                    hasMore={Boolean(activeSlice?.hasMore)}
                    hasMoreNewer={Boolean(activeSlice?.hasMoreNewer)}
                    sending={Boolean(sending)}
                    typingText=""
                    searchState={search}
                    onSendMessage={handleSendMessage}
                    onSendMedia={handleSendMedia}
                    onRefreshMediaUrls={refreshMediaUrls}
                    onLoadOlder={handleLoadOlder}
                    onLoadNewer={handleLoadNewer}
                    onSearchMessages={handleSearchMessages}
                    onJumpToMessage={handleJumpToMessage}
                    onClearSearch={clearSearch}
                    onSetSearchActiveIndex={setActiveSearchIndex}
                />
            ) : (
                <main className="chat-empty">
                    {loadingConversations ? 'Đang tải hội thoại...' : 'Chọn một hội thoại để bắt đầu.'}
                </main>
            )}
        </>
    );
};

export default ChatPage;
