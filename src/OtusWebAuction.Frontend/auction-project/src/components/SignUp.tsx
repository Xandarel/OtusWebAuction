import {type ChangeEvent, type SubmitEvent, useState} from 'react';
import { Button } from "@/components/ui/button"
import {
    Field,
    FieldError,
    FieldGroup,
    FieldLabel,
} from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { apiUrl } from '../api.ts';
import { isEmail } from './validation.ts';

interface SignUpState {
    name: string;
    surname: string;
    email: string;
    password: string;
    error: string | null;
    emailError: string | null;
    passwordError: string | null;
}

function SignUp() {
    const [state, setState] = useState<SignUpState>({
        name: '',
        surname: '',
        email: '',
        password: '',
        error: null,
        emailError: null,
        passwordError: null,
    });

    function handleChange(event: ChangeEvent<HTMLInputElement>) {
        const { name, value } = event.target;
        switch (name) {
            case 'name':
                setState(prev => ({ ...prev, name: value }));
                break;
            case 'surname':
                setState(prev => ({ ...prev, surname: value }));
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
        if (emailError !== null || passwordError !== null) {
            setState(prev => ({ ...prev, emailError, passwordError }));
            return;
        }

        try {
            const response = await fetch(apiUrl('/User/RegisterUser'), {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    name: state.name,
                    surname: state.surname,
                    email: state.email,
                    password: state.password,
                }),
            });
            if (!response.ok) {
                const message: unknown = await response.json().catch(() => null);
                setState(prev => ({
                    ...prev,
                    error: typeof message === 'string' ? message : 'Не удалось зарегистрироваться',
                }));
                return;
            }
            const data: { accessToken: string } = await response.json();
            localStorage.setItem('accessToken', data.accessToken);
            setState(prev => ({ ...prev, error: null }));
        } catch {
            setState(prev => ({ ...prev, error: 'Сервер недоступен' }));
        }
    }

    return <>
        <form className="w-full max-w-sm" onSubmit={handleSubmit}>
            <FieldGroup>
                <Field>
                    <FieldLabel htmlFor="name">
                        Имя<span className="text-destructive">*</span>
                    </FieldLabel>
                    <Input
                        id="name"
                        name="name"
                        type="text"
                        placeholder="Иван"
                        value={state.name}
                        onChange={handleChange}
                        required
                    />
                </Field>
                <Field>
                    <FieldLabel htmlFor="surname">
                        Фамилия<span className="text-destructive">*</span>
                    </FieldLabel>
                    <Input
                        id="surname"
                        name="surname"
                        type="text"
                        placeholder="Иванов"
                        value={state.surname}
                        onChange={handleChange}
                        required
                    />
                </Field>
                <Field>
                    <FieldLabel htmlFor="form-email">
                        Email<span className="text-destructive">*</span>
                    </FieldLabel>
                    <Input
                        type="email"
                        name="email"
                        id="email"
                        placeholder="john@example.com"
                        value={state.email}
                        onChange={handleChange}
                        aria-invalid={state.emailError !== null}
                        aria-describedby={state.emailError !== null ? 'email-error' : undefined}
                    />
                    <FieldError id="email-error">{state.emailError}</FieldError>
                </Field>
                <Field>
                    <FieldLabel htmlFor="password">
                        Пароль<span className="text-destructive">*</span>
                    </FieldLabel>
                    <Input
                        type="password"
                        name="password"
                        id="password"
                        value={state.password}
                        onChange={handleChange}
                        aria-invalid={state.passwordError !== null}
                        aria-describedby={state.passwordError !== null ? 'password-error' : undefined}
                        required
                    />
                    <FieldError id="password-error">{state.passwordError}</FieldError>
                </Field>
            </FieldGroup>
            <Field orientation="horizontal">
                <Button type="button" variant="outline">
                    Отмена
                </Button>
                <Button type="submit">Регистрация</Button>
            </Field>
        </form>
    </>
}

export default SignUp;
