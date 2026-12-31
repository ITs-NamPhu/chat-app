import React, { useEffect, useRef, useState } from 'react';
import { Button, Form, InputGroup, ListGroup, Spinner } from 'react-bootstrap';

// Hàm highlight từ khóa tìm kiếm trong đoạn text.
// Dùng chung cho dropdown kết quả và nội dung tin nhắn.
export const highlightText = (text, keyword = '') => {
    const q = String(keyword || '').trim();
    if (!q) return text;

    const escaped = q.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
    const parts = String(text ?? '').split(new RegExp(`(${escaped})`, 'gi'));

    return parts.map((part, index) =>
        part.toLowerCase() === q.toLowerCase() ? (
            <mark key={index} className="hl">{part}</mark>
        ) : (
            part
        )
    );
};

// Hàm cắt ngắn nội dung tin nhắn để hiển thị preview trong dropdown.
// Ưu tiên giữ đoạn có chứa từ khóa.
const buildSnippet = (text, keyword) => {
    const raw = String(text ?? '');
    const q = String(keyword || '').trim();
    if (!q) return raw;

    const idx = raw.toLowerCase().indexOf(q.toLowerCase());
    if (idx < 0) return raw.length > 90 ? `${raw.slice(0, 90)}...` : raw;

    const start = Math.max(0, idx - 28);
    const end = Math.min(raw.length, idx + q.length + 45);
    const prefix = start > 0 ? '...' : '';
    const suffix = end < raw.length ? '...' : '';
    return `${prefix}${raw.slice(start, end)}${suffix}`;
};


const MessageSearch = ({
    conversationId,
    searchState,
    onSearchMessages,
    onClearSearch,
    onSetSearchActiveIndex,
    onJumpToMessage,
    onKeywordChange
}) => {
    const [searchOpen, setSearchOpen] = useState(false);
    const [searchQuery, setSearchQuery] = useState('');
    const [jumpingMessageId, setJumpingMessageId] = useState(null);

    const searchTimerRef = useRef(null);
    const searchInputRef = useRef(null);

    // Lưu callback mới nhất để effect không bị chạy lặp khi props đổi identity.
    const onSearchMessagesRef = useRef(onSearchMessages);
    const onClearSearchRef = useRef(onClearSearch);
    const onKeywordChangeRef = useRef(onKeywordChange);

    const searchResults = searchState?.results || [];
    const searchLoading = Boolean(searchState?.loading);
    const searchTotal = searchState?.total ?? searchResults.length;
    const searchHasMore = Boolean(searchState?.hasMore);
    const searchActiveIndex = searchState?.activeIndex ?? 0;
    const keyword = searchQuery.trim();

    // Cập nhật ref callback mỗi lần render.
    useEffect(() => {
        onSearchMessagesRef.current = onSearchMessages;
        onClearSearchRef.current = onClearSearch;
        onKeywordChangeRef.current = onKeywordChange;
    });

    // Dọn timer khi component unmount để tránh gọi search sau khi đã đóng.
    useEffect(() => {
        return () => {
            if (searchTimerRef.current)
                clearTimeout(searchTimerRef.current);
        };
    }, []);

    // Khi đổi cuộc trò chuyện thì reset trạng thái search.
    useEffect(() => {
        setSearchOpen(false);
        setSearchQuery('');
        onKeywordChangeRef.current?.('');
        onClearSearchRef.current?.();
    }, [conversationId]);

    // Debounce search: đợi người dùng ngừng gõ rồi mới gọi API search.
    useEffect(() => {
        if (!searchOpen) return;
        if (searchTimerRef.current)
            clearTimeout(searchTimerRef.current);

        if (keyword.length < 2) {
            onClearSearchRef.current?.();
            return;
        }

        searchTimerRef.current = setTimeout(() => {
            onSearchMessagesRef.current?.(keyword, { append: false });
        }, 300);

        return () => {
            if (searchTimerRef.current)
                clearTimeout(searchTimerRef.current);
        };
    }, [keyword, searchOpen, conversationId]);

    // Hàm đóng panel search và reset dữ liệu liên quan.
    const closeSearch = () => {
        setSearchOpen(false);
        setSearchQuery('');
        onKeywordChange?.('');
        onClearSearch?.();
    };

    // Hàm đổi kết quả đang được chọn (lên/xuống).
    const moveActive = (delta) => {
        if (searchResults.length === 0)
            return;
        const next = (searchActiveIndex + delta + searchResults.length) % searchResults.length;
        onSetSearchActiveIndex?.(next);
    };

    // Hàm nhảy tới tin nhắn được chọn trong kết quả search.
    const handleJumpToResult = async (message) => {
        if (!message?.id) return;
        setJumpingMessageId(message.id);
        try {
            await onJumpToMessage?.(message.id);
        } finally {
            setJumpingMessageId(null);
        }
    };

    // Hàm xử lý phím tắt trong ô search (Esc, Enter, mũi tên).
    const handleSearchKeyDown = (event) => {
        if (event.key === 'Escape') {
            event.preventDefault();
            closeSearch();
            return;
        }
        if (event.key === 'ArrowDown') {
            event.preventDefault();
            moveActive(1);
            return;
        }
        if (event.key === 'ArrowUp') {
            event.preventDefault();
            moveActive(-1);
            return;
        }
        if (event.key === 'Enter') {
            event.preventDefault();
            const activeSearchResult = searchResults[searchActiveIndex];
            if (activeSearchResult) {
                handleJumpToResult(activeSearchResult);
            }
        }
    };

    // Hàm bật/tắt panel search từ nút icon.
    const handleToggleSearch = () => {
        if (searchOpen) {
            // Khi đóng thì reset query để tránh highlight cũ còn sót.
            setSearchOpen(false);
            setSearchQuery('');
            onKeywordChange?.('');
            onClearSearch?.();
            return;
        }
        setSearchOpen(true);
    };

    // Hàm cập nhật query khi người dùng gõ.
    const handleQueryChange = (event) => {
        const value = event.target.value;
        setSearchQuery(value);
        onKeywordChange?.(value);
    };

    const activeSearchResult = searchResults[searchActiveIndex];

    return (
        <>
            <button
                type="button"
                className={`icon-btn ${searchOpen ? 'active' : ''}`}
                title="Tìm kiếm tin nhắn"
                onClick={handleToggleSearch}
            >
                🔍
            </button>

            {searchOpen && (
                <div className="msg-search open">
                    <InputGroup size="sm" className="msg-search-input">
                        <Form.Control
                            ref={searchInputRef}
                            autoFocus
                            value={searchQuery}
                            onChange={handleQueryChange}
                            onKeyDown={handleSearchKeyDown}
                            placeholder="Tìm trong hội thoại..."
                        />
                        <Button
                            variant="outline-secondary"
                            type="button"
                            onClick={() => moveActive(-1)}
                            disabled={searchResults.length === 0}
                            title="Kết quả trước"
                        >
                            ▲
                        </Button>
                        <Button
                            variant="outline-secondary"
                            type="button"
                            onClick={() => moveActive(1)}
                            disabled={searchResults.length === 0}
                            title="Kết quả sau"
                        >
                            ▼
                        </Button>
                        <Button variant="outline-secondary" type="button" onClick={closeSearch} title="Đóng">
                            ✕
                        </Button>
                    </InputGroup>

                    <div className="search-meta">
                        {searchLoading ? <Spinner animation="border" size="sm" /> : null}
                        <span className="count">
                            {keyword.length < 2
                                ? 'Nhập tối thiểu 2 ký tự'
                                : `${searchResults.length}/${searchTotal || 0} kết quả`}
                        </span>
                    </div>

                    {keyword.length >= 2 && (
                        <div className="search-dropdown">
                            {!searchLoading && searchResults.length === 0 && (
                                <div className="search-empty">Không tìm thấy tin nhắn phù hợp.</div>
                            )}

                            {searchResults.length > 0 && (
                                <ListGroup variant="flush" className="search-results">
                                    {searchResults.map((message, index) => (
                                        <ListGroup.Item
                                            key={message.id ?? index}
                                            action
                                            active={index === searchActiveIndex}
                                            className="search-result-item"
                                            onClick={() => {
                                                onSetSearchActiveIndex?.(index);
                                                handleJumpToResult(message);
                                            }}
                                        >
                                            <div className="search-result-content">
                                                {highlightText(buildSnippet(message.content, keyword), keyword)}
                                            </div>
                                            <div className="search-result-time">
                                                {jumpingMessageId === message.id ? 'Đang mở...' : message.timeLabel}
                                            </div>
                                        </ListGroup.Item>
                                    ))}
                                </ListGroup>
                            )}

                            {searchHasMore && (
                                <div className="search-more">
                                    <Button
                                        variant="light"
                                        size="sm"
                                        type="button"
                                        disabled={searchLoading}
                                        onClick={() => onSearchMessages?.(keyword, { append: true })}
                                    >
                                        {searchLoading ? 'Đang tải...' : 'Tải thêm kết quả'}
                                    </Button>
                                </div>
                            )}
                        </div>
                    )}
                </div>
            )}
        </>
    );
};

export default MessageSearch;
