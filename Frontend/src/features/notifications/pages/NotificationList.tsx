import { useEffect, useState } from 'react';
import { apiClient } from '../../../api/axios';
import { Bell, Check, Clock } from 'lucide-react';
import { toast } from 'sonner';

export const NotificationList = () => {
    const [notifications, setNotifications] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        fetchNotifications();
    }, []);

    const fetchNotifications = async () => {
        try {
            const res = await apiClient.get('/notifications');
            setNotifications(res.data.data.items || res.data.data);
        } catch {
            toast.error('Failed to load notifications');
        } finally {
            setLoading(false);
        }
    };

    const markAsRead = async (id: string, isRead: boolean) => {
        if (isRead) return;
        try {
            setNotifications(prev => prev.map(n => n.id === id ? { ...n, isRead: true } : n));
            await apiClient.put(`/notifications/${id}/read`);
        } catch {
            fetchNotifications();
        }
    };

    return (
        <div className="max-w-4xl mx-auto space-y-6">
            <div className="flex items-center justify-between">
                <div className="flex items-center gap-3">
                    <div className="bg-primary/10 p-3 rounded-lg">
                        <Bell className="h-6 w-6 text-primary" />
                    </div>
                    <div>
                        <h1 className="text-3xl font-bold tracking-tight">Notifications</h1>
                        <p className="text-muted-foreground mt-1">Stay updated on your academic journey.</p>
                    </div>
                </div>
            </div>

            {loading ? (
                <div className="space-y-3">
                    {[1, 2, 3, 4].map(i => <div key={i} className="h-20 bg-card border border-border rounded-xl animate-pulse" />)}
                </div>
            ) : (
                <div className="space-y-3">
                    {notifications.map(n => (
                        <div
                            key={n.id}
                            onClick={() => markAsRead(n.id, n.isRead)}
                            className={`p-4 border rounded-xl flex gap-4 cursor-pointer transition-all ${!n.isRead ? 'bg-primary/5 border-primary/30 shadow-sm' : 'bg-card border-border opacity-70 hover:opacity-100'}`}
                        >
                            <div className={`shrink-0 w-2 h-2 mt-2 rounded-full ${!n.isRead ? 'bg-primary' : 'bg-transparent'}`} />
                            <div className="flex-1">
                                <h3 className={`text-base font-semibold ${!n.isRead ? 'text-foreground' : 'text-muted-foreground'}`}>{n.title}</h3>
                                <p className="text-sm text-foreground/80 mt-1">{n.message}</p>
                                <div className="flex items-center gap-1.5 text-xs text-muted-foreground mt-3 font-medium">
                                    <Clock className="h-3 w-3" />
                                    {new Date(n.createdAt).toLocaleString()}
                                </div>
                            </div>
                            {!n.isRead && (
                                <div className="shrink-0 flex items-center pl-2">
                                    <button className="h-8 w-8 rounded-full bg-background border border-border flex items-center justify-center text-muted-foreground hover:bg-muted hover:text-primary transition-colors">
                                        <Check className="h-4 w-4" />
                                    </button>
                                </div>
                            )}
                        </div>
                    ))}

                    {notifications.length === 0 && (
                        <div className="py-16 text-center text-muted-foreground bg-card border border-dashed rounded-xl">
                            <Bell className="h-10 w-10 mx-auto mb-2 opacity-20" />
                            <p>No notifications yet.</p>
                        </div>
                    )}
                </div>
            )}
        </div>
    );
};
