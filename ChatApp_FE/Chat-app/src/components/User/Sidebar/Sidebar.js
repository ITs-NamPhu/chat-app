import React, { useEffect, useRef, useState } from 'react';
import { NavLink, useNavigate } from 'react-router-dom';
import { useDispatch, useSelector } from 'react-redux';
import { toast } from 'react-toastify';
import { resolveAvatarUrl } from '../../../utils/assetUrl';
import { postLogout } from '../../../services/apiCall';
import { doLogout } from '../../../redux/action/userAction';
import SettingsMenu from './SettingsMenu';
import './Sidebar.scss';

const Sidebar = () => {
    const fullName = useSelector((state) => state.user.account.fullName);
    const avatarUrl = useSelector((state) => state.user.account.avatarUrl);
    const [isSettingsOpen, setSettingsOpen] = useState(false);
    const navRef = useRef(null);
    const navigate = useNavigate();
    const dispatch = useDispatch();

    const toggleSettingsMenu = () => {
        setSettingsOpen(!isSettingsOpen);
    };

    // Đóng menu khi click ra ngoài sidebar.
    useEffect(() => {
        const handleClickOutside = (event) => {
            if (navRef.current && !navRef.current.contains(event.target)) {
                setSettingsOpen(false);
            }
        };

        document.addEventListener('mousedown', handleClickOutside);
        return () => {
            document.removeEventListener('mousedown', handleClickOutside);
        };
    }, []);

    // Đóng menu khi nhấn Escape.
    useEffect(() => {
        const handleKeyDown = (event) => {
            if (event.key === 'Escape') {
                setSettingsOpen(false);
            }
        };

        document.addEventListener('keydown', handleKeyDown);
        return () => {
            document.removeEventListener('keydown', handleKeyDown);
        };
    }, []);

    const handleLogout = async () => {
        try {
            await postLogout();
        } catch {
            // Vẫn cho logout phía client để tránh kẹt phiên.
        } finally {
            dispatch(doLogout());
            navigate('/login');
        }
    };

    const handleSelectSetting = async (action) => {
        setSettingsOpen(false);

        if (action === 'logout') {
            await handleLogout();
            return;
        }

        if (action === 'account') {
            navigate('/profile');
            return;
        }

        const labels = {
            settings: 'Cài đặt',
            data: 'Dữ liệu',
            language: 'Ngôn ngữ',
            support: 'Hỗ trợ'
        };

        const label = labels[action];
        if (label) {
            toast.info(`${label} đang được phát triển.`);
        }
    };

    return (
        <aside className="nav" ref={navRef}>
            <button
                type="button"
                className="avatar-btn"
                onClick={() => navigate('/profile')}
                title={fullName || 'Trang cá nhân'}
                aria-label="Trang cá nhân"
            >
                <img
                    className="avatar"
                    src={resolveAvatarUrl(avatarUrl)}
                    alt={fullName || 'Tài khoản'}
                    title={fullName || 'Tài khoản'}
                />
            </button>
            <NavLink to="/chat" className={({ isActive }) => `nav-btn ${isActive ? 'active' : ''}`} title="Tin nhắn">
                💬
            </NavLink>
            <NavLink to="/contacts" className={({ isActive }) => `nav-btn ${isActive ? 'active' : ''}`} title="Danh bạ">
                👥
            </NavLink>
            <NavLink to="/cloud" className={({ isActive }) => `nav-btn ${isActive ? 'active' : ''}`} title="Cloud">
                ☁️
            </NavLink>
            <div className="spacer" />

            <button
                type="button"
                id="btnSettings"
                className={`nav-btn ${isSettingsOpen ? 'active' : ''}`}
                title="Cài đặt"
                onClick={() => toggleSettingsMenu()}
                aria-haspopup="menu"
                aria-expanded={isSettingsOpen}
            >
                ⚙️
            </button>

            <SettingsMenu isOpen={isSettingsOpen} onSelect={handleSelectSetting} />
        </aside>
    );
}

export default Sidebar;


