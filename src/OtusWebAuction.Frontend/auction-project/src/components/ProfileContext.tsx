import Container from "react-bootstrap/Container";
import Card from "react-bootstrap/Card";
import Button from "react-bootstrap/Button";
import {Navigate} from "react-router";
import {useProfile} from "./ProfileProvider.tsx";

function ProfileContext() {
    const { user, loading, error, logout } = useProfile();

    if (loading) {
        return null;
    }

    if (error !== null) {
        return <p>{error}</p>;
    }

    if (!user) {
        return <Navigate to="/login" replace />;
    }

    return (
        <Container className="py-4">
            <Card className="mx-auto" style={{ maxWidth: 480 }}>
                <Card.Body>
                    <Card.Title className="mb-4">Профиль</Card.Title>
                    <p className="mb-2"><strong>Имя:</strong> {user.name}</p>
                    <p className="mb-2"><strong>Фамилия:</strong> {user.surname}</p>
                    <p className="mb-2"><strong>Email:</strong> {user.email}</p>
                    <p className="mb-0"><strong>Роль:</strong> {user.role}</p>
                    <Button
                        className="mt-4"
                        variant="outline-secondary"
                        onClick={() => void logout()}>
                        Выход
                    </Button>
                </Card.Body>
            </Card>
        </Container>
    );
}

export default ProfileContext;