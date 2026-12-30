import Login from './components/Auth/Login/Login'
import Register from './components/Auth/Regis/Regis'
import IndexAuth from './components/Auth/IndexAuth'
import MainLayout from './components/User'
import ChatPage from './components/User/Chat/ChatPage/ChatPage'
import Profile from './components/User/Profile/Profile'

import { Suspense } from 'react'
import { Navigate, Routes, Route } from 'react-router-dom'
import { useSelector } from 'react-redux'
import { ToastContainer, Bounce } from "react-toastify";
import 'react-toastify/dist/ReactToastify.css';

const RequireAuth = ({ children }) => {
    const isAuthentication = useSelector((state) => state.user.isAuthentication)
    return isAuthentication ? children : <Navigate to="/login" replace />
}

const Layout = () => {
    return (
        <Suspense fallback={<div>Loading...</div>}>
            <Routes>
                <Route
                    element={(
                        <RequireAuth>
                            <MainLayout />
                        </RequireAuth>
                    )}
                >
                    <Route path="/" element={<Navigate to="/chat" replace />} />
                    <Route path="/chat" element={<ChatPage />} />
                    <Route path="/profile" element={<Profile />} />
                </Route>

                <Route element={<IndexAuth />}>
                    <Route path="/login" element={<Login />} />
                    <Route path="/register" element={<Register />} />
                </Route>

                <Route path="*" element={<Navigate to="/chat" replace />} />
            </Routes>

            <ToastContainer
                position="top-right"
                autoClose={5000}
                hideProgressBar={false}
                newestOnTop={false}
                closeOnClick={false}
                rtl={false}
                pauseOnFocusLoss
                draggable
                pauseOnHover
                theme="dark"
                transition={Bounce}
            />
        </Suspense>
    )
}

export default Layout;
