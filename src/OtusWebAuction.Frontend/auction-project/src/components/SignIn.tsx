import {type ChangeEvent, type SubmitEvent, useState} from 'react';
import { apiFetch } from '../api.ts';
import {isEmail} from './validation.ts';
import Form from 'react-bootstrap/Form';
import Button from 'react-bootstrap/Button';
import {useProfile, type ProfileData} from "./ProfileProvider.tsx";
import {useNavigate} from "react-router";

interface SignInState {
    email: string;
    password: string;
    error: string | null;
    emailError: string | null;
    passwordError: string | null;
}

function SignIn() {
    const { setUser } = useProfile();
    const navigate = useNavigate();
    const [state, setState] = useState<SignInState>({
        email: '',
        password: '',
        error: null,
        emailError: null,
        passwordError: null,
    });

    function handleChange(event: ChangeEvent<HTMLInputElement>) {
        const { name, value } = event.target;
        switch (name) {
            case 'email':
                setState(prev => ({
                    ...prev,
                    email: value,
                    emailError: value.trim() !== '' && !isEmail(value)
                        ? 'Введите корректный адрес электронной почты'
                        : null,
                }));
                break;
            case 'password':
                setState(prev => ({
                    ...prev,
                    password: value,
                    passwordError: value !== '' && value.length < 8
                        ? 'Пароль должен быть не короче 8 символов'
                        : null,
                }));
                break;
        }
    }

    async function handleSubmit(event: SubmitEvent<HTMLFormElement>): Promise<void>
    {
        event.preventDefault();
        try {
            const response = await apiFetch('/User/Login', {
                method: 'POST',
                body: JSON.stringify({
                    email: state.email,
                    password: state.password,
                }),
            });
            if (!response.ok) {
                const message: unknown = await response.json().catch(() => null);
                setState(prev => ({
                    ...prev,
                    error: typeof message === 'string' ? message : 'Не удалось Войти',
                }));
                return;
            }
            const body: { user: ProfileData } = await response.json();
            setUser(body.user);
            navigate('/');
        } catch {
            setState(prev => ({ ...prev, error: 'Сервер недоступен' }));
        }
    }

    return (
        <Form noValidate onSubmit={handleSubmit}>
            <Form.Group className="mb-3" controlId="form-email">
                <Form.Label>Email</Form.Label>
                <Form.Control
                    type="email"
                    name="email"
                    placeholder="john@example.com"
                    onChange={handleChange}
                    value={state.email}
                    isInvalid={state.emailError !== null}
                />
                <Form.Control.Feedback type="invalid">
                    {state.emailError}
                </Form.Control.Feedback>
            </Form.Group>
            <Form.Group className="mb-3" controlId="password">
                <Form.Label>Пароль</Form.Label>
                <Form.Control
                    type="password"
                    name="password"
                    onChange={handleChange}
                    value={state.password}
                    isInvalid={state.passwordError !== null}
                    required
                />
                <Form.Control.Feedback type="invalid">
                    {state.passwordError}
                </Form.Control.Feedback>
            </Form.Group>
            {state.error !== null && <p>{state.error}</p>}
            <Button variant="outline-secondary" type="button">Отмена</Button>{' '}
            <Button variant="primary" type="submit">Войти</Button>
        </Form>
    )
}

export default SignIn;
