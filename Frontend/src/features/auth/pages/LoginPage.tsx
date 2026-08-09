import React from 'react';
import { LoginForm } from '../components/LoginForm';

export const LoginPage = () => {
    return (
        <div className="flex min-h-screen flex-col items-center justify-center bg-muted/30 p-4">
            <div className="w-full max-w-md bg-card p-8 rounded-xl shadow-sm border border-border">
                <div className="mb-6 text-center">
                    <h1 className="text-2xl font-bold tracking-tight text-foreground">Welcome to VSBians</h1>
                    <p className="text-sm text-muted-foreground mt-2">Sign in to your account</p>
                </div>
                <LoginForm />
                <div className="mt-6 text-center text-sm">
                    <span className="text-muted-foreground">Don't have an account? </span>
                    <a href="/register" className="font-semibold text-primary hover:underline">Register</a>
                </div>
            </div>
        </div>
    );
};
