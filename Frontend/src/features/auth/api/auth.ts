import { apiClient } from '../../../api/axios';
import { AuthResponse } from '../types';
import { ApiResponse } from '../../../types/common';
import { useAuthStore } from '../../../stores/authStore';

export const login = async (data: any) => {
    const res = await apiClient.post<ApiResponse<AuthResponse>>('/auth/login', data);
    const authResponse = res.data.data;
    if (authResponse) {
        localStorage.setItem('refreshToken', authResponse.refreshToken);
        useAuthStore.getState().setCredentials(authResponse.user, authResponse.accessToken);
    }
    return authResponse;
};

export const register = async (data: any) => {
    const res = await apiClient.post<ApiResponse<AuthResponse>>('/auth/register', data);
    const authResponse = res.data.data;
    if (authResponse) {
        localStorage.setItem('refreshToken', authResponse.refreshToken);
        useAuthStore.getState().setCredentials(authResponse.user, authResponse.accessToken);
    }
    return authResponse;
};

export const logout = async () => {
    const refreshToken = localStorage.getItem('refreshToken');
    if (refreshToken) {
        try {
            await apiClient.post('/auth/logout', { refreshToken });
        } catch (e) {
            // ignore logout errors on client
        }
    }
    useAuthStore.getState().logout();
};
