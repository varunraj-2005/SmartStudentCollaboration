import React from 'react';
import { useAuthStore } from '../../stores/authStore';
import { Bell, Search, UserCircle } from 'lucide-react';

export const Topbar = () => {
    const { user } = useAuthStore();

    return (
        <header className="flex h-16 items-center justify-between border-b border-border bg-card px-6">
            <div className="flex flex-1 items-center gap-4">
                <div className="relative w-96">
                    <Search className="absolute left-2.5 top-2.5 h-4 w-4 text-muted-foreground" />
                    <input
                        type="search"
                        placeholder="Search across platform..."
                        className="flex h-9 w-full rounded-md border border-input bg-background pl-9 py-2 text-sm placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring disabled:cursor-not-allowed disabled:opacity-50"
                    />
                </div>
            </div>

            <div className="flex items-center gap-4">
                <button className="relative flex h-9 w-9 items-center justify-center rounded-full hover:bg-muted text-muted-foreground transition-colors">
                    <Bell className="h-5 w-5" />
                    <span className="absolute right-1 top-1 flex h-2 w-2 rounded-full bg-primary" />
                </button>
                <div className="flex items-center gap-2 border-l border-border pl-4">
                    <div className="flex flex-col text-right">
                        <span className="text-sm font-medium leading-none">{user?.name}</span>
                        <span className="text-xs text-muted-foreground">{user?.role}</span>
                    </div>
                    <UserCircle className="h-8 w-8 text-muted-foreground" />
                </div>
            </div>
        </header>
    );
};
