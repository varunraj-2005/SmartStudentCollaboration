import React, { useEffect, useState } from 'react';
import { useAuthStore } from '../../../stores/authStore';
import { apiClient } from '../../../api/axios';
import {
    ListTodo,
    Calendar,
    BookOpen,
    Bell,
    Briefcase,
    Users,
    BrainCircuit,
    ArrowRight
} from 'lucide-react';

export const StudentDashboard = () => {
    const { user } = useAuthStore();
    const [dashboardData, setDashboardData] = useState<any>(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState('');

    useEffect(() => {
        const fetchDashboard = async () => {
            try {
                // According to our endpoint review, the student dashboard comes from /dashboard/student
                const res = await apiClient.get('/dashboard');
                setDashboardData(res.data.data);
            } catch (err: any) {
                setError('Failed to load dashboard data');
            } finally {
                setLoading(false);
            }
        };
        fetchDashboard();
    }, []);

    if (loading) {
        return (
            <div className="flex h-[50vh] items-center justify-center">
                <div className="text-muted-foreground animate-pulse">Loading amazing things...</div>
            </div>
        );
    }

    if (error) {
        return (
            <div className="flex flex-col items-center justify-center h-[50vh] text-center">
                <h2 className="text-lg font-bold text-destructive">Oops!</h2>
                <p className="text-muted-foreground">{error}</p>
            </div>
        );
    }

    return (
        <div className="space-y-6 max-w-7xl mx-auto">
            {/* Welcome Banner */}
            <div className="flex items-center justify-between">
                <div>
                    <h1 className="text-3xl font-heading font-bold tracking-tight text-foreground">Welcome back, {user?.name}!</h1>
                    <p className="text-muted-foreground text-sm mt-1">Here is what's happening with your academic life today.</p>
                </div>
            </div>

            {/* AI Daily Plan Banner */}
            {dashboardData?.dailyRecommendation ? (
                <div className="bg-primary/5 border border-primary/20 rounded-2xl p-6 relative overflow-hidden transition-all hover:shadow-sm">
                    <div className="absolute right-0 top-0 opacity-10 pointer-events-none">
                        <BrainCircuit className="h-48 w-48 -mr-10 -mt-10" />
                    </div>
                    <div className="relative z-10">
                        <div className="flex items-center gap-2 mb-3">
                            <BrainCircuit className="h-5 w-5 text-primary" />
                            <h2 className="font-heading font-semibold text-primary">{dashboardData.dailyRecommendation.heading || 'AI Daily Plan'}</h2>
                        </div>
                        {dashboardData.dailyRecommendation.items?.length > 0 ? (
                            <ul className="space-y-2">
                                {dashboardData.dailyRecommendation.items.map((item: string, idx: number) => (
                                    <li key={idx} className="flex gap-2 items-start text-sm text-foreground/90 font-sans">
                                        <span className="text-primary mt-0.5">•</span>
                                        <span>{item}</span>
                                    </li>
                                ))}
                            </ul>
                        ) : (
                            <p className="text-sm text-muted-foreground animate-pulse">Your customized AI plan is currently generating...</p>
                        )}
                        <a href="/ai/ask" className="inline-flex items-center gap-1 text-sm font-medium text-primary hover:underline mt-4">
                            Ask AI for more detailed planning <ArrowRight className="h-4 w-4" />
                        </a>
                    </div>
                </div>
            ) : null}

            {/* Stats Grid */}
            <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-4">
                {/* Pending Assignments */}
                <div className="rounded-2xl border border-border bg-card p-6 shadow-sm hover:shadow-md transition-shadow">
                    <div className="flex flex-row items-center justify-between pb-2">
                        <h3 className="text-sm font-medium text-foreground">Pending Assignments</h3>
                        <BookOpen className="h-4 w-4 text-secondary" />
                    </div>
                    <div className="text-3xl font-heading font-bold text-primary">
                        {dashboardData?.upcomingAssignments ? dashboardData.upcomingAssignments.length : 0}
                    </div>
                    {dashboardData?.upcomingAssignments?.length === 0 && (
                        <p className="text-xs text-muted-foreground mt-1">All caught up!</p>
                    )}
                </div>

                {/* Overdue Tasks */}
                <div className="rounded-2xl border border-border bg-card p-6 shadow-sm hover:shadow-md transition-shadow">
                    <div className="flex flex-row items-center justify-between pb-2">
                        <h3 className="text-sm font-medium text-foreground">Tasks Due</h3>
                        <ListTodo className="h-4 w-4 text-secondary" />
                    </div>
                    <div className="text-3xl font-heading font-bold text-foreground">
                        {(dashboardData?.todaysTasks?.length || 0) + (dashboardData?.overdueTasks?.length || 0)}
                    </div>
                    {dashboardData?.overdueTasks?.length > 0 ? (
                        <p className="text-xs text-destructive mt-1 font-medium">{dashboardData.overdueTasks.length} overdue!</p>
                    ) : (
                        <p className="text-xs text-muted-foreground mt-1 text-primary">On schedule</p>
                    )}
                </div>

                {/* Unread Notifications */}
                <div className="rounded-2xl border border-border bg-card p-6 shadow-sm hover:shadow-md transition-shadow">
                    <div className="flex flex-row items-center justify-between pb-2">
                        <h3 className="text-sm font-medium text-foreground">Unread Notifications</h3>
                        <Bell className="h-4 w-4 text-secondary" />
                    </div>
                    <div className="text-3xl font-heading font-bold text-foreground">
                        {dashboardData?.unreadNotificationCount !== undefined ? dashboardData.unreadNotificationCount : 0}
                    </div>
                </div>

                {/* Upcoming Events */}
                <div className="rounded-2xl border border-border bg-card p-6 shadow-sm hover:shadow-md transition-shadow">
                    <div className="flex flex-row items-center justify-between pb-2">
                        <h3 className="text-sm font-medium text-foreground">Events This Week</h3>
                        <Calendar className="h-4 w-4 text-secondary" />
                    </div>
                    <div className="text-3xl font-heading font-bold text-foreground">
                        {dashboardData?.upcomingEvents ? dashboardData.upcomingEvents.length : 0}
                    </div>
                </div>
            </div>
        </div>
    );
};
