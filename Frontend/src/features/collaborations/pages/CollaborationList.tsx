import React, { useEffect, useState } from 'react';
import { apiClient } from '../../../api/axios';
import { Plus, Users, Clock, ArrowRight } from 'lucide-react';
import { Link } from 'react-router-dom';

export const CollaborationList = () => {
    const [collabs, setCollabs] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        apiClient.get('/collaborations').then(res => {
            setCollabs(res.data.data.items || res.data.data);
            setLoading(false);
        }).catch(() => setLoading(false));
    }, []);

    return (
        <div className="max-w-7xl mx-auto space-y-6">
            <div className="flex items-center justify-between">
                <div>
                    <h1 className="text-3xl font-bold tracking-tight">Collaboration Hub</h1>
                    <p className="text-muted-foreground mt-1">Connect with peers on interesting projects.</p>
                </div>
                <button className="inline-flex items-center gap-2 bg-primary text-primary-foreground hover:bg-primary/90 px-4 py-2 rounded-md font-medium text-sm">
                    <Plus className="h-4 w-4" />
                    Create Project
                </button>
            </div>

            {loading ? (
                <div className="grid gap-6 md:grid-cols-2 lg:grid-cols-3">
                    {[1, 2, 3].map(i => (
                        <div key={i} className="h-48 bg-card border border-border rounded-xl animate-pulse" />
                    ))}
                </div>
            ) : (
                <div className="grid gap-6 md:grid-cols-2 lg:grid-cols-3">
                    {collabs.map((c, i) => (
                        <div key={i} className="flex flex-col bg-card border border-border rounded-xl p-6 shadow-sm hover:shadow-md transition-shadow group relative overflow-hidden">
                            <div className="absolute top-0 right-0 h-1 w-full bg-primary/20 group-hover:bg-primary transition-colors" />
                            <div className="flex-1">
                                <h2 className="text-xl font-semibold mb-2 line-clamp-1">{c.projectTitle}</h2>
                                <p className="text-sm text-muted-foreground line-clamp-2 mb-4">{c.description}</p>

                                <div className="flex flex-wrap gap-2 mb-4">
                                    {c.requiredSkills?.split(',').map((s: string) => (
                                        <span key={s} className="px-2 py-1 bg-muted text-muted-foreground text-xs rounded-md font-medium">
                                            {s.trim()}
                                        </span>
                                    ))}
                                </div>
                            </div>

                            <div className="flex items-center justify-between border-t border-border pt-4 mt-auto">
                                <div className="flex items-center gap-4 text-sm text-muted-foreground">
                                    <div className="flex items-center gap-1.5 line-clamp-1">
                                        <Users className="h-4 w-4" />
                                        {c.currentMembers}/{c.numberOfMembers}
                                    </div>
                                    {c.deadline && (
                                        <div className="flex items-center gap-1.5 line-clamp-1">
                                            <Clock className="h-4 w-4" />
                                            {new Date(c.deadline).toLocaleDateString()}
                                        </div>
                                    )}
                                </div>
                                <Link to={`/collaborations/${c.id}`} className="text-primary hover:text-primary/80 transition-colors">
                                    <ArrowRight className="h-5 w-5" />
                                </Link>
                            </div>
                        </div>
                    ))}
                    {collabs.length === 0 && (
                        <div className="col-span-full py-12 text-center text-muted-foreground bg-card border border-dashed rounded-xl">
                            No open collaborations found. Be the first to start one!
                        </div>
                    )}
                </div>
            )}
        </div>
    );
};
