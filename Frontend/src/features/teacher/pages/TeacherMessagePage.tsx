import React, { useEffect, useState } from 'react';
import { apiClient } from '../../../api/axios';
import { MessageSquare, Send, Tag, CheckCircle2, ArrowLeft, Eye, EyeOff, Users, BarChart3 } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { toast } from 'sonner';

export const TeacherMessagePage = () => {
    const navigate = useNavigate();
    const [activeTab, setActiveTab] = useState<'compose' | 'insights'>('compose');
    const [tags, setTags] = useState<any[]>([]);
    const [loadingTags, setLoadingTags] = useState(true);
    const [selectedTagIds, setSelectedTagIds] = useState<string[]>([]);
    const [submitting, setSubmitting] = useState(false);

    // Insights state
    const [sentAnnouncements, setSentAnnouncements] = useState<any[]>([]);
    const [loadingInsights, setLoadingInsights] = useState(false);

    const [formData, setFormData] = useState({
        title: '',
        message: '',
        category: 0, // General
        priority: 1 // Medium
    });

    useEffect(() => {
        apiClient.get('/tags')
            .then(res => {
                setTags(res.data.data || []);
            })
            .catch(() => toast.error('Failed to load tags'))
            .finally(() => setLoadingTags(false));
    }, []);

    const fetchSentInsights = async () => {
        setLoadingInsights(true);
        try {
            const res = await apiClient.get('/announcements?pageSize=50');
            const items = res.data.data?.items || res.data.data || [];
            // Fetch stats for each announcement
            const itemsWithStats = await Promise.all(
                items.map(async (ann: any) => {
                    try {
                        const statsRes = await apiClient.get(`/announcements/${ann.id}/stats`);
                        return { ...ann, stats: statsRes.data.data };
                    } catch {
                        return { ...ann, stats: null };
                    }
                })
            );
            setSentAnnouncements(itemsWithStats);
        } catch {
            toast.error('Failed to load message statistics');
        } finally {
            setLoadingInsights(false);
        }
    };

    useEffect(() => {
        if (activeTab === 'insights') {
            fetchSentInsights();
        }
    }, [activeTab]);

    const toggleTag = (tagId: string) => {
        setSelectedTagIds(prev =>
            prev.includes(tagId) ? prev.filter(id => id !== tagId) : [...prev, tagId]
        );
    };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        if (!formData.title.trim() || !formData.message.trim()) {
            toast.error('Please fill in both title and message content.');
            return;
        }

        setSubmitting(true);
        try {
            const payload = {
                title: formData.title,
                message: formData.message,
                category: Number(formData.category),
                priority: Number(formData.priority),
                targetTagIds: selectedTagIds
            };

            const res = await apiClient.post('/announcements', payload);
            const reach = res.data.data?.studentsReached ?? 0;
            toast.success(`Message sent successfully! Reached ${reach} student(s).`);
            setFormData({ title: '', message: '', category: 0, priority: 1 });
            setSelectedTagIds([]);
            setActiveTab('insights');
        } catch (err: any) {
            toast.error(err.response?.data?.message || 'Failed to send message.');
        } finally {
            setSubmitting(false);
        }
    };

    return (
        <div className="max-w-4xl mx-auto space-y-6">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
                <div className="flex items-center gap-3">
                    <Link to="/dashboard" className="p-2 border border-border rounded-lg hover:bg-muted transition-colors">
                        <ArrowLeft className="h-5 w-5 text-muted-foreground" />
                    </Link>
                    <div>
                        <h1 className="text-3xl font-bold tracking-tight flex items-center gap-2">
                            <MessageSquare className="h-7 w-7 text-primary" />
                            Message & Announcement Center
                        </h1>
                        <p className="text-muted-foreground text-sm">
                            Broadcast announcements or send targeted personal messages to tagged students with seen/read tracking.
                        </p>
                    </div>
                </div>

                <div className="flex bg-muted/60 p-1 rounded-lg border border-border shrink-0">
                    <button
                        onClick={() => setActiveTab('compose')}
                        className={`px-4 py-2 rounded-md text-xs font-bold transition-all ${
                            activeTab === 'compose'
                                ? 'bg-primary text-primary-foreground shadow'
                                : 'text-muted-foreground hover:text-foreground'
                        }`}
                    >
                        Compose Message
                    </button>
                    <button
                        onClick={() => setActiveTab('insights')}
                        className={`px-4 py-2 rounded-md text-xs font-bold transition-all flex items-center gap-1.5 ${
                            activeTab === 'insights'
                                ? 'bg-primary text-primary-foreground shadow'
                                : 'text-muted-foreground hover:text-foreground'
                        }`}
                    >
                        <BarChart3 className="h-3.5 w-3.5" /> Seen & Read Insights
                    </button>
                </div>
            </div>

            {activeTab === 'compose' && (
                <form onSubmit={handleSubmit} className="bg-card border border-border rounded-xl p-8 shadow-sm space-y-6">
                    <div>
                        <label className="block text-sm font-semibold mb-2">Message Title *</label>
                        <input
                            type="text"
                            required
                            value={formData.title}
                            onChange={e => setFormData({ ...formData, title: e.target.value })}
                            placeholder="e.g. Mandatory Placement Orientation Notice"
                            className="w-full px-4 py-2.5 border border-border rounded-lg bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary"
                        />
                    </div>

                    <div>
                        <label className="block text-sm font-semibold mb-2">Message Content *</label>
                        <textarea
                            required
                            rows={5}
                            value={formData.message}
                            onChange={e => setFormData({ ...formData, message: e.target.value })}
                            placeholder="Write your detailed announcement message here..."
                            className="w-full px-4 py-2.5 border border-border rounded-lg bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary"
                        />
                    </div>

                    <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
                        <div>
                            <label className="block text-sm font-semibold mb-2">Category</label>
                            <select
                                value={formData.category}
                                onChange={e => setFormData({ ...formData, category: Number(e.target.value) })}
                                className="w-full px-4 py-2.5 border border-border rounded-lg bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary"
                            >
                                <option value={0}>General</option>
                                <option value={1}>Academic</option>
                                <option value={2}>Placement</option>
                                <option value={3}>Event</option>
                                <option value={4}>Exam</option>
                                <option value={5}>Urgent</option>
                            </select>
                        </div>

                        <div>
                            <label className="block text-sm font-semibold mb-2">Priority Level</label>
                            <select
                                value={formData.priority}
                                onChange={e => setFormData({ ...formData, priority: Number(e.target.value) })}
                                className="w-full px-4 py-2.5 border border-border rounded-lg bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary"
                            >
                                <option value={0}>Low</option>
                                <option value={1}>Medium</option>
                                <option value={2}>High</option>
                                <option value={3}>Emergency</option>
                            </select>
                        </div>
                    </div>

                    <div className="border-t border-border pt-6">
                        <label className="block text-sm font-semibold mb-2 flex items-center gap-2">
                            <Tag className="h-4 w-4 text-primary" />
                            Target Student Tags (Optional)
                        </label>
                        <p className="text-xs text-muted-foreground mb-4">
                            Select tags to send a personalized message to specific students. <strong>Leave empty to send as a common broadcast to ALL students.</strong>
                        </p>

                        {loadingTags ? (
                            <div className="p-4 text-center text-sm animate-pulse text-muted-foreground">Loading tags...</div>
                        ) : tags.length === 0 ? (
                            <div className="p-4 border border-dashed rounded-lg text-center text-sm text-muted-foreground">
                                No tags found. Create custom tags in Tag Management or send without tags to broadcast to all students.
                            </div>
                        ) : (
                            <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 gap-3">
                                {tags.map(t => {
                                    const isSelected = selectedTagIds.includes(t.id);
                                    return (
                                        <button
                                            type="button"
                                            key={t.id}
                                            onClick={() => toggleTag(t.id)}
                                            className={`flex items-center gap-2 px-3 py-2 rounded-lg border text-sm font-medium transition-all cursor-pointer text-left ${
                                                isSelected
                                                    ? 'bg-primary text-primary-foreground border-primary shadow-sm'
                                                    : 'bg-card border-border hover:bg-muted text-foreground'
                                            }`}
                                        >
                                            <CheckCircle2 className={`h-4 w-4 shrink-0 ${isSelected ? 'text-primary-foreground' : 'text-muted-foreground'}`} />
                                            <span className="truncate">#{t.name}</span>
                                        </button>
                                    );
                                })}
                            </div>
                        )}
                    </div>

                    <div className="flex items-center justify-between border-t border-border pt-6">
                        <span className="text-xs text-muted-foreground font-medium">
                            {selectedTagIds.length === 0 ? 'Common Broadcast (All Students)' : `${selectedTagIds.length} tag(s) selected`}
                        </span>
                        <div className="flex gap-3">
                            <button
                                type="button"
                                onClick={() => navigate('/dashboard')}
                                className="px-5 py-2.5 border border-border rounded-lg text-sm font-medium hover:bg-muted transition-colors"
                            >
                                Cancel
                            </button>
                            <button
                                type="submit"
                                disabled={submitting}
                                className="inline-flex items-center gap-2 px-6 py-2.5 bg-primary text-primary-foreground rounded-lg text-sm font-medium hover:bg-primary/90 disabled:opacity-50 transition-colors shadow-sm"
                            >
                                <Send className="h-4 w-4" />
                                {submitting ? 'Sending...' : 'Send Message'}
                            </button>
                        </div>
                    </div>
                </form>
            )}

            {activeTab === 'insights' && (
                <div className="space-y-4">
                    {loadingInsights ? (
                        <div className="p-8 text-center animate-pulse text-muted-foreground">
                            Loading delivery & seen statistics...
                        </div>
                    ) : sentAnnouncements.length === 0 ? (
                        <div className="p-12 text-center bg-card border border-dashed rounded-xl text-muted-foreground">
                            No sent messages found yet.
                        </div>
                    ) : (
                        sentAnnouncements.map((ann: any) => {
                            const stats = ann.stats;
                            const readCount = stats?.readCount ?? 0;
                            const unreadCount = stats?.unreadCount ?? 0;
                            const totalReached = stats?.studentsReached ?? (ann.studentsReached || 0);

                            return (
                                <div key={ann.id} className="bg-card border border-border rounded-xl p-6 shadow-sm space-y-4">
                                    <div className="flex items-start justify-between">
                                        <div>
                                            <h2 className="text-lg font-bold text-foreground">{ann.title}</h2>
                                            <p className="text-xs text-muted-foreground mt-0.5">
                                                Sent on {new Date(ann.createdAt).toLocaleString()} by {ann.createdByName || 'Faculty'}
                                            </p>
                                        </div>
                                        <div className="flex gap-1.5 flex-wrap">
                                            {ann.targetTagNames && ann.targetTagNames.length > 0 ? (
                                                ann.targetTagNames.map((t: string) => (
                                                    <span key={t} className="text-xs bg-primary/10 text-primary px-2.5 py-1 rounded-full font-semibold">
                                                        #{t}
                                                    </span>
                                                ))
                                            ) : (
                                                <span className="text-xs bg-secondary text-secondary-foreground px-2.5 py-1 rounded-full font-semibold">
                                                    Common Broadcast
                                                </span>
                                            )}
                                        </div>
                                    </div>

                                    <p className="text-sm text-foreground/80 bg-muted/30 p-3 rounded-lg border border-border/40 whitespace-pre-wrap">
                                        {ann.message || ann.content}
                                    </p>

                                    <div className="grid grid-cols-3 gap-3 border-t border-border pt-4">
                                        <div className="flex items-center gap-3 p-3 bg-green-500/10 border border-green-500/20 rounded-lg">
                                            <Eye className="h-5 w-5 text-green-600" />
                                            <div>
                                                <div className="text-lg font-extrabold text-green-700">{readCount}</div>
                                                <div className="text-[11px] font-bold text-muted-foreground uppercase">Saw Message (Seen)</div>
                                            </div>
                                        </div>

                                        <div className="flex items-center gap-3 p-3 bg-amber-500/10 border border-amber-500/20 rounded-lg">
                                            <EyeOff className="h-5 w-5 text-amber-600" />
                                            <div>
                                                <div className="text-lg font-extrabold text-amber-700">{unreadCount}</div>
                                                <div className="text-[11px] font-bold text-muted-foreground uppercase">Not Seen (Pending)</div>
                                            </div>
                                        </div>

                                        <div className="flex items-center gap-3 p-3 bg-primary/10 border border-primary/20 rounded-lg">
                                            <Users className="h-5 w-5 text-primary" />
                                            <div>
                                                <div className="text-lg font-extrabold text-primary">{totalReached}</div>
                                                <div className="text-[11px] font-bold text-muted-foreground uppercase">Total Reached</div>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            );
                        })
                    )}
                </div>
            )}
        </div>
    );
};
