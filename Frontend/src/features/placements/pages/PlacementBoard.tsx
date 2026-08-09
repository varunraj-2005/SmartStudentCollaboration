import React, { useEffect, useState } from 'react';
import { apiClient } from '../../../api/axios';
import { Briefcase, MapPin, DollarSign, Calendar, ExternalLink, ShieldCheck } from 'lucide-react';

export const PlacementBoard = () => {
    const [placements, setPlacements] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);

    useEffect(() => {
        apiClient.get('/placements').then(res => {
            setPlacements(res.data.data.items || res.data.data);
            setLoading(false);
        }).catch(() => setLoading(false));
    }, []);

    return (
        <div className="max-w-7xl mx-auto space-y-6">
            <div className="flex items-center gap-3">
                <div className="bg-primary/10 p-3 rounded-lg">
                    <Briefcase className="h-6 w-6 text-primary" />
                </div>
                <div>
                    <h1 className="text-3xl font-bold tracking-tight">Placement Board</h1>
                    <p className="text-muted-foreground mt-1">Discover verified job and internship opportunities from top recruiters.</p>
                </div>
            </div>

            {loading ? (
                <div className="grid gap-6 md:grid-cols-2">
                    {[1, 2, 3, 4].map(i => <div key={i} className="h-64 bg-card border border-border rounded-xl animate-pulse" />)}
                </div>
            ) : (
                <div className="grid gap-6 md:grid-cols-2">
                    {placements.map((p, i) => (
                        <div key={i} className="flex flex-col bg-card border border-border rounded-xl p-6 shadow-sm hover:shadow-md transition-shadow relative">
                            <div className="flex justify-between items-start mb-4">
                                <div>
                                    <h2 className="text-xl font-bold leading-tight line-clamp-1">{p.jobTitle}</h2>
                                    <h3 className="text-primary font-medium mt-1 flex items-center gap-1">
                                        {p.companyName}
                                        <ShieldCheck className="h-4 w-4 text-green-500" />
                                    </h3>
                                </div>
                                <div className="bg-muted px-3 py-1 rounded-full text-xs font-bold uppercase tracking-wider text-muted-foreground">
                                    {p.jobType || 'Full-Time'}
                                </div>
                            </div>

                            <p className="text-sm text-foreground/80 line-clamp-3 mb-6 bg-muted/30 p-3 rounded-lg border border-border/50">
                                {p.description}
                            </p>

                            <div className="grid grid-cols-2 gap-y-3 test-sm text-muted-foreground mt-auto mb-6">
                                <div className="flex items-center gap-2 font-medium">
                                    <MapPin className="h-4 w-4 text-primary" /> {p.location || 'Remote/Campus'}
                                </div>
                                <div className="flex items-center gap-2 font-medium">
                                    <DollarSign className="h-4 w-4 text-primary" /> {p.salaryPackage ? `${p.salaryPackage} LPA` : 'Not Disclosed'}
                                </div>
                                <div className="flex items-center gap-2 font-medium">
                                    <Calendar className="h-4 w-4 text-primary" /> Deadline: {p.deadline ? new Date(p.deadline).toLocaleDateString() : 'Rolling'}
                                </div>
                                <div className="flex items-center gap-2 font-medium">
                                    <Briefcase className="h-4 w-4 text-primary" /> Role: {p.roleCategory || 'Software'}
                                </div>
                            </div>

                            <button className="w-full bg-primary/10 hover:bg-primary hover:text-primary-foreground text-primary font-bold py-2.5 rounded-lg transition-colors flex items-center justify-center gap-2">
                                Apply Now <ExternalLink className="h-4 w-4" />
                            </button>
                        </div>
                    ))}

                    {placements.length === 0 && (
                        <div className="col-span-full py-16 text-center bg-card border border-dashed rounded-xl">
                            <p className="text-lg font-medium text-foreground">No open placement drives found.</p>
                            <p className="text-sm text-muted-foreground mt-1">Check back soon when companies start recruiting.</p>
                        </div>
                    )}
                </div>
            )}
        </div>
    );
};
