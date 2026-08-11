import React, { useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import { apiClient } from '../../../api/axios';
import { CheckCircle2, XCircle } from 'lucide-react';
import { toast } from 'sonner';

export const GradingDashboard = () => {
    const { id } = useParams();
    const [submissions, setSubmissions] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);
    const [selectedSubmission, setSelectedSubmission] = useState<any>(null);
    const [gradeScore, setGradeScore] = useState('');
    const [gradeFeedback, setGradeFeedback] = useState('');

    useEffect(() => {
        fetchSubmissions();
    }, [id]);

    const fetchSubmissions = async () => {
        try {
            const res = await apiClient.get(`/assignments/${id}/submissions`);
            setSubmissions(res.data.data);
        } catch {
            toast.error('Failed to load submissions.');
        } finally {
            setLoading(false);
        }
    };

    const submitGrade = async () => {
        if (!selectedSubmission) return;
        try {
            await apiClient.put(`/assignments/submissions/${selectedSubmission.id}/grade`, {
                marks: Number(gradeScore),
                feedback: gradeFeedback
            });
            toast.success('Graded successfully!');
            setSelectedSubmission(null);
            setGradeScore('');
            setGradeFeedback('');
            fetchSubmissions();
        } catch (err: any) {
            toast.error(err.response?.data?.message || 'Grading failed.');
        }
    };

    if (loading) return <div className="p-8 text-center animate-pulse">Loading grading dashboard...</div>;

    return (
        <div className="max-w-6xl mx-auto grid grid-cols-1 md:grid-cols-3 gap-6">
            <div className="md:col-span-1 border border-border bg-card rounded-xl p-4 h-fit max-h-[80vh] overflow-y-auto shadow-sm">
                <h2 className="font-bold text-lg mb-4 sticky top-0 bg-card py-2 border-b border-border">Submissions</h2>
                <div className="space-y-2">
                    {submissions.map(s => (
                        <button
                            key={s.id}
                            onClick={() => { setSelectedSubmission(s); setGradeScore(s.marks?.toString() || ''); setGradeFeedback(s.teacherFeedback || ''); }}
                            className={`w-full text-left p-3 rounded-lg border flex flex-col gap-1 transition-colors ${selectedSubmission?.id === s.id ? 'bg-primary text-primary-foreground border-primary' : 'bg-muted/50 border-border hover:bg-muted'}`}
                        >
                            <div className="flex justify-between items-center w-full">
                                <span className="font-semibold text-sm truncate">{s.studentName}</span>
                                {s.status === 'Graded' ? <CheckCircle2 className="h-4 w-4 text-green-500" /> : <XCircle className="h-4 w-4 text-muted-foreground" />}
                            </div>
                            <div className={`text-xs ${selectedSubmission?.id === s.id ? 'text-primary-foreground/80' : 'text-muted-foreground'}`}>
                                {s.rollNumber ? `Roll: ${s.rollNumber} • ` : ''}{s.status} &bull; {s.submittedAt ? new Date(s.submittedAt).toLocaleDateString() : 'N/A'}
                            </div>
                        </button>
                    ))}
                    {submissions.length === 0 && <p className="text-sm text-muted-foreground text-center py-4">No submissions yet.</p>}
                </div>
            </div>

            <div className="md:col-span-2 border border-border bg-card rounded-xl p-6 shadow-sm min-h-[50vh]">
                {!selectedSubmission ? (
                    <div className="h-full flex items-center justify-center text-muted-foreground">
                        Select a submission to grade
                    </div>
                ) : (
                    <div className="space-y-6">
                        <div className="flex items-start justify-between border-b border-border pb-4">
                            <div>
                                <h2 className="text-2xl font-bold">{selectedSubmission.studentName}</h2>
                                {selectedSubmission.rollNumber && <p className="text-xs text-muted-foreground">Roll No: {selectedSubmission.rollNumber}</p>}
                                <p className="text-primary font-medium text-sm mt-1">Status: {selectedSubmission.status}</p>
                            </div>
                            <a
                                href={selectedSubmission.viewUrl || selectedSubmission.googleDriveUrl}
                                target="_blank"
                                rel="noreferrer"
                                className="bg-primary text-primary-foreground hover:bg-primary/90 px-4 py-2 rounded text-sm font-semibold border border-border transition-colors flex items-center gap-1.5 shadow-sm"
                            >
                                Open Google Drive Link
                            </a>
                        </div>

                        <div className="space-y-4 pt-4 border-b border-border pb-6">
                            <div>
                                <label className="text-sm font-semibold mb-1 block">Marks Awarded</label>
                                <input
                                    type="number"
                                    value={gradeScore}
                                    onChange={e => setGradeScore(e.target.value)}
                                    className="flex h-10 w-full md:w-1/3 rounded-md border border-input bg-background px-3 py-2 text-sm"
                                />
                            </div>
                            <div>
                                <label className="text-sm font-semibold mb-1 block">Feedback</label>
                                <textarea
                                    value={gradeFeedback}
                                    onChange={e => setGradeFeedback(e.target.value)}
                                    className="flex min-h-[100px] w-full rounded-md border border-input bg-background px-3 py-2 text-sm"
                                />
                            </div>
                        </div>

                        <div className="flex justify-end pt-4">
                            <button
                                onClick={submitGrade}
                                disabled={selectedSubmission.status !== 'Submitted' && selectedSubmission.status !== 'Late'}
                                className="bg-primary text-primary-foreground px-6 py-2 rounded-md font-bold hover:bg-primary/90 disabled:opacity-50"
                            >
                                Submit Grade
                            </button>
                        </div>
                    </div>
                )}
            </div>
        </div>
    );
}
