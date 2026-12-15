import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useNavigate } from "react-router-dom";
import { TbLoaderQuarter } from "react-icons/tb";

import { postRegister } from '../../../services/apiCall'
import { toast } from 'react-toastify';

const Register = () => {
    const [username, setUsername] = useState('')
    const [email, setEmail] = useState('')
    const [password, setPassword] = useState('')
    const [fullName, setFullName] = useState('')

    const [processing, setProcessing] = useState(false)

    const navigate = useNavigate()

    const handleSubmit = async (event) => {
        event.preventDefault()
        setProcessing(true)

        const res = await postRegister({ username, email, password, fullName })
        if (res && res.ec === 0) {
            toast.success(res.em);
            setProcessing(false)
            navigate('/login')
        } else {
            toast.error(res.em);
            setProcessing(false)
        }
    }

    return (
        <>
            <form onSubmit={handleSubmit}>
                <div className="field">
                    <label htmlFor="email">Tài khoản</label>
                    <input
                        type="text"
                        value={username}
                        onChange={(e) => setUsername(e.target.value)}
                        placeholder="ban@example.com"
                        required
                    />
                </div>
                <div className="field">
                    <label htmlFor="email">Mật khẩu</label>
                    <input
                        type="password"
                        value={password}
                        onChange={(e) => setPassword(e.target.value)}
                        placeholder="••••••••"
                        required
                    />
                </div>
                <div className="field">
                    <label htmlFor="email">Họ và tên</label>
                    <input
                        type="text"
                        value={fullName}
                        onChange={(e) => setFullName(e.target.value)}
                        placeholder="Nguyễn Văn A"
                        required
                    />
                </div>
                <div className="field">
                    <label htmlFor="email">Email</label>
                    <input
                        type="email"
                        value={email}
                        onChange={(e) => setEmail(e.target.value)}
                        placeholder="ban@example.com"
                        required
                    />
                </div>
                <button type="submit" className="submit-btn" disabled={processing}>
                    {processing ? <TbLoaderQuarter /> : "Đăng ký"}
                </button>
            </form>
            <p className="signup">
                <Link to="/login">Về trang đăng nhập</Link>
            </p>
        </>
    )
}

export default Register;