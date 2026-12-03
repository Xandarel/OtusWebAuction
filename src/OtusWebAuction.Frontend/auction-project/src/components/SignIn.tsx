import {type SubmitEvent, useState} from 'react';
import { Button } from "@/components/ui/button"
import {
    Field,
    FieldError,
    FieldGroup,
    FieldLabel,
} from "@/components/ui/field"
import { Input } from "@/components/ui/input"
import { apiUrl } from '../api.ts';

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

    async function handleSubmit(event: SubmitEvent<HTMLFormElement>): Promise<void>
    {
        event.preventDefault();
        try {
            const response = await fetch(apiUrl('/User/Login'), {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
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
            console.log(data.accessToken)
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
                <Button type="submit">Регистрация</Button>
            </Field>
        </form>
    </>
}

export default SignIn;