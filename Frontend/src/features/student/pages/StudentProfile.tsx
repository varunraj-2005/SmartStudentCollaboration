import React, { useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import { useAuthStore } from '../../../stores/authStore';
import { apiClient } from '../../../api/axios';
import { User, Mail, Building, Phone, BookOpen, Target, Settings, BrainCircuit, GraduationCap } from 'lucide-react';
import { toast } from 'sonner';

export const StudentProfile = () => {
    const { id } = useParams<{ id?: string }>();
    const { user } = useAuthStore();
    const [profile, setProfile] = useState<any>(null);
    const [loading, setLoading] = useState(true);

    // Active Tab
    const [activeTab, setActiveTab] = useState<'overview' | 'skills' | 'career'>('overview');

    useEffect(() => {
        fetchProfile();
    }, [id, user?.id]);

    const fetchProfile = async () => {
        setLoading(true);
        try {
            const endpoint = id ? `/students/${id}` : '/students/me';
            const res = await apiClient.get(endpoint);
            setProfile(res.data.data);
        } catch (err) {
            toast.error('Failed to load profile');
        } finally {
            setLoading(false);
        }
    };

    if (loading) return <div className="p-8 text-center animate-pulse">Loading amazing profile...</div>;
    if (!profile) return <div className="p-8 text-center">Profile not found.</div>;

    return (
        <div className="max-w-5xl mx-auto space-y-8">
            {/* Profile Header */}
            <div className="bg-card border border-border rounded-xl p-8 flex flex-col md:flex-row gap-6 items-start md:items-center relative overflow-hidden">
                <div className="absolute top-0 left-0 w-full h-2 bg-gradient-to-r from-primary/80 to-primary" />
                <div className="h-24 w-24 rounded-full bg-primary/10 flex items-center justify-center border-4 border-background shadow-md">
                    <User className="h-10 w-10 text-primary" />
                </div>
                <div className="flex-1">
                    <h1 className="text-3xl font-bold tracking-tight">{profile.name}</h1>
                    <p className="text-lg text-muted-foreground">{profile.departmentName} &bull; Year {profile.year} ({profile.section})</p>
                    <div className="flex gap-4 mt-4 pt-4 border-t border-border flex-wrap">
                        <div className="flex items-center gap-1.5 text-sm font-medium text-foreground/80">
                            <Mail className="h-4 w-4 text-primary" /> {profile.email}
                        </div>
                        <div className="flex items-center gap-1.5 text-sm font-medium text-foreground/80">
                            <Building className="h-4 w-4 text-primary" /> {profile.rollNumber}
                        </div>
                        {profile.phone && (
                            <div className="flex items-center gap-1.5 text-sm font-medium text-foreground/80">
                                <Phone className="h-4 w-4 text-primary" /> {profile.phone}
                            </div>
                        )}
                    </div>
                </div>
                <button className="bg-primary hover:bg-primary/90 text-primary-foreground px-4 py-2 rounded shadow-sm text-sm font-medium transition-colors">
                    Edit Profile
                </button>
            </div>

            {/* Tabs Layout */}
            <div className="grid grid-cols-1 md:grid-cols-4 gap-6">
                <div className="md:col-span-1 space-y-2">
                    <button
                        onClick={() => setActiveTab('overview')}
                        className={`w-full flex items-center gap-3 px-4 py-3 rounded-lg text-sm font-medium transition-colors ${activeTab === 'overview' ? 'bg-primary text-primary-foreground shadow' : 'bg-card text-muted-foreground hover:bg-muted border border-border'}`}
                    >
                        <User className="h-4 w-4" /> Overview
                    </button>
                    <button
                        onClick={() => setActiveTab('skills')}
                        className={`w-full flex items-center gap-3 px-4 py-3 rounded-lg text-sm font-medium transition-colors ${activeTab === 'skills' ? 'bg-primary text-primary-foreground shadow' : 'bg-card text-muted-foreground hover:bg-muted border border-border'}`}
                    >
                        <BrainCircuit className="h-4 w-4" /> Skills & Tags
                    </button>
                    <button
                        onClick={() => setActiveTab('career')}
                        className={`w-full flex items-center gap-3 px-4 py-3 rounded-lg text-sm font-medium transition-colors ${activeTab === 'career' ? 'bg-primary text-primary-foreground shadow' : 'bg-card text-muted-foreground hover:bg-muted border border-border'}`}
                    >
                        <Target className="h-4 w-4" /> Career Profile
                    </button>
                </div>

                <div className="md:col-span-3">
                    <div className="bg-card border border-border rounded-xl p-8 shadow-sm h-full min-h-[400px]">

                        {activeTab === 'overview' && (
                            <div className="space-y-6">
                                <h2 className="text-xl font-bold border-b border-border pb-2">About Me</h2>
                                <p className="text-foreground/90 whitespace-pre-wrap leading-relaxed">
                                    {profile.bio || 'This student has not written a bio yet.'}
                                </p>
                            </div>
                        )}

                        {activeTab === 'skills' && (
                            <div className="space-y-8">
                                <div>
                                    <h2 className="text-xl font-bold border-b border-border pb-2 flex items-center gap-2">
                                        <BrainCircuit className="h-5 w-5 text-primary" /> Technical Skills
                                    </h2>
                                    <div className="flex flex-wrap gap-2 mt-4">
                                        {profile.skills?.length > 0 ? profile.skills.map((s: any) => (
                                            <div key={s.id} className="px-3 py-1 bg-muted border border-border rounded-md text-sm flex font-medium items-center gap-2">
                                                {s.skillName}
                                                <span className="text-[10px] uppercase text-primary bg-primary/10 px-1.5 py-0.5 rounded">{s.proficiencyLevel}</span>
                                            </div>
                                        )) : (
                                            <p className="text-sm text-muted-foreground">No skills added yet.</p>
                                        )}
                                    </div>
                                </div>

                                <div>
                                    <h2 className="text-xl font-bold border-b border-border pb-2 flex items-center gap-2">
                                        <Settings className="h-5 w-5 text-primary" /> Endorsement Tags
                                    </h2>
                                    <div className="flex flex-wrap gap-2 mt-4">
                                        {profile.tags?.length > 0 ? profile.tags.map((t: any) => (
                                            <span key={t.id} className="px-3 py-1 bg-secondary text-secondary-foreground border border-border rounded-full text-sm font-semibold shadow-sm">
                                                #{t.tagName}
                                            </span>
                                        )) : (
                                            <p className="text-sm text-muted-foreground">No tags granted by teachers yet.</p>
                                        )}
                                    </div>
                                </div>
                            </div>
                        )}

                        {activeTab === 'career' && (
                            <div className="space-y-6">
                                <h2 className="text-xl font-bold border-b border-border pb-2 flex items-center gap-2">
                                    <Target className="h-5 w-5 text-primary" /> Career Aspirations
                                </h2>

                                <div className="grid md:grid-cols-2 gap-6 mt-4">
                                    <div className="p-4 bg-muted/40 rounded-lg border border-border/50">
                                        <h3 className="font-semibold text-sm mb-1 text-muted-foreground flex items-center gap-2">
                                            <Building className="h-4 w-4" /> Placement Interest
                                        </h3>
                                        <p className="font-medium text-lg">{profile.placementInterest ? 'Actively Looking' : 'Not Interested'}</p>
                                    </div>
                                    <div className="p-4 bg-muted/40 rounded-lg border border-border/50">
                                        <h3 className="font-semibold text-sm mb-1 text-muted-foreground flex items-center gap-2">
                                            <GraduationCap className="h-4 w-4" /> Higher Studies
                                        </h3>
                                        <p className="font-medium text-lg">{profile.higherStudiesInterest ? 'Planning for Masters' : 'Not Planned'}</p>
                                    </div>
                                </div>

                                <div className="mt-6">
                                    <h3 className="font-semibold text-sm mb-2 text-muted-foreground">Detailed Career Goals</h3>
                                    <p className="text-foreground/90 whitespace-pre-wrap leading-relaxed p-4 bg-muted/30 rounded-lg border border-border">
                                        {profile.careerGoal || 'No career goals specified.'}
                                    </p>
                                </div>
                            </div>
                        )}

                    </div>
                </div>
            </div>
        </div>
    );
};
