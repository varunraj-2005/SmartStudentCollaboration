import { create } from 'zustand';
import { UserDto } from '../features/auth/types';

interface AuthState {
    user: UserDto | null;
    accessToken: string | null;
    isAuthenticated: boolean;
    setCredentials: (user: UserDto, accessToken: string) => void;
    logout: () => void;
}

export const useAuthStore = create<AuthState>((set) => ({
    user: null,
    accessToken: null,
    isAuthenticated: false,
    setCredentials: (user, accessToken) =>
        set({ user, accessToken, isAuthenticated: true }),
    logout: () => {
        localStorage.removeItem('refreshToken');
        set({ user: null, accessToken: null, isAuthenticated: false });
    },
}));
