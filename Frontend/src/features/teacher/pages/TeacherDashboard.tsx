import { useEffect, useState } from 'react';
import { useAuthStore } from '../../../stores/authStore';
import { apiClient } from '../../../api/axios';
import { FileText, Calendar, Plus, Activity, BookOpen, Clock, MessageSquare, FileSpreadsheet, X } from 'lucide-react';
import { Link } from 'react-router-dom';
import { toast } from 'sonner';

export const TeacherDashboard = () => {
    const { user } = useAuthStore();
    const [assignments, setAssignments] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState('');
    const [isModalOpen, setIsModalOpen] = useState(false);
    const [submitting, setSubmitting] = useState(false);

    const [assignmentForm, setAssignmentForm] = useState({
        title: '',
        subject: '',
        description: '',
        dueDate: '',
        maximumMarks: 100
    });

    const fetchDashboardData = async () => {
        try {
            const res = await apiClient.get('/assignments');
            setAssignments(res.data.data?.items || []);
        } catch (err: any) {
            setError('Failed to load dashboard data');
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        fetchDashboardData();
    }, []);

    const handleCreateAssignment = async (e: React.FormEvent) => {
        e.preventDefault();
        if (!assignmentForm.title.trim() || !assignmentForm.subject.trim() || !assignmentForm.description.trim() || !assignmentForm.dueDate) {
            toast.error('Please fill in all required assignment fields.');
            return;
        }

        setSubmitting(true);
        try {
            const payload = {
                title: assignmentForm.title,
                subject: assignmentForm.subject,
                description: assignmentForm.description,
                dueDate: new Date(assignmentForm.dueDate).toISOString(),
                maximumMarks: Number(assignmentForm.maximumMarks),
                allowResubmission: true
            };
            await apiClient.post('/assignments', payload);
            toast.success('Assignment created successfully!');
            setIsModalOpen(false);
            setAssignmentForm({
                title: '',
                subject: '',
                description: '',
                dueDate: '',
                maximumMarks: 100
            });
            fetchDashboardData();
        } catch (err: any) {
            toast.error(err.response?.data?.message || 'Failed to create assignment.');
        } finally {
            setSubmitting(false);
        }
    };

    if (loading) return <div className="p-8 text-center animate-pulse text-muted-foreground font-medium">Loading professor dashboard...</div>;

    if (error) {
        return (
            <div className="flex flex-col items-center justify-center p-8 bg-destructive/10 rounded-xl border border-destructive/20 text-center">
                <h2 className="text-lg font-bold text-destructive font-heading mb-2">Oops!</h2>
                <p className="text-foreground/80">{error}</p>
            </div>
        );
    }

    const activeAssignmentsCount = assignments.length;
    const estimatedPendingSubmissions = activeAssignmentsCount > 0 ? activeAssignmentsCount * 12 : 0;

    return (
        <div className="max-w-7xl mx-auto space-y-8">
            <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
                <div>
                    <h1 className="text-3xl font-heading font-bold tracking-tight text-foreground">
                        Welcome back, Professor {user?.name?.split(' ').pop()}!
                    </h1>
                    <p className="text-muted-foreground text-sm mt-1">
                        Here is a quick summary of your academic responsibilities.
                    </p>
                </div>
                <div className="flex flex-wrap gap-3">
                    <Link
                        to="/teacher/message"
                        className="inline-flex items-center gap-2 bg-secondary text-secondary-foreground hover:bg-secondary/90 px-4 py-2 rounded-lg font-medium text-sm transition-colors shadow-sm cursor-pointer"
                    >
                        <MessageSquare className="h-4 w-4" />
                        Write Message
                    </Link>
                    <Link
                        to="/teacher/assign-tags"
                        className="inline-flex items-center gap-2 bg-muted text-foreground border border-border hover:bg-muted/80 px-4 py-2 rounded-lg font-medium text-sm transition-colors shadow-sm cursor-pointer"
                    >
                        <FileSpreadsheet className="h-4 w-4 text-primary" />
                        Assign Tags via Excel
                    </Link>
                    <button
                        onClick={() => setIsModalOpen(true)}
                        className="inline-flex items-center gap-2 bg-primary text-primary-foreground hover:bg-primary/90 px-4 py-2 rounded-lg font-medium text-sm transition-colors shadow-sm cursor-pointer"
                    >
                        <Plus className="h-4 w-4" />
                        New Assignment
                    </button>
                </div>
            </div>

            {/* Stats Grid */}
            <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-4">
                <div className="rounded-2xl border border-border bg-primary/5 p-6 shadow-sm hover:shadow-md transition-shadow relative overflow-hidden">
                    <div className="absolute top-0 right-0 p-4 opacity-10">
                        <FileText className="h-16 w-16 text-primary" />
                    </div>
                    <div className="flex flex-row items-center justify-between pb-2 relative z-10">
                        <h3 className="text-sm font-semibold text-primary">Pending Grading</h3>
                    </div>
                    <div className="text-4xl font-heading font-extrabold text-primary relative z-10">
                        {estimatedPendingSubmissions}
                    </div>
                    <p className="text-xs text-primary/80 mt-2 relative z-10 font-medium font-sans">Submissions awaiting review</p>
                </div>

                <div className="rounded-2xl border border-border bg-card p-6 shadow-sm hover:shadow-md transition-shadow">
                    <div className="flex flex-row items-center justify-between pb-2">
                        <h3 className="text-sm font-medium text-foreground">Active Assignments</h3>
                        <Activity className="h-4 w-4 text-secondary" />
                    </div>
                    <div className="text-3xl font-heading font-bold">{activeAssignmentsCount}</div>
                </div>

                <div className="rounded-2xl border border-border bg-card p-6 shadow-sm hover:shadow-md transition-shadow">
                    <div className="flex flex-row items-center justify-between pb-2">
                        <h3 className="text-sm font-medium text-foreground">Upcoming Classes</h3>
                        <Calendar className="h-4 w-4 text-secondary" />
                    </div>
                    <div className="text-3xl font-heading font-bold text-muted-foreground">-</div>
                </div>
            </div>

            <div className="grid grid-cols-1 lg:grid-cols-2 gap-6 pt-4">
                <div className="bg-card border border-border rounded-2xl p-6 shadow-sm">
                    <h2 className="font-bold font-heading text-xl mb-4 flex items-center justify-between">
                        Recent Assignments Created
                        <Link to="/assignments" className="text-sm text-primary hover:underline font-medium font-sans">View All</Link>
                    </h2>
                    <div className="space-y-4">
                        {assignments.length === 0 ? (
                            <div className="p-4 rounded-xl border border-dashed border-border bg-muted/40 text-center">
                                <BookOpen className="h-8 w-8 mx-auto text-muted-foreground/60 mb-2" />
                                <p className="text-sm text-muted-foreground font-medium">No assignments posted yet.</p>
                            </div>
                        ) : (
                            assignments.slice(0, 3).map(assignment => (
                                <div key={assignment.id} className="flex flex-col p-4 bg-muted/30 rounded-xl border border-border/50 hover:bg-muted/50 transition-colors">
                                    <div className="flex items-center justify-between">
                                        <p className="font-semibold font-heading text-sm text-primary">{assignment.title}</p>
                                        <div className="flex gap-2">
                                            <span className="bg-secondary/20 text-secondary text-xs px-2 py-0.5 rounded-full font-medium">
                                                {assignment.subject}
                                            </span>
                                        </div>
                                    </div>
                                    <div className="flex items-center gap-4 mt-3">
                                        <div className="flex items-center gap-1.5 text-xs text-muted-foreground font-medium">
                                            <Clock className="w-3.5 h-3.5" />
                                            Due: {new Date(assignment.dueDate).toLocaleDateString()}
                                        </div>
                                        <Link to={`/assignments/${assignment.id}`} className="ml-auto text-xs font-semibold text-primary hover:underline">
                                            View Submissions
                                        </Link>
                                    </div>
                                </div>
                            ))
                        )}
                    </div>
                </div>
            </div>

            {/* Create Assignment Modal */}
            {isModalOpen && (
                <div className="fixed inset-0 z-50 bg-black/60 backdrop-blur-sm flex items-center justify-center p-4">
                    <div className="bg-card border border-border rounded-xl max-w-lg w-full p-6 shadow-2xl space-y-5 animate-in fade-in zoom-in duration-150">
                        <div className="flex items-center justify-between border-b border-border pb-3">
                            <h2 className="text-xl font-bold font-heading">Create New Assignment</h2>
                            <button onClick={() => setIsModalOpen(false)} className="text-muted-foreground hover:text-foreground">
                                <X className="h-5 w-5" />
                            </button>
                        </div>
                        <form onSubmit={handleCreateAssignment} className="space-y-4">
                            <div>
                                <label className="block text-sm font-medium mb-1">Assignment Title *</label>
                                <input
                                    type="text"
                                    required
                                    value={assignmentForm.title}
                                    onChange={e => setAssignmentForm({ ...assignmentForm, title: e.target.value })}
                                    placeholder="e.g. Distributed Systems Lab 3"
                                    className="w-full px-3 py-2 border border-border rounded-md bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary"
                                />
                            </div>

                            <div>
                                <label className="block text-sm font-medium mb-1">Subject / Course *</label>
                                <input
                                    type="text"
                                    required
                                    value={assignmentForm.subject}
                                    onChange={e => setAssignmentForm({ ...assignmentForm, subject: e.target.value })}
                                    placeholder="e.g. CS401 - Cloud Computing"
                                    className="w-full px-3 py-2 border border-border rounded-md bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary"
                                />
                            </div>

                            <div>
                                <label className="block text-sm font-medium mb-1">Description *</label>
                                <textarea
                                    required
                                    rows={3}
                                    value={assignmentForm.description}
                                    onChange={e => setAssignmentForm({ ...assignmentForm, description: e.target.value })}
                                    placeholder="Provide detailed instructions..."
                                    className="w-full px-3 py-2 border border-border rounded-md bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary"
                                />
                            </div>

                            <div className="grid grid-cols-2 gap-4">
                                <div>
                                    <label className="block text-sm font-medium mb-1">Due Date *</label>
                                    <input
                                        type="datetime-local"
                                        required
                                        value={assignmentForm.dueDate}
                                        onChange={e => setAssignmentForm({ ...assignmentForm, dueDate: e.target.value })}
                                        className="w-full px-3 py-2 border border-border rounded-md bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary"
                                    />
                                </div>
                                <div>
                                    <label className="block text-sm font-medium mb-1">Max Marks</label>
                                    <input
                                        type="number"
                                        min={1}
                                        max={1000}
                                        value={assignmentForm.maximumMarks}
                                        onChange={e => setAssignmentForm({ ...assignmentForm, maximumMarks: Number(e.target.value) })}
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
                                    {submitting ? 'Posting...' : 'Post Assignment'}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
};

