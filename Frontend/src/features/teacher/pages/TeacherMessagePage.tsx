import React, { useEffect, useState } from 'react';
import { apiClient } from '../../../api/axios';
import { MessageSquare, Send, Tag, CheckCircle2, ArrowLeft } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { toast } from 'sonner';

export const TeacherMessagePage = () => {
    const navigate = useNavigate();
    const [tags, setTags] = useState<any[]>([]);
    const [loadingTags, setLoadingTags] = useState(true);
    const [selectedTagIds, setSelectedTagIds] = useState<string[]>([]);
    const [submitting, setSubmitting] = useState(false);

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

        if (selectedTagIds.length === 0) {
            toast.error('Please select at least one tag to target students.');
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
            navigate('/dashboard');
        } catch (err: any) {
            toast.error(err.response?.data?.message || 'Failed to send message.');
        } finally {
            setSubmitting(false);
        }
    };

    return (
        <div className="max-w-4xl mx-auto space-y-6">
            <div className="flex items-center gap-3">
                <Link to="/dashboard" className="p-2 border border-border rounded-lg hover:bg-muted transition-colors">
                    <ArrowLeft className="h-5 w-5 text-muted-foreground" />
                </Link>
                <div>
                    <h1 className="text-3xl font-bold tracking-tight flex items-center gap-2">
                        <MessageSquare className="h-7 w-7 text-primary" />
                        Write Message to Tagged Students
                    </h1>
                    <p className="text-muted-foreground text-sm">
                        Send targeted personal announcements directly to students matching specific tags.
                    </p>
                </div>
            </div>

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
                        Select Target Student Tags *
                    </label>
                    <p className="text-xs text-muted-foreground mb-4">
                        Only students who hold at least one of the selected tags will receive this personal message.
                    </p>

                    {loadingTags ? (
                        <div className="p-4 text-center text-sm animate-pulse text-muted-foreground">Loading tags...</div>
                    ) : tags.length === 0 ? (
                        <div className="p-4 border border-dashed rounded-lg text-center text-sm text-muted-foreground">
                            No tags found. Please create tags first or contact system admin.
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
                        {selectedTagIds.length} tag(s) selected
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
        </div>
    );
};
