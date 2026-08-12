import React, { useEffect, useState } from 'react';
import { apiClient } from '../../../api/axios';
import { Bell, Megaphone, Clock } from 'lucide-react';

export const AnnouncementList = () => {
    const [announcements, setAnnouncements] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        apiClient.get('/announcements').then(res => {
            setAnnouncements(res.data.data.items || res.data.data);
            setLoading(false);
        }).catch(() => setLoading(false));
    }, []);

    return (
        <div className="max-w-4xl mx-auto space-y-6">
            <div className="flex items-center gap-3">
                <div className="bg-primary/10 p-3 rounded-lg">
                    <Megaphone className="h-6 w-6 text-primary" />
                </div>
                <div>
                    <h1 className="text-3xl font-bold tracking-tight">Announcements</h1>
                    <p className="text-muted-foreground mt-1">Important updates from administration and faculty.</p>
                </div>
            </div>

            {loading ? (
                <div className="space-y-4">
                    {[1, 2, 3].map(i => <div key={i} className="h-32 bg-card border border-border rounded-xl animate-pulse" />)}
                </div>
            ) : (
                <div className="space-y-4">
                    {announcements.map((a, i) => (
                        <div key={i} className="flex gap-4 p-6 bg-card border border-border rounded-xl shadow-sm relative overflow-hidden group">
                            {a.priority === 'High' && (
                                <div className="absolute top-0 left-0 w-1.5 h-full bg-destructive" />
                            )}

                            <div className="hidden md:flex flex-col items-center justify-center shrink-0 w-16 h-16 rounded-full bg-muted border border-border text-center">
                                <span className="text-sm font-bold text-primary">{new Date(a.createdAt).toLocaleString('default', { month: 'short' })}</span>
                                <span className="text-xl font-extrabold leading-none mt-0.5">{new Date(a.createdAt).getDate()}</span>
                            </div>

                            <div className="flex-1">
                                <div className="flex items-center justify-between mb-2">
                                    <h2 className="text-xl font-bold flex items-center gap-2">
                                        {a.priority === 'High' && <Bell className="h-5 w-5 text-destructive fill-destructive" />}
                                        {a.title}
                                    </h2>
                                    <div className="text-xs text-muted-foreground font-medium flex items-center gap-1">
                                        <Clock className="h-3 w-3" />
                                        {new Date(a.createdAt).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}
                                    </div>
                                </div>

                                <div className="flex items-center gap-2 mb-3">
                                    <p className="text-sm font-medium text-primary">
                                        Posted by {a.createdByName || a.authorName || 'Faculty / Administration'}
                                    </p>
                                    {a.targetTagNames && a.targetTagNames.length > 0 ? (
                                        <div className="flex gap-1">
                                            {a.targetTagNames.map((tag: string) => (
                                                <span key={tag} className="text-[10px] bg-primary/10 text-primary px-2 py-0.5 rounded font-semibold">
                                                    #{tag}
                                                </span>
                                            ))}
                                        </div>
                                    ) : (
                                        <span className="text-[10px] bg-secondary text-secondary-foreground px-2 py-0.5 rounded font-semibold">
                                            General Broadcast
                                        </span>
                                    )}
                                </div>

                                <div className="text-foreground/90 whitespace-pre-wrap leading-relaxed text-sm bg-muted/30 p-4 rounded-lg border border-border/40 shadow-inner">
                                    {a.message || a.content || 'No description provided.'}
                                </div>
                            </div>
                        </div>
                    ))}

                    {announcements.length === 0 && (
                        <div className="py-16 text-center bg-card border border-dashed rounded-xl text-muted-foreground">
                            No announcements available.
                        </div>
                    )}
                </div>
            )}
        </div>
    );
};
