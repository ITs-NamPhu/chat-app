import React, { useEffect, useMemo, useRef, useState } from 'react';
import { TbFileText, TbMoodSmile, TbPaperclip, TbVideo } from 'react-icons/tb';
import ArchiveDrawer from '../ArchiveDrawer/ArchiveDrawer';
import AuthImage from '../../../Common/AuthImage';
import MessageSearch, { highlightText } from './MessageSearch';
import { useMediaUrlRefresh } from '../../../../hooks/useMediaUrlRefresh';
import { ACCEPTED_UPLOAD_EXTENSIONS } from '../../../../utils/mediaUpload';
import {
    buildFileInfo,
    buildVideoInfo,
    formatVideoDuration,
    groupMessagesForRender,
    isNearScrollBottom
} from '../../../../utils/messageLayout';
import './ChatWindow.scss';

// Tin nhắn video: trình phát kèm tên file, định dạng, thời lượng và giờ gửi.
const VideoMedia = ({ message, senderLabel, searchKeyword, isMatch, isCurrentMatch, onMediaReady, onMediaError, onMediaLoadSuccess }) => {
    const [duration, setDuration] = useState('');
    const displayName = message.originalFileName || 'Video';
    const infoSource = message.originalFileName || message.mediaUrl;

    return (
        <div className="media-shell video-shell">
            {senderLabel && <span className="sender">{senderLabel}</span>}
            <div className="video-card">
                <video
                    className="media-video"
                    src={message.mediaUrl}
                    controls
                    playsInline
                    preload="metadata"
                    onError={() => onMediaError?.(message)}
                    onLoadedMetadata={(event) => {
                        setDuration(formatVideoDuration(event.currentTarget.duration));
                        onMediaLoadSuccess?.(message);
                        onMediaReady?.();
                    }}
                />
                <div className="video-info">
                    <span className="video-icon" aria-hidden="true">
                        <TbVideo />
                    </span>
                    <div className="video-text">
                        <div className="video-name" title={displayName}>{displayName}</div>
                        <div className="video-meta">
                            {buildVideoInfo({ fileName: infoSource, duration })}
                        </div>
                    </div>
                    <span className="media-time">{message.timeLabel}</span>
                </div>
            </div>
            {message.content && (
                <div className={`media-caption ${isMatch ? 'match' : ''} ${isCurrentMatch ? 'current-match' : ''}`}>
                    {highlightText(message.content, searchKeyword)}
                </div>
            )}
        </div>
    );
};

// Tin nhắn tệp (pdf, docx, code...): thẻ tệp có tên, định dạng và giờ gửi.
const FileMedia = ({ message, senderLabel, searchKeyword, isMatch, isCurrentMatch, onOpen }) => {
    const displayName = message.originalFileName || 'Tệp đính kèm';
    const infoSource = message.originalFileName || message.mediaUrl;

    return (
        <div className="media-shell file-shell">
            {senderLabel && <span className="sender">{senderLabel}</span>}
            <a
                className="file-card"
                href={message.mediaUrl}
                target="_blank"
                rel="noreferrer"
                onClick={(event) => onOpen?.(event, message)}
            >
                <span className="file-icon" aria-hidden="true">
                    <TbFileText />
                </span>
                <span className="file-text">
                    <span className="file-name" title={displayName}>{displayName}</span>
                    <span className="file-meta">{buildFileInfo(infoSource)}</span>
                </span>
                <span className="media-time">{message.timeLabel}</span>
            </a>
            {message.content && (
                <div className={`media-caption ${isMatch ? 'match' : ''} ${isCurrentMatch ? 'current-match' : ''}`}>
                    {highlightText(message.content, searchKeyword)}
                </div>
            )}
        </div>
    );
};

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
    onSendMedia,
    onRefreshMediaUrls,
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
    const msgsRef = useRef(null);
    const msgsEndRef = useRef(null);
    const rowRefs = useRef([]);
    const pinnedToBottomRef = useRef(true);
    const lastMessageIdRef = useRef(null);
    const conversationIdRef = useRef(null);
    const fileInputRef = useRef(null);

    const {
        handleMediaError,
        handleMediaLoadSuccess,
        handleFileOpen
    } = useMediaUrlRefresh({
        conversationId: conversation.id,
        messages,
        refreshMediaUrls: onRefreshMediaUrls
    });

    // Luôn giữ danh sách bám đáy khi tin nhắn/ảnh/video mới xuất hiện,
    // trừ khi người dùng đã chủ động cuộn lên xem tin cũ.
    const scrollToBottom = () => {
        const element = msgsRef.current;
        if (!element) return;
        pinnedToBottomRef.current = true;
        element.scrollTop = element.scrollHeight;
    };

    const handleMsgsScroll = () => {
        if (msgsRef.current) {
            pinnedToBottomRef.current = isNearScrollBottom(msgsRef.current);
        }
    };

    // Ảnh/video mới load xong có thể làm chiều cao tin nhắn thay đổi:
    // nếu người dùng đang ở đáy (và không phải đang xem kết quả tìm kiếm) thì cuộn xuống đáy mới.
    const handleMediaReady = () => {
        if (activeMatchIdx !== -1) return;
        if (!pinnedToBottomRef.current || !msgsRef.current) return;
        msgsRef.current.scrollTop = msgsRef.current.scrollHeight;
    };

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

    // xử lý message có type(image, file, video)
    const rows = useMemo(() => groupMessagesForRender(messages), [messages]);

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
            scrollToBottom();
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

    // Mở hộp thoại chọn file khi bấm icon đính kèm.
    const handleAttachClick = () => {
        if (sending) return;
        fileInputRef.current?.click();
    };

    // Khi chọn file: gọi BE xin presign URL -> upload file -> gọi BE media tạo tin nhắn.
    const handleFileChange = async (event) => {
        const file = event.target.files?.[0];
        event.target.value = '';
        if (!file) return;

        await onSendMedia?.(file);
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

            <div className="msgs" ref={msgsRef} onScroll={handleMsgsScroll}>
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

                {rows.map((row) => {
                    // xử lý trường hợp image thì gom nhóm các image kế tiếp(nếu có) để hiển thị chung
                    if (row.type === 'image-group') {
                        const first = row.items[0].message;
                        const last = row.items[row.items.length - 1].message;
                        const captions = row.items.filter(({ message }) => Boolean(message.content));
                        const senderLabel = conversation.isGroup && !row.me ? first.senderName : '';

                        return (
                            <div
                                key={`image-group-${first.id ?? row.firstIndex}`}
                                className={`row media-row ${row.me ? 'me' : ''}`}
                            >
                                {!row.me && (
                                    <AuthImage
                                        className="av"
                                        src={conversation.isGroup
                                            ? (first.senderAvatarUrl || conversation.avatarUrl)
                                            : conversation.avatarUrl}
                                        alt={conversation.isGroup
                                            ? (first.senderName || conversation.name)
                                            : conversation.name}
                                    />
                                )}
                                <div className={`media-shell image-group--${row.variant}`}>
                                    {senderLabel && <span className="sender">{senderLabel}</span>}
                                    <div className="image-grid">
                                        {row.items.map(({ message, index }) => (
                                            <div
                                                key={message.id ?? index}
                                                ref={(element) => {
                                                    // Nếu ảnh có caption (nội dung tìm kiếm được) thì ref
                                                    // đặt ở caption để scroll tới đúng phần highlight.
                                                    if (!message.content) {
                                                        rowRefs.current[index] = element;
                                                    }
                                                }}
                                                className="image-tile"
                                            >
                                                <img
                                                    src={message.mediaUrl}
                                                    alt={message.originalFileName || 'Hình ảnh'}
                                                    loading="lazy"
                                                    onLoad={() => {
                                                        handleMediaLoadSuccess(message);
                                                        handleMediaReady();
                                                    }}
                                                    onError={() => {
                                                        handleMediaError(message);
                                                        handleMediaReady();
                                                    }}
                                                />
                                            </div>
                                        ))}
                                    </div>
                                    {captions.map(({ message, index }) => {
                                        const matched = matches.includes(index);
                                        const current = index === activeMatchIdx;
                                        return (
                                            <div
                                                key={message.id ?? index}
                                                ref={(element) => {
                                                    rowRefs.current[index] = element;
                                                }}
                                                className={`media-caption ${matched ? 'match' : ''} ${current ? 'current-match' : ''}`}
                                            >
                                                {highlightText(message.content, searchKeyword)}
                                            </div>
                                        );
                                    })}
                                    <div className="media-footer">
                                        <span className="media-time">{last.timeLabel}</span>
                                    </div>
                                </div>
                            </div>
                        );
                    }
                    // xử lý trường hợp mess là video
                    const { message, index } = row;
                    const matched = matches.includes(index);
                    const current = index === activeMatchIdx;
                    const senderLabel = conversation.isGroup && !message.me ? message.senderName : '';

                    if (message.mediaUrl && message.mediaKind === 'video') {
                        return (
                            <div
                                key={message.id ?? index}
                                ref={(element) => {
                                    rowRefs.current[index] = element;
                                }}
                                className={`row media-row ${message.me ? 'me' : ''}`}
                            >
                                {!message.me && (
                                    <AuthImage
                                        className="av"
                                        src={conversation.isGroup
                                            ? (message.senderAvatarUrl || conversation.avatarUrl)
                                            : conversation.avatarUrl}
                                        alt={conversation.isGroup
                                            ? (message.senderName || conversation.name)
                                            : conversation.name}
                                    />
                                )}
                                <VideoMedia
                                    message={message}
                                    senderLabel={senderLabel}
                                    searchKeyword={searchKeyword}
                                    isMatch={matched}
                                    isCurrentMatch={current}
                                    onMediaReady={handleMediaReady}
                                    onMediaError={handleMediaError}
                                    onMediaLoadSuccess={handleMediaLoadSuccess}
                                />
                            </div>
                        );
                    }

                    // trường hợp mess là file
                    if (message.mediaUrl && message.mediaKind === 'file') {
                        return (
                            <div
                                key={message.id ?? index}
                                ref={(element) => {
                                    rowRefs.current[index] = element;
                                }}
                                className={`row media-row ${message.me ? 'me' : ''}`}
                            >
                                {!message.me && (
                                    <AuthImage
                                        className="av"
                                        src={conversation.isGroup
                                            ? (message.senderAvatarUrl || conversation.avatarUrl)
                                            : conversation.avatarUrl}
                                        alt={conversation.isGroup
                                            ? (message.senderName || conversation.name)
                                            : conversation.name}
                                    />
                                )}
                                <FileMedia
                                    message={message}
                                    senderLabel={senderLabel}
                                    searchKeyword={searchKeyword}
                                    isMatch={matched}
                                    isCurrentMatch={current}
                                    onOpen={handleFileOpen}
                                />
                            </div>
                        );
                    }

                    // trường hợp mess là text
                    return (
                        <div
                            key={message.id ?? index}
                            ref={(element) => {
                                rowRefs.current[index] = element;
                            }}
                            className={`row ${message.me ? 'me' : ''}`}
                        >
                            {!message.me && (
                                <AuthImage
                                    className="av"
                                    src={conversation.isGroup
                                        ? (message.senderAvatarUrl || conversation.avatarUrl)
                                        : conversation.avatarUrl}
                                    alt={conversation.isGroup
                                        ? (message.senderName || conversation.name)
                                        : conversation.name}
                                />
                            )}
                            <div
                                className={`bubble ${matched ? 'match' : ''} ${current ? 'current-match' : ''}`}
                            >
                                {conversation.isGroup && !message.me && message.senderName && (
                                    <span className="sender">{message.senderName}</span>
                                )}
                                {message.content && highlightText(message.content, searchKeyword)}
                                <span className="time">{message.timeLabel}</span>
                            </div>
                        </div>
                    );
                })}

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
                <button
                    type="button"
                    className="icon"
                    title="Biểu cảm"
                    aria-label="Biểu cảm"
                >
                    <TbMoodSmile aria-hidden="true" />
                </button>
                <button
                    type="button"
                    className="icon"
                    title="Đính kèm file"
                    aria-label="Đính kèm file"
                    onClick={handleAttachClick}
                    disabled={sending}
                >
                    <TbPaperclip aria-hidden="true" />
                </button>
                <input
                    ref={fileInputRef}
                    className="file-input"
                    type="file"
                    accept={ACCEPTED_UPLOAD_EXTENSIONS}
                    onChange={handleFileChange}
                    disabled={sending}
                    aria-label="Chọn file để đính kèm"
                />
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
