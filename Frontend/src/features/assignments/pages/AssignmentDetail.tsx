import React, { useEffect, useState } from 'react';
import { useParams, Link } from 'react-router-dom';
import { apiClient } from '../../../api/axios';
import { useAuthStore } from '../../../stores/authStore';
import { FileText, Clock, ArrowLeft, ExternalLink, Send, CheckCircle2, AlertCircle, Award, User, RefreshCw } from 'lucide-react';
import { toast } from 'sonner';

export const AssignmentDetail = () => {
    const { id } = useParams<{ id: string }>();
    const { user } = useAuthStore();

    const [assignment, setAssignment] = useState<any>(null);
    const [loading, setLoading] = useState(true);
    const [googleDriveUrl, setGoogleDriveUrl] = useState('');
    const [submitting, setSubmitting] = useState(false);

    const isTeacher = user?.role === 'Teacher' || user?.role === 'Admin';

    const fetchAssignment = async () => {
        try {
            const res = await apiClient.get(`/assignments/${id}`);
            const data = res.data.data;
            setAssignment(data);
            if (data?.mySubmission?.googleDriveUrl) {
                setGoogleDriveUrl(data.mySubmission.googleDriveUrl);
            }
        } catch (err: any) {
            toast.error(err.response?.data?.message || 'Failed to load assignment details.');
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        fetchAssignment();
    }, [id]);

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        if (!googleDriveUrl.trim()) {
            toast.error('Please enter a valid Google Drive or Project link URL.');
            return;
        }

        setSubmitting(true);
        try {
            const isResubmit = !!assignment?.mySubmission;
            const endpoint = isResubmit ? `/assignments/${id}/resubmit` : `/assignments/${id}/submit`;
            const method = isResubmit ? 'put' : 'post';

            const res = await apiClient[method](endpoint, { googleDriveUrl: googleDriveUrl.trim() });
            toast.success(res.data?.message || 'Assignment submitted successfully!');
            fetchAssignment();
        } catch (err: any) {
            toast.error(err.response?.data?.message || 'Failed to submit assignment.');
        } finally {
            setSubmitting(false);
        }
    };

    if (loading) {
        return <div className="p-8 text-center animate-pulse text-muted-foreground font-medium">Loading assignment...</div>;
    }

    if (!assignment) {
        return (
            <div className="max-w-4xl mx-auto p-8 text-center bg-card border border-border rounded-xl">
                <AlertCircle className="h-12 w-12 text-destructive mx-auto mb-3" />
                <h2 className="text-xl font-bold">Assignment Not Found</h2>
                <p className="text-muted-foreground text-sm mt-1">This assignment may have been removed or does not exist.</p>
                <Link to="/assignments" className="mt-4 inline-flex items-center gap-2 text-primary font-semibold hover:underline text-sm">
                    <ArrowLeft className="h-4 w-4" /> Back to Assignments
                </Link>
            </div>
        );
    }

    const isOverdue = new Date(assignment.dueDate) < new Date();
    const mySubmission = assignment.mySubmission;

    return (
        <div className="max-w-4xl mx-auto space-y-6">
            <div className="flex items-center justify-between">
                <Link to="/assignments" className="inline-flex items-center gap-2 text-sm text-muted-foreground hover:text-foreground font-medium transition-colors">
                    <ArrowLeft className="h-4 w-4" /> Back to Assignments
                </Link>

                {isTeacher && (
                    <Link
                        to={`/assignments/${id}/grade`}
                        className="inline-flex items-center gap-2 bg-primary text-primary-foreground hover:bg-primary/90 px-4 py-2 rounded-lg text-sm font-semibold shadow-sm transition-colors"
                    >
                        <Award className="h-4 w-4" /> Open Grading Dashboard
                    </Link>
                )}
            </div>

            {/* Header Card */}
            <div className="bg-card border border-border rounded-xl p-6 sm:p-8 shadow-sm space-y-4 relative overflow-hidden">
                <div className={`absolute top-0 left-0 w-2 h-full ${isOverdue ? 'bg-destructive' : 'bg-primary'}`} />

                <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
                    <div>
                        <div className="flex items-center gap-2">
                            <span className="px-2.5 py-0.5 rounded-full text-xs font-bold uppercase tracking-wider bg-primary/10 text-primary">
                                {assignment.subject || 'Coursework'}
                            </span>
                            {assignment.allowResubmission && (
                                <span className="px-2.5 py-0.5 rounded-full text-xs font-bold uppercase tracking-wider bg-secondary/20 text-secondary">
                                    Resubmission Allowed
                                </span>
                            )}
                        </div>
                        <h1 className="text-2xl sm:text-3xl font-bold tracking-tight mt-2">{assignment.title}</h1>
                        <p className="text-sm text-muted-foreground flex items-center gap-2 mt-1">
                            <User className="h-4 w-4" /> Posted by {assignment.createdByName || 'Instructor'}
                        </p>
                    </div>

                    <div className="bg-muted/50 border border-border rounded-xl p-4 flex flex-col items-start sm:items-end shrink-0">
                        <span className="text-xs text-muted-foreground uppercase font-bold tracking-wider">Due Date</span>
                        <div className={`flex items-center gap-1.5 font-bold text-sm mt-0.5 ${isOverdue ? 'text-destructive' : 'text-foreground'}`}>
                            <Clock className="h-4 w-4" />
                            {new Date(assignment.dueDate).toLocaleString()}
                        </div>
                        <span className="text-xs text-muted-foreground mt-1">Max Marks: <strong>{assignment.maximumMarks}</strong></span>
                    </div>
                </div>

                <div className="border-t border-border pt-4 text-foreground/90 leading-relaxed text-sm whitespace-pre-line">
                    {assignment.description}
                </div>
            </div>

            {/* Student Submission Card */}
            {!isTeacher && (
                <div className="bg-card border border-border rounded-xl p-6 sm:p-8 shadow-sm space-y-6">
                    <div className="flex items-center justify-between border-b border-border pb-4">
                        <h2 className="text-xl font-bold flex items-center gap-2">
                            <FileText className="h-5 w-5 text-primary" />
                            Your Project Submission
                        </h2>
                        {mySubmission ? (
                            <span className={`inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-xs font-bold ${
                                mySubmission.status === 'Graded' ? 'bg-green-500/10 text-green-600 border border-green-500/20' :
                                mySubmission.status === 'Late' ? 'bg-amber-500/10 text-amber-600 border border-amber-500/20' :
                                'bg-primary/10 text-primary border border-primary/20'
                            }`}>
                                <CheckCircle2 className="h-3.5 w-3.5" />
                                Status: {mySubmission.status}
                            </span>
                        ) : (
                            <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-xs font-bold bg-muted text-muted-foreground border border-border">
                                <AlertCircle className="h-3.5 w-3.5" />
                                Not Submitted Yet
                            </span>
                        )}
                    </div>

                    {/* If submission is graded, show evaluation card */}
                    {mySubmission?.status === 'Graded' && (
                        <div className="p-5 bg-green-500/5 border border-green-500/20 rounded-xl space-y-2">
                            <div className="flex items-center justify-between">
                                <h3 className="font-bold text-green-700 flex items-center gap-2">
                                    <Award className="h-5 w-5" /> Evaluation Result
                                </h3>
                                <span className="text-lg font-black text-green-700">
                                    {mySubmission.marks} / {assignment.maximumMarks} Marks
                                </span>
                            </div>
                            {mySubmission.teacherFeedback && (
                                <p className="text-sm text-foreground/80 pt-1">
                                    <strong>Teacher Feedback:</strong> "{mySubmission.teacherFeedback}"
                                </p>
                            )}
                        </div>
                    )}

                    {/* Submission form */}
                    <form onSubmit={handleSubmit} className="space-y-4">
                        <div>
                            <label className="block text-sm font-bold mb-2 text-foreground">
                                Google Drive / Project Link URL *
                            </label>
                            <p className="text-xs text-muted-foreground mb-3">
                                Please upload your project file, document, or repository to Google Drive and paste the shareable view/edit link below.
                            </p>
                            <div className="relative">
                                <input
                                    type="url"
                                    required
                                    value={googleDriveUrl}
                                    onChange={e => setGoogleDriveUrl(e.target.value)}
                                    placeholder="https://drive.google.com/file/d/... or https://docs.google.com/..."
                                    className="w-full pl-4 pr-10 py-3 border border-border rounded-lg bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary font-mono"
                                    disabled={mySubmission?.status === 'Graded' && !assignment.allowResubmission}
                                />
                                {googleDriveUrl && (
                                    <a
                                        href={googleDriveUrl}
                                        target="_blank"
                                        rel="noopener noreferrer"
                                        className="absolute right-3 top-3.5 text-muted-foreground hover:text-primary transition-colors"
                                        title="Test Open Link"
                                    >
                                        <ExternalLink className="h-4 w-4" />
                                    </a>
                                )}
                            </div>
                        </div>

                        {mySubmission && (
                            <div className="text-xs text-muted-foreground flex items-center justify-between bg-muted/30 p-3 rounded-lg border border-border/60">
                                <span>Submitted on: {new Date(mySubmission.submittedAt).toLocaleString()}</span>
                                <a
                                    href={mySubmission.viewUrl || mySubmission.googleDriveUrl}
                                    target="_blank"
                                    rel="noopener noreferrer"
                                    className="text-primary font-semibold hover:underline flex items-center gap-1"
                                >
                                    View Link <ExternalLink className="h-3 w-3" />
                                </a>
                            </div>
                        )}

                        <div className="flex justify-end pt-2">
                            <button
                                type="submit"
                                disabled={submitting || (mySubmission?.status === 'Graded' && !assignment.allowResubmission)}
                                className="inline-flex items-center gap-2 px-6 py-3 bg-primary text-primary-foreground rounded-lg font-bold text-sm hover:bg-primary/90 disabled:opacity-50 transition-colors shadow-md cursor-pointer"
                            >
                                {mySubmission ? <RefreshCw className="h-4 w-4" /> : <Send className="h-4 w-4" />}
                                {submitting ? 'Submitting...' : mySubmission ? 'Resubmit Project' : 'Submit Project URL'}
                            </button>
                        </div>
                    </form>
                </div>
            )}
        </div>
    );
};
