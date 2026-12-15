import React from 'react';
import { Outlet } from 'react-router-dom';
import Sidebar from './Sidebar/Sidebar';
import useSignalR from '../../hooks/useSignalR';
import './index.scss';

export default function MainLayout() {
    useSignalR();

    return (
        <div className="app-shell">
            <Sidebar />
            <div className="app-outlet">
                <Outlet />
            </div>
        </div>
    );
}
