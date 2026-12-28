import React from 'react';
import AuthImage from '../../../Common/AuthImage';

const ConversationListItem = ({ item, isActive = false, currentUserId, subText, onClick }) => {
    const lastMessage = item.lastMessage;
    const mine = Number(lastMessage?.senderId) === Number(currentUserId);

    // Text dòng phụ: ưu tiên lastMessage, nếu không có thì dùng subText.
    const secondaryText = lastMessage
        ? `${mine ? 'Bạn: ' : ''}${lastMessage?.content || 'Chưa có tin nhắn'}`
        : (subText || '');

    const showMeta = Boolean(lastMessage?.timeLabel || item.unread > 0);

    return (
        <div
            className={`conv ${isActive ? 'active' : ''}`}
            onClick={() => onClick && onClick(item)}
        >
            <AuthImage
                className="av"
                src={item.avatarUrl}
                alt={item.name}
                fallback={item.isGroup
                    ? '/images/default-group-avatar.png'
                    : '/images/default-user-avatar.png'}
            />
            <div className="info">
                <div className="name">{item.name}</div>
                <div className="last">{secondaryText}</div>
            </div>
            {showMeta && (
                <div className="meta">
                    {lastMessage?.timeLabel || ''}
                    {item.unread > 0 && (
                        <>
                            <br />
                            <span className="badge">{item.unread}</span>
                        </>
                    )}
                </div>
            )}
        </div>
    );
};

export default ConversationListItem;
