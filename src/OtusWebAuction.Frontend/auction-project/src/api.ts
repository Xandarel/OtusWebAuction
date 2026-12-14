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
export function apiFetch(path: string, init: RequestInit = {}): Promise<Response> {
    const headers = new Headers(init.headers);
    headers.set('X-Requested-With', 'fetch');
    if (init.body !== undefined && !headers.has('Content-Type')) {
        headers.set('Content-Type', 'application/json');
    }

    return fetch(apiUrl(path), {
        ...init,
        credentials: 'include',
        headers,
    });
}
