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
import CreateLot from "./components/CreateLot.tsx";
import LotPage from "./components/LotPage.tsx";

function App() {
    const navigate = useNavigate();
    const { user, loading } = useProfile();

    let account;
    if (loading) {
        account = null;
    } else if (user) {
        account = (
            <>
            <Button variant="outline-primary" onClick={() => navigate('/Profile')}>
                {user.name} {user.surname}
            </Button>
            <Button variant="outline-primary" onClick={() => navigate('/CreateLot')}>
                Создать лот
            </Button>
                </>
        );
    } else {
        account = (
            <>
                <Button variant="outline-primary" onClick={() => navigate('/Login')}>
                    Вход
                </Button>
                <Button variant="primary" onClick={() => navigate('/Signup')}>
                    Регистрация
                </Button>
            </>
        );
    }
    return (
        <>
            <Navbar expand="lg" className="catalog-nav">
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
            <main className="catalog-page">
                <Routes>
                    <Route path="/" element={<HomePage />} />
                    <Route path="/Signup" element={<SignUp />} />
                    <Route path="/Login" element={<SignIn />} />
                    <Route path="/Profile" element={<ProfileContext />} />
                    <Route path="/CreateLot" element={<CreateLot />} />
                    <Route path="/Lot/:id" element={<LotPage />} />
                </Routes>
            </main>
        </>
    )
}

export default App
