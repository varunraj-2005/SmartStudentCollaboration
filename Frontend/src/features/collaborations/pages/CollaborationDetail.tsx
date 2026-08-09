import React, { useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import { apiClient } from '../../../api/axios';
import { Users, Code, Calendar, UserPlus, CheckCircle2 } from 'lucide-react';
import { toast } from 'sonner';

export const CollaborationDetail = () => {
    const { id } = useParams();
    const [collab, setCollab] = useState<any>(null);
    const [matches, setMatches] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);
    const [joining, setJoining] = useState(false);

    useEffect(() => {
        const fetchStats = async () => {
            try {
                const [collabRes, matchesRes] = await Promise.all([
                    apiClient.get(`/collaborations/${id}`),
                    apiClient.get(`/collaborations/${id}/skill-matches`)
                ]);
                setCollab(collabRes.data.data);
                setMatches(matchesRes.data.data);
            } catch (err) {
                toast.error('Failed to load project details.');
            } finally {
                setLoading(false);
            }
        };
        fetchStats();
    }, [id]);

    const handleJoin = async () => {
        setJoining(true);
        try {
            await apiClient.post(`/collaborations/${id}/join`);
            toast.success('Joined collaboration successfully!');
            // Optimistic upate
            setCollab({ ...collab, currentMembers: collab.currentMembers + 1 });
        } catch (err: any) {
            toast.error(err.response?.data?.message || 'Failed to join');
        } finally {
            setJoining(false);
        }
    };

    if (loading) return <div className="p-8 text-center animate-pulse">Loading project intelligence...</div>;
    if (!collab) return <div className="p-8 text-center text-destructive">Project not found.</div>;

    return (
        <div className="max-w-7xl mx-auto space-y-6">
            <div className="flex flex-col md:flex-row gap-6">
                {/* Left Column: Project Details */}
                <div className="flex-1 space-y-6">
                    <div className="bg-card border border-border rounded-xl p-8 shadow-sm relative overflow-hidden">
                        <div className="absolute left-0 top-0 w-2 h-full bg-primary" />
                        <div className="flex items-center justify-between">
                            <div>
                                <h1 className="text-3xl font-extrabold tracking-tight mb-2">{collab.projectTitle}</h1>
                                <p className="text-sm text-primary font-medium">Created by {collab.creatorName}</p>
                            </div>
                            <button
                                onClick={handleJoin}
                                disabled={joining || !collab.isOpen}
                                className="bg-primary text-primary-foreground hover:bg-primary/90 px-6 py-2.5 rounded-md font-semibold disabled:opacity-50 flex items-center gap-2"
                            >
                                <UserPlus className="h-5 w-5" />
                                {collab.isOpen ? 'Join Project' : 'Closed'}
                            </button>
                        </div>

                        <div className="mt-8 text-foreground/90 whitespace-pre-line leading-relaxed">
                            {collab.description}
                        </div>

                        <div className="flex items-center gap-6 mt-8 pt-6 border-t border-border">
                            <div className="flex items-center gap-2">
                                <Users className="h-5 w-5 text-muted-foreground" />
                                <span className="font-medium">{collab.currentMembers} / {collab.numberOfMembers} Members</span>
                            </div>
                            <div className="flex items-center gap-2">
                                <Calendar className="h-5 w-5 text-muted-foreground" />
                                <span className="font-medium">{collab.deadline ? new Date(collab.deadline).toLocaleDateString() : 'No Deadline'}</span>
                            </div>
                            <div className="flex items-center gap-2">
                                <Code className="h-5 w-5 text-muted-foreground" />
                                <span className="font-medium">{collab.requiredSkills || 'Any Skills'}</span>
                            </div>
                        </div>
                    </div>
                </div>

                {/* Right Column: AI Skill Matches Panel */}
                <div className="w-full md:w-96 space-y-4">
                    <div className="bg-card border border-border rounded-xl p-6 shadow-sm h-full">
                        <h3 className="text-lg font-bold flex items-center gap-2 mb-4 pb-4 border-b border-border">
                            <CheckCircle2 className="h-5 w-5 text-primary" />
                            Skill Matches
                        </h3>
                        <p className="text-xs text-muted-foreground mb-6">These students have the highest overlap with the required skills for this position.</p>

                        <div className="space-y-4">
                            {matches.length === 0 ? (
                                <div className="text-sm text-muted-foreground py-4 text-center">No exact matches yet.</div>
                            ) : (
                                matches.map((m, i) => (
                                    <div key={m.id} className="flex flex-col gap-2 p-3 bg-muted/40 rounded-lg border border-border/50">
                                        <div className="flex items-center justify-between">
                                            <span className="font-medium text-sm">{m.name}</span>
                                            <span className="px-2 py-1 bg-primary/10 text-primary text-xs rounded-full font-bold">
                                                {m.matchingSkillCount} Match{m.matchingSkillCount > 1 ? 'es' : ''}
                                            </span>
                                        </div>
                                        <div className="flex flex-wrap gap-1 mt-1">
                                            {m.skills?.split(',').map((s: string) => (
                                                <span key={s} className="px-1.5 py-0.5 bg-background border border-border text-foreground/80 text-[10px] rounded uppercase font-semibold">
                                                    {s.trim()}
                                                </span>
                                            ))}
                                        </div>
                                    </div>
                                ))
                            )}
                        </div>
                    </div>
                </div>
            </div>
        </div>
    );
};
