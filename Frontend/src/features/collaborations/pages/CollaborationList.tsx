import React, { useEffect, useState } from 'react';
import { useAuthStore } from '../../../stores/authStore';
import { apiClient } from '../../../api/axios';
import { Plus, Users, Clock, ArrowRight, X, BookOpen } from 'lucide-react';
import { Link } from 'react-router-dom';
import { toast } from 'sonner';

export const CollaborationList = () => {
    const { user } = useAuthStore();
    const [collabs, setCollabs] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);
    const [isModalOpen, setIsModalOpen] = useState(false);
    const [submitting, setSubmitting] = useState(false);
    const [formData, setFormData] = useState({
        projectTitle: '',
        description: '',
        requiredSkills: '',
        numberOfMembers: 3,
        deadline: ''
    });

    const isStaffOrAdmin = user?.role === 'Teacher' || user?.role === 'Admin';

    const fetchCollabs = () => {
        setLoading(true);
        apiClient.get('/collaborations').then(res => {
            setCollabs(res.data.data.items || res.data.data || []);
            setLoading(false);
        }).catch(() => setLoading(false));
    };

    useEffect(() => {
        fetchCollabs();
    }, []);

    const handleCreateProject = async (e: React.FormEvent) => {
        e.preventDefault();
        if (!formData.projectTitle.trim() || !formData.description.trim()) {
            toast.error('Title and description are required.');
            return;
        }

        setSubmitting(true);
        try {
            const payload = {
                projectTitle: formData.projectTitle,
                description: formData.description,
                requiredSkills: formData.requiredSkills || null,
                numberOfMembers: Number(formData.numberOfMembers),
                deadline: formData.deadline ? new Date(formData.deadline).toISOString() : null
            };
            await apiClient.post('/collaborations', payload);
            toast.success('Project created successfully!');
            setIsModalOpen(false);
            setFormData({
                projectTitle: '',
                description: '',
                requiredSkills: '',
                numberOfMembers: 3,
                deadline: ''
            });
            fetchCollabs();
        } catch (err: any) {
            toast.error(err.response?.data?.message || 'Failed to create project.');
        } finally {
            setSubmitting(false);
        }
    };

    return (
        <div className="max-w-7xl mx-auto space-y-6">
            <div className="flex items-center justify-between">
                <div>
                    <h1 className="text-3xl font-bold tracking-tight">Collaboration Hub</h1>
                    <p className="text-muted-foreground mt-1">Connect with peers and view assigned project collaborations.</p>
                </div>
                {isStaffOrAdmin && (
                    <button
                        onClick={() => setIsModalOpen(true)}
                        className="inline-flex items-center gap-2 bg-primary text-primary-foreground hover:bg-primary/90 px-4 py-2 rounded-md font-medium text-sm transition-colors cursor-pointer"
                    >
                        <Plus className="h-4 w-4" />
                        Create Project
                    </button>
                )}
            </div>

            {!isStaffOrAdmin && (
                <div className="p-4 bg-primary/10 border border-primary/20 rounded-xl flex items-center justify-between gap-4 text-xs font-semibold text-primary">
                    <div className="flex items-center gap-2">
                        <BookOpen className="h-4 w-4 shrink-0 text-primary" />
                        <span>Students view teacher assignments and complete assigned tasks here. To work on your assignments, visit the Assignments section.</span>
                    </div>
                    <Link to="/assignments" className="px-3 py-1.5 bg-primary text-primary-foreground rounded hover:bg-primary/90 transition-colors shrink-0">
                        Go to Assignments
                    </Link>
                </div>
            )}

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

            {/* Modal */}
            {isModalOpen && (
                <div className="fixed inset-0 z-50 bg-black/60 backdrop-blur-sm flex items-center justify-center p-4">
                    <div className="bg-card border border-border rounded-xl max-w-lg w-full p-6 shadow-2xl space-y-5 animate-in fade-in zoom-in duration-150">
                        <div className="flex items-center justify-between border-b border-border pb-3">
                            <h2 className="text-xl font-bold">Create Collaboration Project</h2>
                            <button onClick={() => setIsModalOpen(false)} className="text-muted-foreground hover:text-foreground">
                                <X className="h-5 w-5" />
                            </button>
                        </div>
                        <form onSubmit={handleCreateProject} className="space-y-4">
                            <div>
                                <label className="block text-sm font-medium mb-1">Project Title *</label>
                                <input
                                    type="text"
                                    required
                                    value={formData.projectTitle}
                                    onChange={e => setFormData({ ...formData, projectTitle: e.target.value })}
                                    placeholder="e.g. AI-Powered Smart Campus App"
                                    className="w-full px-3 py-2 border border-border rounded-md bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary"
                                />
                            </div>

                            <div>
                                <label className="block text-sm font-medium mb-1">Description *</label>
                                <textarea
                                    required
                                    rows={3}
                                    value={formData.description}
                                    onChange={e => setFormData({ ...formData, description: e.target.value })}
                                    placeholder="Describe the project goal and scope..."
                                    className="w-full px-3 py-2 border border-border rounded-md bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary"
                                />
                            </div>

                            <div>
                                <label className="block text-sm font-medium mb-1">Required Skills (Comma-separated)</label>
                                <input
                                    type="text"
                                    value={formData.requiredSkills}
                                    onChange={e => setFormData({ ...formData, requiredSkills: e.target.value })}
                                    placeholder="e.g. React, Node.js, Python, Figma"
                                    className="w-full px-3 py-2 border border-border rounded-md bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary"
                                />
                            </div>

                            <div className="grid grid-cols-2 gap-4">
                                <div>
                                    <label className="block text-sm font-medium mb-1">Total Members Wanted</label>
                                    <input
                                        type="number"
                                        min={1}
                                        max={50}
                                        value={formData.numberOfMembers}
                                        onChange={e => setFormData({ ...formData, numberOfMembers: Number(e.target.value) })}
                                        className="w-full px-3 py-2 border border-border rounded-md bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary"
                                    />
                                </div>
                                <div>
                                    <label className="block text-sm font-medium mb-1">Deadline (Optional)</label>
                                    <input
                                        type="date"
                                        value={formData.deadline}
                                        onChange={e => setFormData({ ...formData, deadline: e.target.value })}
                                        className="w-full px-3 py-2 border border-border rounded-md bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary"
                                    />
                                </div>
                            </div>

                            <div className="flex justify-end gap-3 pt-2">
                                <button
                                    type="button"
                                    onClick={() => setIsModalOpen(false)}
                                    className="px-4 py-2 border border-border rounded-md text-sm font-medium hover:bg-muted"
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    disabled={submitting}
                                    className="px-4 py-2 bg-primary text-primary-foreground rounded-md text-sm font-medium hover:bg-primary/90 disabled:opacity-50"
                                >
                                    {submitting ? 'Creating...' : 'Create Project'}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
};

