export type UserRole = 'Student' | 'Teacher' | 'Admin';

export interface UserDto {
    id: string;
    name: string;
    email: string;
    role: UserRole;
    isActive: boolean;
}

export interface AuthResponse {
    accessToken: string;
    refreshToken: string;
    expiresAt: string;
    user: UserDto;
}
