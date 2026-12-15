import React from 'react';
const ConversationSearchBar = ({ value, onChange, onFocus, onKeyDown, onClear }) => {
    return (
        <div className="search">
            <input
                value={value}
                onChange={(event) => onChange(event.target.value)}
                onFocus={onFocus}
                onKeyDown={onKeyDown}
                placeholder="Tìm kiếm hội thoại"
            />
            {value && (
                <button
                    type="button"
                    className="search-clear"
                    aria-label="Xóa tìm kiếm"
                    onClick={onClear}
                >
                    ×
                </button>
            )}
        </div>
    );
};

export default ConversationSearchBar;
