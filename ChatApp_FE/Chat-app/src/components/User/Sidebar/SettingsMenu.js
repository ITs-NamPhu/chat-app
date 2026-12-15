import React from 'react';

const SettingsMenu = ({ isOpen, onSelect }) => {
    const menuItems = [
        { action: 'account', icon: '👤', label: 'Thông tin tài khoản' },
        { action: 'settings', icon: '⚙️', label: 'Cài đặt' },
        { type: 'divider', key: 'd1' },
        { action: 'data', icon: '🗄️', label: 'Dữ liệu', arrow: true },
        { action: 'language', icon: '🌐', label: 'Ngôn ngữ', arrow: true },
        { action: 'support', icon: '💬', label: 'Hỗ trợ', arrow: true },
        { type: 'divider', key: 'd2' },
        { action: 'logout', icon: '', label: 'Đăng xuất', danger: true }
    ];

    const handleClick = (action) => {
        if (onSelect) {
            onSelect(action);
        }
    };

    return (
        <div className={`settings-menu ${isOpen ? 'open' : ''}`} role="menu" aria-hidden={!isOpen}>
            {menuItems.map((item) => {
                if (item.type === 'divider') {
                    return <div className="settings-divider" key={item.key} />;
                }

                return (
                    <button
                        key={item.action}
                        type="button"
                        className={`settings-item ${item.danger ? 'danger' : ''}`}
                        data-action={item.action}
                        onClick={() => handleClick(item.action)}
                    >
                        <span className="s-icon">{item.icon}</span>
                        <span className="s-label">{item.label}</span>
                        {item.arrow && <span className="s-arrow">›</span>}
                    </button>
                );
            })}
        </div>
    );
};

export default SettingsMenu;
