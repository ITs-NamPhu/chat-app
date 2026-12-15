import React, { useState, useEffect, useRef } from 'react';
import './ArchiveDrawer.scss';

const PRESET_LABELS = {
    today: 'Hôm nay',
    '7d': '7 ngày qua',
    '30d': '30 ngày qua',
    month: 'Tháng này'
};

const toIso = (d) =>
    `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;

export default function ArchiveDrawer({ isOpen, archive, onClose }) {
    const [activeTab, setActiveTab] = useState('media');
    const [isSelecting, setIsSelecting] = useState(false);
    const [selectedIds, setSelectedIds] = useState(new Set());

    const [popOpen, setPopOpen] = useState(false);
    const [preset, setPreset] = useState('');
    const [fromDate, setFromDate] = useState('');
    const [toDate, setToDate] = useState('');

    const filterBarRef = useRef(null);

    useEffect(() => {
        const handleClickOutside = (e) => {
            if (popOpen && filterBarRef.current && !filterBarRef.current.contains(e.target)) {
                setPopOpen(false);
            }
        };
        document.addEventListener('click', handleClickOutside);
        return () => document.removeEventListener('click', handleClickOutside);
    }, [popOpen]);

    const applyPreset = (key) => {
        if (preset === key) {
            clearFilter();
            return;
        }
        const t = new Date();
        const today = toIso(t);
        setPreset(key);

        if (key === 'today') {
            setFromDate(today);
            setToDate(today);
        } else if (key === '7d') {
            const d = new Date(t);
            d.setDate(d.getDate() - 6);
            setFromDate(toIso(d));
            setToDate(today);
        } else if (key === '30d') {
            const d = new Date(t);
            d.setDate(d.getDate() - 29);
            setFromDate(toIso(d));
            setToDate(today);
        } else if (key === 'month') {
            setFromDate(`${t.getFullYear()}-${String(t.getMonth() + 1).padStart(2, '0')}-01`);
            setToDate(today);
        }
    };

    const clearFilter = () => {
        setPreset('');
        setFromDate('');
        setToDate('');
    };

    const passDate = (iso) => {
        if (!fromDate && !toDate) return true;
        if (fromDate && iso < fromDate) return false;
        if (toDate && iso > toDate) return false;
        return true;
    };

    const toggleSelectMode = () => {
        setIsSelecting((prev) => {
            if (prev) setSelectedIds(new Set());
            return !prev;
        });
    };

    const toggleMediaItem = (id) => {
        if (!isSelecting) return;
        setSelectedIds((prev) => {
            const next = new Set(prev);
            next.has(id) ? next.delete(id) : next.add(id);
            return next;
        });
    };

    const hasFilter = Boolean(fromDate || toDate || preset);
    const btnText = PRESET_LABELS[preset] || (hasFilter ? `${fromDate || '...'} → ${toDate || '...'}` : 'Ngày gửi');

    const filteredMedia = (archive?.media || []).filter((m) => passDate(m.isoDate));
    const groupedMedia = filteredMedia.reduce((acc, item) => {
        (acc[item.date] = acc[item.date] || []).push(item);
        return acc;
    }, {});

    const filteredFiles = (archive?.files || []).filter((f) => passDate(f.isoDate));
    const filteredLinks = (archive?.links || []).filter((l) => passDate(l.isoDate));

    return (
        <div className={`drawer ${isOpen ? 'open' : ''} ${isSelecting ? 'selecting' : ''}`}>
            <div className="drawer-head">
                <button type="button" className="icon-btn" onClick={onClose}>
                    ‹
                </button>
                <div className="drawer-title">Kho lưu trữ</div>
                <button type="button" className="drawer-action" onClick={toggleSelectMode}>
                    {isSelecting ? 'Xong' : 'Chọn'}
                </button>
            </div>

            <div className="tabs">
                <button
                    type="button"
                    className={`tab ${activeTab === 'media' ? 'active' : ''}`}
                    onClick={() => { setActiveTab('media'); setPopOpen(false); }}
                >
                    Ảnh/Video
                </button>
                <button
                    type="button"
                    className={`tab ${activeTab === 'files' ? 'active' : ''}`}
                    onClick={() => { setActiveTab('files'); setPopOpen(false); }}
                >
                    Files
                </button>
                <button
                    type="button"
                    className={`tab ${activeTab === 'links' ? 'active' : ''}`}
                    onClick={() => { setActiveTab('links'); setPopOpen(false); }}
                >
                    Links
                </button>
            </div>

            <div className="drawer-body">
                <div className="filter-bar" ref={filterBarRef}>
                    <button
                        type="button"
                        className={`date-btn ${hasFilter ? 'has-filter' : ''}`}
                        onClick={(e) => { e.stopPropagation(); setPopOpen((o) => !o); }}
                    >
                        {btnText} ⌄
                    </button>
                    {hasFilter && (
                        <button type="button" className="clear-btn" onClick={clearFilter}>
                            Xóa lọc
                        </button>
                    )}

                    {popOpen && (
                        <div className="popover open" onClick={(e) => e.stopPropagation()}>
                            <div className="pop-title">Gợi ý thời gian</div>
                            <div className="presets">
                                {Object.entries(PRESET_LABELS).map(([key, label]) => (
                                    <button
                                        key={key}
                                        type="button"
                                        className={`chip ${preset === key ? 'active' : ''}`}
                                        onClick={() => applyPreset(key)}
                                    >
                                        {label}
                                    </button>
                                ))}
                            </div>

                            <div className="pop-title">Chọn khoảng thời gian</div>
                            <div className="range">
                                <div>
                                    <label>Từ ngày</label>
                                    <input
                                        type="date"
                                        value={fromDate}
                                        onChange={(e) => { setPreset(''); setFromDate(e.target.value); }}
                                    />
                                </div>
                                <div>
                                    <label>Đến ngày</label>
                                    <input
                                        type="date"
                                        value={toDate}
                                        onChange={(e) => { setPreset(''); setToDate(e.target.value); }}
                                    />
                                </div>
                            </div>
                        </div>
                    )}
                </div>

                {activeTab === 'media' && (
                    Object.keys(groupedMedia).length > 0 ? (
                        Object.entries(groupedMedia).map(([dateLabel, items]) => (
                            <React.Fragment key={dateLabel}>
                                <div className="group-label">{dateLabel}</div>
                                <div className="media-grid">
                                    {items.map((m) => {
                                        const isSel = selectedIds.has(m.id);
                                        return (
                                            <div
                                                key={m.id}
                                                className={`media-item ${isSel ? 'selected' : ''}`}
                                                style={{ background: m.bg }}
                                                onClick={() => toggleMediaItem(m.id)}
                                            >
                                                {m.label}
                                                <span className="media-check">{isSel ? '✓' : ''}</span>
                                            </div>
                                        );
                                    })}
                                </div>
                            </React.Fragment>
                        ))
                    ) : (
                        <div className="empty">Không có ảnh/video phù hợp</div>
                    )
                )}

                {activeTab === 'files' && (
                    filteredFiles.length > 0 ? (
                        filteredFiles.map((f, idx) => (
                            <div key={idx} className="item-row">
                                <div className="item-ext">{f.name.split('.').pop().toUpperCase()}</div>
                                <div className="item-meta">
                                    <div className="item-name">{f.name}</div>
                                    <div className="item-sub">{f.size} · {f.date}</div>
                                </div>
                            </div>
                        ))
                    ) : (
                        <div className="empty">Không có file phù hợp</div>
                    )
                )}

                {activeTab === 'links' && (
                    filteredLinks.length > 0 ? (
                        filteredLinks.map((l, idx) => (
                            <a key={idx} className="item-row" href={l.url} target="_blank" rel="noreferrer">
                                <div className="item-ext">🔗</div>
                                <div className="item-meta">
                                    <div className="item-name">{l.title}</div>
                                    <div className="item-sub">{l.url} · {l.date}</div>
                                </div>
                            </a>
                        ))
                    ) : (
                        <div className="empty">Không có liên kết phù hợp</div>
                    )
                )}
            </div>
        </div>
    );
}