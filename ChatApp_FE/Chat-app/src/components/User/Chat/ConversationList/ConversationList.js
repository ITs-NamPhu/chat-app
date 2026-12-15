import React, { useState } from 'react';
import ConversationSearchBar from './ConversationSearchBar';
import ConversationFilter from './ConversationFilter';
import ConversationListItem from './ConversationListItem';
import './ConversationList.scss';

const TYPE_LABEL = {
    group: 'Hội thoại nhóm',
    direct: 'Hội thoại đơn',
    stranger: 'Người lạ'
};

const ConversationList = ({
    conversations,
    activeId,
    currentUserId,
    loading,
    hasMore,
    conversationSearch,
    onSelect,
    onLoadMore,
    onSearch,
    onClearSearch,
    onSelectSearchResult
}) => {
    const [isSearchOpen, setSearchOpen] = useState(false);
    const [query, setQuery] = useState('');
    // Giữ filter đã chọn cho đến khi user đổi (không reset khi xóa search).
    const [filter, setFilter] = useState(conversationSearch?.filter || 'group');

    const searchItems = conversationSearch?.items || [];
    const searching = Boolean(conversationSearch?.loading);
    const isSearchingMode = query.trim().length > 0;

    const handleFocus = () => {
        setSearchOpen(true);
    };

    const handleKeyDown = (event) => {
        if (event.key === 'Enter') {
            event.preventDefault();
            onSearch(query, filter);
        }
    };

    // Đổi filter: chỉ cập nhật lựa chọn (giữ giá trị). Search khi user nhấn Enter.
    const handleFilterChange = (nextFilter) => {
        setFilter(nextFilter);
    };

    const handleClear = () => {
        setQuery('');
        onClearSearch();
    };

    const handleSelectSearchItem = (item) => {
        onSelectSearchResult(item);
    };

    // Chọn danh sách hiển thị: đang search thì dùng kết quả search, ngược lại dùng conversations.
    const listToRender = isSearchingMode ? searchItems : (conversations || []);
    const showEmpty = listToRender.length === 0;

    return (
        <section className="list">
            <ConversationSearchBar
                value={query}
                onChange={setQuery}
                onFocus={handleFocus}
                onKeyDown={handleKeyDown}
                onClear={handleClear}
            />

            {isSearchOpen && (
                <ConversationFilter value={filter} onChange={handleFilterChange} />
            )}

            <div className="convs">
                {isSearchingMode ? (
                    // Kết quả search từ Redux
                    listToRender.map((item) => (
                        <ConversationListItem
                            key={`${item.type}-${item.conversationId ?? item.userId}`}
                            item={item}
                            isActive={item.conversationId != null && item.conversationId === activeId}
                            currentUserId={currentUserId}
                            subText={TYPE_LABEL[item.type] || ''}
                            onClick={handleSelectSearchItem}
                        />
                    ))
                ) : (
                    // Danh sách hội thoại gốc từ Redux
                    listToRender.map((conversation) => (
                        <ConversationListItem
                            key={conversation.id}
                            item={conversation}
                            isActive={conversation.id === activeId}
                            currentUserId={currentUserId}
                            onClick={(c) => onSelect(c.id)}
                        />
                    ))
                )}

                {showEmpty && (
                    <div className="list-empty">
                        {isSearchingMode
                            ? (searching ? 'Đang tìm kiếm...' : 'Không tìm thấy kết quả phù hợp')
                            : (loading ? 'Đang tải hội thoại...' : 'Không có hội thoại phù hợp')}
                    </div>
                )}
            </div>

            {!isSearchingMode && hasMore && (
                <button
                    type="button"
                    className="load-more"
                    onClick={onLoadMore}
                    disabled={loading}
                >
                    {loading ? 'Đang tải...' : 'Tải thêm'}
                </button>
            )}
        </section>
    );
};

export default ConversationList;
