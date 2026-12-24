import React, { useEffect, useRef, useState } from 'react';
import ArchiveDrawer from '../ArchiveDrawer/ArchiveDrawer';
import AuthImage from '../../../Common/AuthImage';
import MessageSearch, { highlightText } from './MessageSearch';
import './ChatWindow.scss';

const ChatWindow = ({
    conversation,
    messages,
    loading,
    hasMore,
    hasMoreNewer = false,
    sending = false,
    typingText,
    searchState,
    onSendMessage,
    onLoadOlder,
    onLoadNewer,
    onSearchMessages,
    onJumpToMessage,
    onClearSearch,
    onSetSearchActiveIndex
}) => {
    const [inputText, setInputText] = useState('');
    const [drawerOpen, setDrawerOpen] = useState(false);

    // keyword search nhận từ MessageSearch để highlight trong danh sách tin nhắn.
    const [searchKeyword, setSearchKeyword] = useState('');
    // Vị trí của match đang được highlight trong danh sách matches.
    const [matchPos, setMatchPos] = useState(0);

    // Refs để scroll tới tin nhắn cuối cùng hoặc tin nhắn đang highlight.
    const msgsEndRef = useRef(null);
    const rowRefs = useRef([]);
    const lastMessageIdRef = useRef(null);
    const conversationIdRef = useRef(null);

    const normalizeKeyword = searchKeyword.trim().toLowerCase();
    const matches = normalizeKeyword
        ? messages.reduce((acc, message, idx) => {
            if ((message.content || '').toLowerCase().includes(normalizeKeyword))
                acc.push(idx);
            return acc;
        }, [])
        : [];

    // Đảm bảo matchPos luôn nằm trong phạm vi matches.
    const safeMatchPos = matchPos >= matches.length ? 0 : matchPos;

    // Vị trí của tin nhắn đang được highlight trong danh sách messages.
    const activeMatchIdx = matches.length > 0 ? matches[safeMatchPos] : -1;
    const lastMessage = messages[messages.length - 1];

    // Khi đổi cuộc trò chuyện thì reset keyword highlight cục bộ.
    useEffect(() => {
        if (conversationIdRef.current !== conversation.id) {
            setSearchKeyword('');
            setMatchPos(0);
        }
    }, [conversation.id]);

    // Tự động scroll tới match đang active hoặc tin nhắn mới nhất khi cần.
    useEffect(() => {
        if (activeMatchIdx !== -1 && rowRefs.current[activeMatchIdx]) {
            rowRefs.current[activeMatchIdx].scrollIntoView({ block: 'nearest', behavior: 'smooth' });
            return;
        }

        const conversationChanged = conversationIdRef.current !== conversation.id;
        const hasNewLastMessage = lastMessageIdRef.current !== lastMessage?.id;
        // Khi đổi cuộc trò chuyện hoặc có tin nhắn mới,
        // => tự động cuộn xuống cuối.
        if (conversationChanged || hasNewLastMessage) {
            msgsEndRef.current?.scrollIntoView({ behavior: 'smooth', block: 'end' });
        }

        conversationIdRef.current = conversation.id;
        lastMessageIdRef.current = lastMessage?.id;
    }, [conversation.id, lastMessage?.id, activeMatchIdx]);

    const handleSend = async (event) => {
        event.preventDefault();
        const trimmed = inputText.trim();
        if (!trimmed || sending) return;

        setInputText('');
        const sent = await onSendMessage(trimmed);
        if (!sent) setInputText(trimmed);
    };

    // Hàm scroll tới tin nhắn đã load trong danh sách hiện tại.
    const scrollToLoadedMessage = (messageId) => {
        const idx = messages.findIndex((m) => m.id === messageId);
        if (idx >= 0 && rowRefs.current[idx]) {
            rowRefs.current[idx].scrollIntoView({ block: 'center', behavior: 'smooth' });
            setMatchPos(Math.max(0, matches.indexOf(idx)));
            return true;
        }
        return false;
    };

    // Khi chọn một kết quả search: nhảy tới tin nhắn tương ứng.
    const handleJumpToMessage = async (messageId) => {
        const result = await onJumpToMessage?.(messageId);
        if (result?.ok) {
            // Đợi state messages cập nhật rồi mới scroll tới tin nhắn.
            setTimeout(() => scrollToLoadedMessage(messageId), 60);
        }
        return result;
    };

    const handleKeywordChange = (value) => {
        setSearchKeyword(value);
        setMatchPos(0);
    };

    return (
        <main className={`chat ${drawerOpen ? 'drawer-active' : ''}`}>
            <div className="head">
                <AuthImage
                    className="av"
                    src={conversation.avatarUrl}
                    alt={conversation.name}
                    fallback={conversation.isGroup
                        ? '/images/default-group-avatar.png'
                        : '/images/default-user-avatar.png'}
                />
                <div className="head-info">
                    <div className="title">{conversation.name}</div>
                    <div className="status">Đang hoạt động</div>
                </div>
                <div className="head-actions">
                    <MessageSearch
                        conversationId={conversation.id}
                        searchState={searchState}
                        onSearchMessages={onSearchMessages}
                        onClearSearch={onClearSearch}
                        onSetSearchActiveIndex={onSetSearchActiveIndex}
                        onJumpToMessage={handleJumpToMessage}
                        onKeywordChange={handleKeywordChange}
                    />
                    <button
                        type="button"
                        className={`icon-btn ${drawerOpen ? 'active' : ''}`}
                        title="Kho lưu trữ"
                        onClick={() => setDrawerOpen((prev) => !prev)}
                    >
                        ◫
                    </button>
                </div>

                <ArchiveDrawer
                    key={conversation.id}
                    isOpen={drawerOpen}
                    archive={conversation.archive}
                    onClose={() => setDrawerOpen(false)}
                />
            </div>

            <div className="msgs">
                {hasMore && (
                    <div className="load-older-wrap">
                        <button
                            type="button"
                            className="load-older"
                            onClick={onLoadOlder}
                            disabled={loading}
                        >
                            {loading ? 'Đang tải...' : 'Tải tin cũ hơn'}
                        </button>
                    </div>
                )}

                {messages.length === 0 && !loading && (
                    <div className="msgs-empty">Chưa có tin nhắn. Hãy gửi lời chào!</div>
                )}

                {messages.map((message, idx) => (
                    <div
                        key={message.id ?? idx}
                        ref={(element) => (rowRefs.current[idx] = element)}
                        className={`row ${message.me ? 'me' : ''}`}
                    >
                        {!message.me && (
                            <AuthImage
                                className="av"
                                src={conversation.isGroup
                                    ? (message.senderAvatarUrl || conversation.avatarUrl)
                                    : conversation.avatarUrl}
                                alt={conversation.isGroup ? (message.senderName || conversation.name) : conversation.name}
                            />
                        )}
                        <div
                            className={`bubble ${matches.includes(idx) ? 'match' : ''} ${idx === activeMatchIdx ? 'current-match' : ''}`}
                        >
                            {conversation.isGroup && !message.me && message.senderName && (
                                <span className="sender">{message.senderName}</span>
                            )}
                            {highlightText(message.content, searchKeyword)}
                            <span className="time">{message.timeLabel}</span>
                        </div>
                    </div>
                ))}

                {hasMoreNewer && (
                    <div className="load-older-wrap">
                        <button
                            type="button"
                            className="load-older"
                            onClick={onLoadNewer}
                            disabled={loading}
                        >
                            {loading ? 'Đang tải...' : 'Tải tin mới hơn'}
                        </button>
                    </div>
                )}
                <div ref={msgsEndRef} />
            </div>

            <div className="typing">{typingText}</div>

            <form className="input" onSubmit={handleSend}>
                <button type="button" className="icon">😊</button>
                <button type="button" className="icon">📎</button>
                <input
                    value={inputText}
                    onChange={(event) => setInputText(event.target.value)}
                    placeholder="Nhập tin nhắn..."
                    autoComplete="off"
                    disabled={sending}
                />
                <button type="submit" disabled={sending}>
                    {sending ? 'Đang gửi...' : 'Gửi'}
                </button>
            </form>
        </main>
    );
};

export default ChatWindow;
