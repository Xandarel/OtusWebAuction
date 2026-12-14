import {createContext, useContext, useEffect, useState, type ReactNode} from "react";
import {apiFetch} from "../api.ts";

export interface ProfileData {
    id: string;
    name: string;
    surname: string;
    email: string;
    role: string;
}

interface ProfileState {
    user: ProfileData | undefined;
    loading: boolean;
    error: string | null;
    setUser: (user: ProfileData | undefined) => void;
    logout: () => Promise<void>;
}

const ProfileStateContext = createContext<ProfileState | null>(null);

export function ProfileProvider({ children }: { children: ReactNode }) {
    const [user, setUser] = useState<ProfileData>();
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);

    useEffect(() => {
        async function GetProfileData() {
            try {
                const response = await apiFetch('/User/GetMe');
                if (response.ok) {
                    const data: ProfileData = await response.json();
                    setUser(data);
                }
            } catch {
                setError('Сервер недоступен');
            } finally {
                setLoading(false);
            }
        }

        void GetProfileData();
    }, []);

    async function logout(): Promise<void> {
        try {
            const response = await apiFetch('/User/Logout', { method: 'POST' });
            if (response.ok) {
                setUser(undefined);
                return;
            }
            setError('Не удалось выйти');
        } catch {
            setError('Сервер недоступен');
        }
    }

    return (
        <ProfileStateContext.Provider value={{
            user,
            loading,
            error,
            setUser: (next) => setUser(next),
            logout,
        }}>
            {children}
        </ProfileStateContext.Provider>
    );
}

export function useProfile(): ProfileState {
    const value = useContext(ProfileStateContext);
    if (value === null) {
        throw new Error('useProfile вызывается вне ProfileProvider');
    }
    return value;
}

export default ProfileProvider;