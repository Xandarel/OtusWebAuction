export type FieldErrors = Record<string, string>;

function apiBaseUrl(): string {
    const configured = import.meta.env.VITE_API_BASE_URL;
    if (!configured) {
        throw new Error('VITE_API_BASE_URL is not set');
    }

    return configured.replace(/\/$/, '');
}

export function apiUrl(path: string): string {
    const normalized = path.startsWith('/') ? path : `/${path}`;
    return `${apiBaseUrl()}${normalized}`;
}

/** Текст ошибки из ответа бэкенда. Для 5xx и ответов не в text/plain возвращает fallback. */
export async function readErrorMessage(response: Response, fallback: string): Promise<string> {
    const isPlainText = response.headers.get('Content-Type')?.startsWith('text/plain') ?? false;
    if (response.status >= 500 || !isPlainText) {
        return fallback;
    }

    const message = await response.text();
    return message.trim() !== '' ? message : fallback;
}

export async function readFieldErrors(response: Response): Promise<FieldErrors | null> {
    const isProblem = response.headers.get('Content-Type')?.startsWith('application/problem+json') ?? false;
    if (response.status !== 400 || !isProblem) {
        return null;
    }

    const body: { errors?: Record<string, string[]> } = await response.json();
    if (!body.errors) {
        return null;
    }

    // Бэкенд присылает "Email", а поля формы называются "email".
    return Object.fromEntries(
        Object.entries(body.errors).map(([key, messages]) =>
            [key.charAt(0).toLowerCase() + key.slice(1), messages.join(' ')]),
    );
}

export function apiFetch(path: string, init: RequestInit = {}): Promise<Response> {
    const headers = new Headers(init.headers);
    headers.set('X-Requested-With', 'fetch');
    if (init.body !== undefined && !(init.body instanceof FormData) && !headers.has('Content-Type')) {
        headers.set('Content-Type', 'application/json');
    }

    return fetch(apiUrl(path), {
        ...init,
        credentials: 'include',
        headers,
    });
}
