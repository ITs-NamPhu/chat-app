import React from 'react';

const FILTERS = [
    { value: 'group', label: 'Hội thoại nhóm' },
    { value: 'direct', label: 'Hội thoại đơn' },
    { value: 'stranger', label: 'Người lạ' }
];

const ConversationFilter = ({ value, onChange }) => {
    return (
        <div className="conv-filter">
            {FILTERS.map((option) => (
                <label key={option.value} className={`filter-option ${value === option.value ? 'selected' : ''}`}>
                    <input
                        type="radio"
                        name="conversation-filter"
                        value={option.value}
                        checked={value === option.value}
                        onChange={() => onChange(option.value)}
                    />
                    <span>{option.label}</span>
                </label>
            ))}
        </div>
    );
};

export default ConversationFilter;
