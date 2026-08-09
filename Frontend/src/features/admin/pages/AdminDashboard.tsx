import React, { useEffect, useState } from 'react';
import { useAuthStore } from '../../../stores/authStore';
import { apiClient } from '../../../api/axios';
import { Users, Tag as TagIcon, LayoutDashboard, ShieldAlert, Shield } from 'lucide-react';
import { toast } from 'sonner';

export const AdminDashboard = () => {
    const { user } = useAuthStore();
    const [activeTab, setActiveTab] = useState<'overview' | 'users' | 'tags' | 'audit'>('overview');

    const [stats, setStats] = useState<any>(null);
    const [users, setUsers] = useState<any[]>([]);
    const [tags, setTags] = useState<any[]>([]);
    const [logs, setLogs] = useState<any[]>([]);
    const [newTagName, setNewTagName] = useState('');
    const [newTagDesc, setNewTagDesc] = useState('');

    useEffect(() => {
        if (activeTab === 'overview') fetchStats();
        else if (activeTab === 'users') fetchUsers();
        else if (activeTab === 'tags') fetchTags();
        else if (activeTab === 'audit') fetchLogs();
    }, [activeTab]);

    const fetchStats = async () => {
        try { const res = await apiClient.get('/admin/statistics'); setStats(res.data.data); } catch { toast.error("Failed loading stats"); }
    };

    const fetchUsers = async () => {
        try { const res = await apiClient.get('/admin/users'); setUsers(res.data.data); } catch { toast.error("Failed loading users"); }
    };

    const fetchTags = async () => {
        try { const res = await apiClient.get('/admin/tags'); setTags(res.data.data); } catch { toast.error("Failed loading tags"); }
    };

    const fetchLogs = async () => {
        try { const res = await apiClient.get('/admin/audit-logs'); setLogs(res.data.data); } catch { toast.error("Failed loading audit logs"); }
    };

    const toggleUserStatus = async (userId: string, currentStatus: boolean) => {
        try {
            await apiClient.put(`/admin/users/${userId}/${currentStatus ? 'deactivate' : 'activate'}`);
            toast.success(`User ${currentStatus ? 'deactivated' : 'activated'}`);
            fetchUsers();
        } catch {
            toast.error("Failed to update user status");
        }
    };

    const createTag = async (e: React.FormEvent) => {
        e.preventDefault();
        try {
            await apiClient.post('/admin/tags', { name: newTagName, description: newTagDesc });
            toast.success("Tag created successfully");
            setNewTagName('');
            setNewTagDesc('');
            fetchTags();
        } catch (err: any) {
            toast.error(err.response?.data?.message || "Failed to create tag");
        }
    };

    return (
        <div className="max-w-7xl mx-auto space-y-6">
            <div className="flex items-center gap-3 border-b border-border pb-4">
                <div className="bg-destructive/10 p-3 rounded-lg">
                    <Shield className="h-6 w-6 text-destructive" />
                </div>
                <div>
                    <h1 className="text-3xl font-bold tracking-tight">Admin Console</h1>
                    <p className="text-muted-foreground mt-1">System-wide controls, monitoring, and user management.</p>
                </div>
            </div>

            <div className="flex flex-col md:flex-row gap-6">
                <div className="md:w-64 space-y-2 shrink-0">
                    <button onClick={() => setActiveTab('overview')} className={`w-full flex items-center gap-3 px-4 py-3 rounded-lg text-sm font-medium transition-colors ${activeTab === 'overview' ? 'bg-primary text-primary-foreground shadow' : 'bg-card text-muted-foreground hover:bg-muted border border-border'}`}>
                        <LayoutDashboard className="h-4 w-4" /> Overview
                    </button>
                    <button onClick={() => setActiveTab('users')} className={`w-full flex items-center gap-3 px-4 py-3 rounded-lg text-sm font-medium transition-colors ${activeTab === 'users' ? 'bg-primary text-primary-foreground shadow' : 'bg-card text-muted-foreground hover:bg-muted border border-border'}`}>
                        <Users className="h-4 w-4" /> User Base
                    </button>
                    <button onClick={() => setActiveTab('tags')} className={`w-full flex items-center gap-3 px-4 py-3 rounded-lg text-sm font-medium transition-colors ${activeTab === 'tags' ? 'bg-primary text-primary-foreground shadow' : 'bg-card text-muted-foreground hover:bg-muted border border-border'}`}>
                        <TagIcon className="h-4 w-4" /> Global Tags
                    </button>
                    <button onClick={() => setActiveTab('audit')} className={`w-full flex items-center gap-3 px-4 py-3 rounded-lg text-sm font-medium transition-colors ${activeTab === 'audit' ? 'bg-primary text-primary-foreground shadow' : 'bg-card text-muted-foreground hover:bg-muted border border-border'}`}>
                        <ShieldAlert className="h-4 w-4" /> Audit Logs
                    </button>
                </div>

                <div className="flex-1 bg-card border border-border rounded-xl p-6 min-h-[60vh] shadow-sm overflow-hidden">
                    {activeTab === 'overview' && (
                        <div className="space-y-6">
                            <h2 className="text-xl font-bold border-b border-border pb-2">Platform Statistics</h2>
                            {stats ? (
                                <div className="grid grid-cols-2 md:grid-cols-3 gap-4">
                                    <StatCard title="Total Users" value={stats.totalUsers} />
                                    <StatCard title="Active Students" value={stats.activeStudents} />
                                    <StatCard title="Active Teachers" value={stats.activeTeachers} />
                                    <StatCard title="Global Tags" value={stats.totalTags} />
                                    <StatCard title="Announcements" value={stats.totalAnnouncements} />
                                    <StatCard title="Events" value={stats.totalEvents} />
                                </div>
                            ) : <div className="animate-pulse h-32 bg-muted rounded-xl" />}
                        </div>
                    )}

                    {activeTab === 'users' && (
                        <div className="space-y-6">
                            <h2 className="text-xl font-bold border-b border-border pb-2">User Management</h2>
                            <div className="overflow-x-auto rounded-lg border border-border">
                                <table className="w-full text-sm text-left">
                                    <thead className="bg-muted text-muted-foreground font-bold uppercase text-xs">
                                        <tr>
                                            <th className="px-4 py-3">Name</th>
                                            <th className="px-4 py-3">Email</th>
                                            <th className="px-4 py-3">Role</th>
                                            <th className="px-4 py-3">Status</th>
                                            <th className="px-4 py-3 text-right">Actions</th>
                                        </tr>
                                    </thead>
                                    <tbody>
                                        {users.map(u => (
                                            <tr key={u.id} className="border-t border-border hover:bg-muted/30">
                                                <td className="px-4 py-3 font-medium text-foreground">{u.name}</td>
                                                <td className="px-4 py-3 text-muted-foreground">{u.email}</td>
                                                <td className="px-4 py-3">{u.role}</td>
                                                <td className="px-4 py-3">
                                                    {u.isActive ? <span className="text-green-500 font-medium">Active</span> : <span className="text-destructive font-medium">Disabled</span>}
                                                </td>
                                                <td className="px-4 py-3 text-right">
                                                    <button
                                                        onClick={() => toggleUserStatus(u.id, u.isActive)}
                                                        disabled={u.email === user?.email}
                                                        className="px-3 py-1 bg-background border border-border rounded text-xs font-semibold hover:bg-muted disabled:opacity-50"
                                                    >
                                                        {u.isActive ? 'Deactivate' : 'Activate'}
                                                    </button>
                                                </td>
                                            </tr>
                                        ))}
                                    </tbody>
                                </table>
                            </div>
                        </div>
                    )}

                    {activeTab === 'tags' && (
                        <div className="space-y-6">
                            <h2 className="text-xl font-bold border-b border-border pb-2">Global Endorsement Tags</h2>

                            <form onSubmit={createTag} className="bg-muted p-4 rounded-lg flex flex-col md:flex-row gap-4 border border-border items-end">
                                <div className="flex-1 w-full">
                                    <label className="text-xs font-semibold uppercase tracking-wider text-muted-foreground block mb-1">Tag Name</label>
                                    <input required placeholder="e.g. Star Coder" value={newTagName} onChange={e => setNewTagName(e.target.value)} className="w-full rounded border border-input px-3 py-1.5 text-sm" />
                                </div>
                                <div className="flex-1 w-full flex gap-4">
                                    <div className="flex-1">
                                        <label className="text-xs font-semibold uppercase tracking-wider text-muted-foreground block mb-1">Description</label>
                                        <input value={newTagDesc} onChange={e => setNewTagDesc(e.target.value)} className="w-full rounded border border-input px-3 py-1.5 text-sm" />
                                    </div>
                                    <button type="submit" className="bg-primary text-primary-foreground font-bold px-4 py-1.5 rounded text-sm hover:bg-primary/90 h-fit mb-0">Create +</button>
                                </div>
                            </form>

                            <div className="flex flex-wrap gap-2 pt-4">
                                {tags.map(t => (
                                    <span key={t.id} className="px-3 py-1 bg-secondary border border-border text-secondary-foreground rounded-full text-sm font-semibold shadow-sm">
                                        #{t.name}
                                    </span>
                                ))}
                            </div>
                        </div>
                    )}

                    {activeTab === 'audit' && (
                        <div className="space-y-6">
                            <h2 className="text-xl font-bold border-b border-border pb-2">System Audit Logs</h2>
                            <div className="overflow-x-auto rounded-lg border border-border max-h-[60vh]">
                                <table className="w-full text-sm text-left">
                                    <thead className="bg-muted text-muted-foreground font-bold uppercase text-xs sticky top-0">
                                        <tr>
                                            <th className="px-4 py-3">Timestamp</th>
                                            <th className="px-4 py-3">Resource</th>
                                            <th className="px-4 py-3">Action</th>
                                            <th className="px-4 py-3">Initiator ID</th>
                                        </tr>
                                    </thead>
                                    <tbody>
                                        {logs.map(log => (
                                            <tr key={log.id} className="border-t border-border hover:bg-muted/30 whitespace-nowrap">
                                                <td className="px-4 py-3 text-muted-foreground text-xs">{new Date(log.timestamp).toLocaleString()}</td>
                                                <td className="px-4 py-3 font-medium text-primary">{log.entityType}</td>
                                                <td className="px-4 py-3"><span className="bg-muted px-2 py-0.5 rounded font-mono text-xs">{log.action}</span></td>
                                                <td className="px-4 py-3 font-mono text-xs text-muted-foreground">{log.userId}</td>
                                            </tr>
                                        ))}
                                    </tbody>
                                </table>
                            </div>
                        </div>
                    )}
                </div>
            </div>
        </div>
    );
};

const StatCard = ({ title, value }: { title: string, value: string | number }) => (
    <div className="p-4 bg-muted/40 border border-border rounded-lg text-center">
        <h3 className="text-sm font-semibold text-muted-foreground uppercase tracking-wider mb-2">{title}</h3>
        <p className="text-3xl font-extrabold text-foreground">{value}</p>
    </div>
);
