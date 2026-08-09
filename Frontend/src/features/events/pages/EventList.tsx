import React, { useEffect, useState } from 'react';
import { apiClient } from '../../../api/axios';
import { Calendar, MapPin, Users, Link as LinkIcon, ExternalLink } from 'lucide-react';

export const EventList = () => {
    const [events, setEvents] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        apiClient.get('/events').then(res => {
            setEvents(res.data.data.items || res.data.data);
            setLoading(false);
        }).catch(() => setLoading(false));
    }, []);

    return (
        <div className="max-w-7xl mx-auto space-y-6">
            <div className="flex items-center gap-3">
                <div className="bg-primary/10 p-3 rounded-lg">
                    <Calendar className="h-6 w-6 text-primary" />
                </div>
                <div>
                    <h1 className="text-3xl font-bold tracking-tight">Campus Events</h1>
                    <p className="text-muted-foreground mt-1">Discover seminars, workshops, and extracurricular activities.</p>
                </div>
            </div>

            {loading ? (
                <div className="grid gap-6 md:grid-cols-2 lg:grid-cols-3">
                    {[1, 2, 3].map(i => <div key={i} className="h-64 bg-card border border-border rounded-xl animate-pulse" />)}
                </div>
            ) : (
                <div className="grid gap-6 md:grid-cols-2 lg:grid-cols-3">
                    {events.map((e, i) => (
                        <div key={i} className="flex flex-col bg-card border border-border rounded-xl overflow-hidden shadow-sm hover:shadow-md transition-all group">
                            <div className="h-32 bg-muted relative">
                                {e.imageUrl ? (
                                    <img src={e.imageUrl} alt={e.title} className="w-full h-full object-cover" />
                                ) : (
                                    <div className="w-full h-full bg-gradient-to-br from-primary/20 to-primary/5 flex items-center justify-center">
                                        <Calendar className="h-10 w-10 text-primary/40" />
                                    </div>
                                )}
                                <div className="absolute top-4 right-4 bg-background/95 backdrop-blur-sm px-3 py-1.5 rounded-lg border border-border/50 text-center shadow-sm">
                                    <div className="text-xs font-bold text-primary uppercase">{new Date(e.date).toLocaleString('default', { month: 'short' })}</div>
                                    <div className="text-xl font-bold leading-none">{new Date(e.date).getDate()}</div>
                                </div>
                            </div>

                            <div className="p-5 flex-1 flex flex-col">
                                <div className="flex items-center justify-between mb-2">
                                    <span className="text-xs font-semibold text-primary uppercase tracking-wider">{e.eventType}</span>
                                    {e.isVirtual && <span className="text-[10px] font-bold bg-blue-100 text-blue-700 px-2 py-0.5 rounded-full">VIRTUAL</span>}
                                </div>

                                <h2 className="text-xl font-bold line-clamp-1 mb-2">{e.title}</h2>
                                <p className="text-sm text-muted-foreground line-clamp-2 mb-4">{e.description}</p>

                                <div className="space-y-2 mt-auto text-sm text-foreground/80 font-medium">
                                    <div className="flex items-center gap-2">
                                        {e.isVirtual ? <LinkIcon className="h-4 w-4 text-muted-foreground" /> : <MapPin className="h-4 w-4 text-muted-foreground" />}
                                        <span className="truncate">{e.location || 'Location TBA'}</span>
                                    </div>
                                    <div className="flex items-center gap-2 mt-1 border-t border-border/60 pt-3">
                                        <span className="text-primary font-bold">{new Date(e.date).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}</span>
                                    </div>
                                </div>
                            </div>
                        </div>
                    ))}
                    {events.length === 0 && (
                        <div className="col-span-full py-16 text-center bg-card border border-dashed rounded-xl text-muted-foreground">
                            No upcoming events. Check back later!
                        </div>
                    )}
                </div>
            )}
        </div>
    );
};
