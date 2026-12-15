import { useState } from 'react'
import { Link } from 'react-router-dom'

import { TbLoaderQuarter } from "react-icons/tb";
import { useNavigate } from "react-router-dom";

import { useDispatch } from "react-redux";

import { toast } from 'react-toastify';
import { postLogin } from '../../../services/apiCall'
import { doLogin } from '../../../redux/action/userAction'

const Login = () => {
    const [username, setUsername] = useState('')
    const [password, setPassword] = useState('')
    const [remember, setRemember] = useState(false)
    const [showPassword, setShowPassword] = useState(false)
    const [processing, setProcessing] = useState(false)

    const navigate = useNavigate()
    const dispatch = useDispatch();


    const handleSubmit = async (event) => {
        event.preventDefault()
        setProcessing(true)

        const res = await postLogin({ username, password })
        if (res && res.ec === 0) {
            dispatch(doLogin(res))
            toast.success(res.em);

            setProcessing(false)
            navigate('/chat')
        } else {
            toast.error(res.em)
            setProcessing(false)
        }
    }

    return (
        <>
            <h1>Chào mừng trở lại 👋</h1>
            <p className="sub">Đăng nhập để tiếp tục trò chuyện cùng bạn bè.</p>

            <form onSubmit={handleSubmit}>
                <div className="field">
                    <label htmlFor="username">Tài khoản</label>
                    <input
                        type="text"
                        id="username"
                        value={username}
                        onChange={(e) => setUsername(e.target.value)}
                        placeholder="ban@example.com"
                        required
                    />
                </div>

                <div className="field">
                    <label htmlFor="password">Mật khẩu</label>
                    <div className="password-wrap">
                        <input
                            type={showPassword ? 'text' : 'password'}
                            id="password"
                            value={password}
                            onChange={(e) => setPassword(e.target.value)}
                            placeholder="••••••••"
                            required
                        />
                        <button
                            type="button"
                            className="toggle-pass"
                            onClick={() => setShowPassword((prev) => !prev)}
                            aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                        >
                            {showPassword ? 'Ẩn' : 'Hiện'}
                        </button>
                    </div>
                </div>

                <div className="row">
                    <label>
                        <input
                            type="checkbox"
                            checked={remember}
                            onChange={(e) => setRemember(e.target.checked)}
                        />{' '}
                        Ghi nhớ tôi
                    </label>
                    <a href="#forgot-password" onClick={(e) => e.preventDefault()}>
                        Quên mật khẩu?
                    </a>
                </div>

                <button
                    type="submit"
                    className="submit-btn"
                    disabled={processing}
                >
                    {processing === true && <TbLoaderQuarter size={20} />}
                    Đăng nhập
                </button>
            </form>

            <p className="signup">
                Chưa có tài khoản?{' '}
                <Link to="/register">Đăng ký ngay</Link>
            </p>
        </>
    )
}

export default Login