import React from 'react';
import { RegisterForm } from '../components/RegisterForm';
import { BookOpen } from 'lucide-react';

export const RegisterPage = () => {
    return (
        <div className="flex min-h-screen flex-col items-center justify-center bg-muted/30 p-4">
            <div className="w-full max-w-lg bg-card p-8 rounded-xl shadow-sm border border-border my-8">
                <div className="mb-6 text-center">
                    <div className="flex justify-center mb-4">
                        <div className="rounded-full bg-primary/10 p-3">
                            <BookOpen className="h-6 w-6 text-primary" />
                        </div>
                    </div>
                    <h1 className="text-2xl font-bold tracking-tight text-foreground">Create an Account</h1>
                    <p className="text-sm text-muted-foreground mt-2">Join VSBians collaboration platform</p>
                </div>

                <RegisterForm />

                <div className="mt-6 text-center text-sm border-t border-border pt-4">
                    <span className="text-muted-foreground">Already have an account? </span>
                    <a href="/login" className="font-semibold text-primary hover:underline">Sign In</a>
                </div>
            </div>
        </div>
    );
};
