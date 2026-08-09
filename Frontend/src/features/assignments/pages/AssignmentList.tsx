import React, { useEffect, useState } from 'react';
import { apiClient } from '../../../api/axios';
import { FileText, Clock, AlertCircle, CheckCircle, ArrowRight } from 'lucide-react';
import { Link } from 'react-router-dom';

export const AssignmentList = () => {
    const [assignments, setAssignments] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        apiClient.get('/assignments').then(res => {
            setAssignments(res.data.data.items || res.data.data);
            setLoading(false);
        }).catch(() => setLoading(false));
    }, []);

    return (
        <div className="max-w-6xl mx-auto space-y-6">
            <div className="flex items-center justify-between">
                <div>
                    <h1 className="text-3xl font-bold tracking-tight">Assignments</h1>
                    <p className="text-muted-foreground mt-1">Manage and submit your coursework.</p>
                </div>
            </div>

            {loading ? (
                <div className="animate-pulse space-y-4">
                    {[1, 2, 3].map(i => <div key={i} className="h-24 bg-card border border-border rounded-xl" />)}
                </div>
            ) : (
                <div className="space-y-4">
                    {assignments.map(a => {
                        const isLate = new Date(a.dueDate) < new Date();
                        return (
                            <div key={a.id} className="flex flex-col md:flex-row md:items-center bg-card border border-border rounded-xl p-5 shadow-sm hover:shadow-md transition-shadow gap-4 group cursor-pointer relative overflow-hidden">
                                <div className={`absolute left-0 top-0 w-1.5 h-full ${isLate ? 'bg-destructive' : 'bg-primary'}`} />

                                <div className="h-12 w-12 rounded-lg bg-primary/10 flex items-center justify-center shrink-0">
                                    <FileText className="h-6 w-6 text-primary" />
                                </div>

                                <div className="flex-1">
                                    <h2 className="text-lg font-bold">{a.title}</h2>
                                    <p className="text-sm text-muted-foreground flex items-center gap-2 mt-1">
                                        Assigned by {a.teacherName} &bull; {a.courseCode || 'Course'}
                                    </p>
                                </div>

                                <div className="flex items-center gap-6 md:px-4">
                                    <div className="flex flex-col md:items-end">
                                        <span className="text-xs text-muted-foreground uppercase font-bold tracking-wider mb-1">Due Date</span>
                                        <div className={`flex items-center gap-1.5 font-semibold text-sm ${isLate ? 'text-destructive' : 'text-foreground'}`}>
                                            {isLate ? <AlertCircle className="h-4 w-4" /> : <Clock className="h-4 w-4 text-muted-foreground" />}
                                            {new Date(a.dueDate).toLocaleDateString()}
                                        </div>
                                    </div>

                                    <Link to={`/assignments/${a.id}`} className="p-2 -mr-2 bg-muted/50 rounded-full group-hover:bg-primary group-hover:text-primary-foreground transition-colors">
                                        <ArrowRight className="h-5 w-5" />
                                    </Link>
                                </div>
                            </div>
                        );
                    })}
                    {assignments.length === 0 && (
                        <div className="py-16 text-center bg-card border border-dashed border-border rounded-xl text-muted-foreground">
                            <CheckCircle className="h-12 w-12 mx-auto mb-4 text-muted-foreground/30" />
                            <p className="text-lg font-medium">All caught up!</p>
                            <p className="text-sm">You have no active assignments.</p>
                        </div>
                    )}
                </div>
            )}
        </div>
    );
};
