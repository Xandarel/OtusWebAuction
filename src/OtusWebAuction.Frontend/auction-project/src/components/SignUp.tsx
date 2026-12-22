import {type ChangeEvent, type SubmitEvent, useState} from 'react';
import {apiFetch, readErrorMessage, readFieldErrors} from '../api.ts';
import { isEmail } from './validation.ts';
import Form from 'react-bootstrap/Form';
import Button from 'react-bootstrap/Button';
import {useNavigate} from 'react-router';
import {useProfile, type ProfileData} from './ProfileProvider.tsx';
import Alert from 'react-bootstrap/Alert';

interface SignUpState {
    name: string;
    surname: string;
    email: string;
    password: string;
    error: string | null;
    emailError: string | null;
    passwordError: string | null;
    nameError: string | null;
    surnameError: string | null;
}

function SignUp() {
    const { setUser } = useProfile();
    const navigate = useNavigate();
    const [state, setState] = useState<SignUpState>({
        name: '',
        surname: '',
        email: '',
        password: '',
        error: null,
        emailError: null,
        passwordError: null,
        nameError: null,
        surnameError: null,
    });

    function handleChange(event: ChangeEvent<HTMLInputElement>) {
        const { name, value } = event.target;
        switch (name) {
            case 'name':
                setState(prev => ({ ...prev, name: value, nameError: null }));
                break;
            case 'surname':
                setState(prev => ({ ...prev, surname: value, surnameError: null }));
                break;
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

    async function handleSubmit(event: SubmitEvent<HTMLFormElement>): Promise<void> {
        event.preventDefault();
        const emailError = !isEmail(state.email)
            ? 'Введите корректный адрес электронной почты'
            : null;
        const passwordError = state.password.length < 8
            ? 'Пароль должен быть не короче 8 символов'
            : null;
        setState(prev => ({ ...prev, error: null, nameError: null, surnameError: null, emailError, passwordError }));
        if (emailError !== null || passwordError !== null) {
            return;
        }

        try {
            const response = await apiFetch('/User/RegisterUser', {
                method: 'POST',
                body: JSON.stringify({
                    name: state.name,
                    surname: state.surname,
                    email: state.email,
                    password: state.password,
                }),
            });
            if (!response.ok) {
                const fields = await readFieldErrors(response);
                if (fields !== null) {
                    const { name, surname, email, password } = fields;
                    const known = name ?? surname ?? email ?? password;
                    setState(prev => ({
                        ...prev,
                        nameError: name ?? null,
                        surnameError: surname ?? null,
                        emailError: email ?? null,
                        passwordError: password ?? null,
                        error: known === undefined ? 'Проверьте введённые данные' : null,
                    }));
                    return;
                }

                const error = await readErrorMessage(response, 'Не удалось зарегистрироваться');
                setState(prev => ({ ...prev, error }));
                return;
            }
            const body: { user: ProfileData } = await response.json();
            setUser(body.user);
            navigate('/');
        } catch {
            setState(prev => ({ ...prev, error: 'Сервер недоступен' }));
        }
    }

    return <>
        <Form noValidate onSubmit={handleSubmit}>
            <Form.Group className="mb-3" controlId="name">
                <Form.Label>Name</Form.Label>
                <Form.Control
                    required
                    name="name"
                    type="text"
                    value={state.name}
                    onChange={handleChange}
                    isInvalid={state.nameError !== null} />
                <Form.Control.Feedback type="invalid">
                    {state.nameError}
                </Form.Control.Feedback>
            </Form.Group>
            <Form.Group className="mb-3" controlId="surname">
                <Form.Label>Surname</Form.Label>
                <Form.Control
                    required
                    name="surname"
                    type="text"
                    value={state.surname}
                    onChange={handleChange}
                    isInvalid={state.surnameError !== null} />
                <Form.Control.Feedback type="invalid">
                    {state.surnameError}
                </Form.Control.Feedback>
            </Form.Group>
            <Form.Group className="mb-3" controlId="formBasicEmail">
                <Form.Label>Email address</Form.Label>
                <Form.Control
                    required
                    type="email"
                    name="email"
                    value={state.email}
                    onChange={handleChange}
                    isInvalid={state.emailError !== null}
                    placeholder="Enter email" />
                <Form.Text className="text-muted">
                    We'll never share your email with anyone else.
                </Form.Text>
                <Form.Control.Feedback type="invalid">
                    {state.emailError}
                </Form.Control.Feedback>
            </Form.Group>
            <Form.Group className="mb-3" controlId="formBasicPassword">
                <Form.Label>Password</Form.Label>
                <Form.Control
                    required
                    name="password"
                    type="password"
                    value={state.password}
                    onChange={handleChange}
                    isInvalid={state.passwordError !== null}
                    placeholder="Password" />
                <Form.Control.Feedback type="invalid">
                    {state.passwordError}
                </Form.Control.Feedback>
            </Form.Group>
            {state.error !== null && (
                <Alert variant="danger">{state.error}</Alert>
            )}
            <Button variant="primary" type="submit">
                Submit
            </Button>
        </Form>


    </>
}

export default SignUp;
