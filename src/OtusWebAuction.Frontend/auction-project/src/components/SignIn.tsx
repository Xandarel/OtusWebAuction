import {type ChangeEvent, type SubmitEvent, useState} from 'react';
import { Button } from "@/components/ui/button"
import {
    Field,
    FieldError,
    FieldGroup,
    FieldLabel,
} from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { apiFetch } from '../api.ts';
import {isEmail} from "@/components/validation.ts";

interface SignInState {
    email: string;
    password: string;
    error: string | null;
    emailError: string | null;
    passwordError: string | null;
}

function SignIn() {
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
            setState(prev => ({ ...prev, error: null }));
        } catch {
            setState(prev => ({ ...prev, error: 'Сервер недоступен' }));
        }
    }

    return <>
        <form className="w-full max-w-sm" onSubmit={handleSubmit}>
            <FieldGroup>
                <Field>
                    <FieldLabel htmlFor="form-email">
                        Email<span className="text-destructive">*</span>
                    </FieldLabel>
                    <Input
                        type="email"
                        name="email"
                        id="email"
                        placeholder="john@example.com"
                        onChange={handleChange}
                        value={state.email}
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
                        onChange={handleChange}
                        value={state.password}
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
                <Button type="submit">Войти</Button>
            </Field>
        </form>
    </>
}

export default SignIn;