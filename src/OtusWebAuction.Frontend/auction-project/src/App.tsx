import { NavLink, Route, Routes, useNavigate } from 'react-router'
import SignUp from './components/SignUp.tsx'
import HomePage from './components/HomePage.tsx'
import SignIn from './components/SignIn.tsx'
import Button from 'react-bootstrap/Button'
import Container from 'react-bootstrap/Container'
import Nav from 'react-bootstrap/Nav'
import Navbar from 'react-bootstrap/Navbar'
import ProfileContext from './components/ProfileContext.tsx';
import {useProfile} from './components/ProfileProvider.tsx';

function App() {
    const navigate = useNavigate();
    const { user, loading } = useProfile();

    let account;
    if (loading) {
        account = null;
    } else if (user) {
        account = (
            <Button variant="outline-primary" onClick={() => navigate('/profile')}>
                {user.name} {user.surname}
            </Button>
        );
    } else {
        account = (
            <>
                <Button variant="outline-primary" onClick={() => navigate('/login')}>
                    Вход
                </Button>
                <Button variant="primary" onClick={() => navigate('/signup')}>
                    Регистрация
                </Button>
            </>
        );
    }
    return (
        <>
            <Navbar expand="lg" className="bg-body-tertiary text-start">
                <Container>
                    <Navbar.Brand as={NavLink} to="/">Аукцион</Navbar.Brand>
                    <Navbar.Toggle aria-controls="main-navbar" />
                    <Navbar.Collapse id="main-navbar">
                        <Nav className="ms-auto gap-2">
                            {account}
                        </Nav>
                    </Navbar.Collapse>
                </Container>
            </Navbar>
            <Routes>
                <Route path="/" element={<HomePage />} />
                <Route path="/signup" element={<SignUp />} />
                <Route path="/login" element={<SignIn />} />
                <Route path="/profile" element={<ProfileContext />} />
            </Routes>
        </>
    )
}

export default App
