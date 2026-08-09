import React from 'react';
import { NavLink } from 'react-router-dom';
import { useAuthStore } from '../../stores/authStore';
import { LayoutDashboard, Users, BookOpen, Briefcase, Calendar, Bell, ListTodo, User, Settings, LogOut } from 'lucide-react';

export const Sidebar = () => {
    const { user, logout } = useAuthStore();

    if (!user) return null;

    const navItems = [
        { name: 'Dashboard', path: '/', icon: LayoutDashboard, roles: ['Student', 'Teacher', 'Admin'] },
        { name: 'Profile', path: '/profile', icon: User, roles: ['Student', 'Teacher'] },
        { name: 'Collaborations', path: '/collaborations', icon: Users, roles: ['Student'] },
        { name: 'Assignments', path: '/assignments', icon: BookOpen, roles: ['Student', 'Teacher'] },
        { name: 'Placements', path: '/placements', icon: Briefcase, roles: ['Student'] },
        { name: 'Events', path: '/events', icon: Calendar, roles: ['Student', 'Teacher'] },
        { name: 'Announcements', path: '/announcements', icon: Bell, roles: ['Student', 'Teacher'] },
        { name: 'Tasks', path: '/tasks', icon: ListTodo, roles: ['Student'] },

        // Admin specific
        { name: 'Users', path: '/admin/users', icon: Users, roles: ['Admin'] },
        { name: 'Tags', path: '/admin/tags', icon: Settings, roles: ['Admin'] },
        { name: 'Audit Logs', path: '/admin/audit-logs', icon: ListTodo, roles: ['Admin'] },
    ];

    const allowedNavItems = navItems.filter(item => item.roles.includes(user.role));

    return (
        <div className="flex h-full w-64 flex-col bg-card border-r border-border">
            <div className="flex h-16 items-center px-6 border-b border-border">
                <h2 className="text-2xl font-bold text-primary tracking-tight font-heading">VSBians</h2>
            </div>
            <div className="flex-1 overflow-y-auto py-4">
                <nav className="space-y-1 px-4">
                    {allowedNavItems.map((item) => (
                        <NavLink
                            key={item.name}
                            to={item.path}
                            className={({ isActive }) =>
                                `flex items-center gap-3 rounded-lg px-3 py-2 text-sm transition-all duration-200 ${isActive
                                    ? 'bg-primary text-primary-foreground font-medium shadow-sm shadow-primary/20'
                                    : 'text-muted-foreground hover:bg-black/5 hover:text-foreground'
                                }`
                            }
                        >
                            <item.icon className="h-4 w-4" />
                            {item.name}
                        </NavLink>
                    ))}
                </nav>
            </div>
            <div className="border-t border-border p-4">
                <button
                    onClick={logout}
                    className="flex w-full items-center gap-3 rounded-lg px-3 py-2 text-sm text-destructive hover:bg-destructive/10 transition-colors"
                >
                    <LogOut className="h-4 w-4" />
                    Sign out
                </button>
            </div>
        </div>
    );
};
