import './IndexAuth.scss'
import { Outlet } from 'react-router-dom'

const IndexAuth = () => {

    return (
        <div className="login-page">
            <div className="blob b1" aria-hidden="true"></div>
            <div className="blob b2" aria-hidden="true"></div>

            <main className="card">
                <section className="form-side">
                    <Outlet />
                </section>

                <aside className="image-side">
                    <svg className="logo" viewBox="0 0 200 200" xmlns="http://www.w3.org/2000/svg">
                        <defs>
                            <linearGradient id="g1" x1="0" y1="0" x2="1" y2="1">
                                <stop offset="0" stopColor="#8ec1ff" />
                                <stop offset="1" stopColor="#5b8def" />
                            </linearGradient>
                            <linearGradient id="g2" x1="0" y1="0" x2="1" y2="1">
                                <stop offset="0" stopColor="#ffc4de" />
                                <stop offset="1" stopColor="#f58bb8" />
                            </linearGradient>
                        </defs>
                        <path
                            d="M110 70h60a22 22 0 0 1 22 22v36a22 22 0 0 1-22 22h-8v24l-26-24h-26a22 22 0 0 1-22-22V92a22 22 0 0 1 22-22z"
                            fill="url(#g2)"
                        />
                        <path
                            d="M40 30h74a26 26 0 0 1 26 26v44a26 26 0 0 1-26 26H72l-30 28v-28h-2a26 26 0 0 1-26-26V56a26 26 0 0 1 26-26z"
                            fill="url(#g1)"
                        />
                        <circle cx="52" cy="78" r="8" fill="#fff" />
                        <circle cx="77" cy="78" r="8" fill="#fff" opacity=".85" />
                        <circle cx="102" cy="78" r="8" fill="#fff" opacity=".7" />
                    </svg>
                    <h2>Chatly</h2>
                    <p>
                        Nhắn tin thời gian thực,
                        <br />
                        kết nối mọi lúc mọi nơi.
                    </p>
                </aside>
            </main>
        </div>
    )
}

export default IndexAuth