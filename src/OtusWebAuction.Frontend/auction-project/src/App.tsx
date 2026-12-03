import { Link, Route, Routes } from 'react-router'
import SignUp from './components/SignUp.tsx'
import HomePage from './components/HomePage.tsx'
import './App.css'
import SignIn from "@/components/SignIn.tsx";

function App() {
    return (
        <>
            <header className="topbar">
                <Link to="/">Аукцион</Link>
                <nav>
                    <Link to="/login">Вход</Link>
                    <Link to="/signup">Регистрация</Link>
                </nav>
            </header>
            <main>
                <Routes>
                    <Route path="/" element={<HomePage />} />
                    <Route path="/signup" element={<SignUp />} />
                    <Route path="/login" element={<SignIn/>} />
                </Routes>
            </main>
        </>
    )
}
export default App