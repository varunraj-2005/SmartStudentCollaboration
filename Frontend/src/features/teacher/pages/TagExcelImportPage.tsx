import React, { useEffect, useState } from 'react';
import { apiClient } from '../../../api/axios';
import { Upload, FileSpreadsheet, Tag as TagIcon, ArrowLeft, AlertCircle, CheckCircle, Info, Plus, UserPlus, Users, Trash2, X } from 'lucide-react';
import { Link } from 'react-router-dom';
import { toast } from 'sonner';

export const TagExcelImportPage = () => {
    const [tags, setTags] = useState<any[]>([]);
    const [students, setStudents] = useState<any[]>([]);
    const [loadingTags, setLoadingTags] = useState(true);
    const [selectedTagId, setSelectedTagId] = useState('');
    
    // Tagged students for selected tag
    const [taggedStudents, setTaggedStudents] = useState<any[]>([]);
    const [loadingTaggedStudents, setLoadingTaggedStudents] = useState(false);

    // Create Tag modal state
    const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);
    const [newTagName, setNewTagName] = useState('');
    const [newTagDescription, setNewTagDescription] = useState('');
    const [creatingTag, setCreatingTag] = useState(false);

    // Manual Assign Student state
    const [selectedStudentId, setSelectedStudentId] = useState('');
    const [assigningManual, setAssigningManual] = useState(false);

    // Excel upload state
    const [file, setFile] = useState<File | null>(null);
    const [uploading, setUploading] = useState(false);
    const [result, setResult] = useState<any>(null);

    const fetchTags = async () => {
        try {
            const res = await apiClient.get('/tags');
            const list = res.data.data || [];
            setTags(list);
            if (list.length > 0 && !selectedTagId) {
                setSelectedTagId(list[0].id);
            }
        } catch {
            toast.error('Failed to load tags');
        } finally {
            setLoadingTags(false);
        }
    };

    const fetchStudents = async () => {
        try {
            const res = await apiClient.get('/students?pageSize=500');
            setStudents(res.data.data?.items || res.data.data || []);
        } catch {
            // Ignore if student list fails
        }
    };

    const fetchTaggedStudents = async (tagId: string) => {
        if (!tagId) return;
        setLoadingTaggedStudents(true);
        try {
            const res = await apiClient.get(`/tags/${tagId}/students`);
            setTaggedStudents(res.data.data?.students || []);
        } catch {
            setTaggedStudents([]);
        } finally {
            setLoadingTaggedStudents(false);
        }
    };

    useEffect(() => {
        fetchTags();
        fetchStudents();
    }, []);

    useEffect(() => {
        if (selectedTagId) {
            fetchTaggedStudents(selectedTagId);
        }
    }, [selectedTagId]);

    const handleCreateTag = async (e: React.FormEvent) => {
        e.preventDefault();
        if (!newTagName.trim()) {
            toast.error('Please enter a tag name.');
            return;
        }

        setCreatingTag(true);
        try {
            const res = await apiClient.post('/tags', {
                name: newTagName.trim(),
                description: newTagDescription.trim() || undefined
            });
            toast.success(`Tag "${newTagName}" created successfully!`);
            setIsCreateModalOpen(false);
            setNewTagName('');
            setNewTagDescription('');
            await fetchTags();
            if (res.data?.data?.id) {
                setSelectedTagId(res.data.data.id);
            }
        } catch (err: any) {
            toast.error(err.response?.data?.message || 'Failed to create tag.');
        } finally {
            setCreatingTag(false);
        }
    };

    const handleManualAssign = async (e: React.FormEvent) => {
        e.preventDefault();
        if (!selectedTagId || !selectedStudentId) {
            toast.error('Please select both a tag and a student.');
            return;
        }

        setAssigningManual(true);
        try {
            await apiClient.post(`/tags/students/${selectedStudentId}/tags/${selectedTagId}`);
            toast.success('Tag assigned to student successfully!');
            setSelectedStudentId('');
            fetchTags();
            fetchTaggedStudents(selectedTagId);
        } catch (err: any) {
            toast.error(err.response?.data?.message || 'Failed to assign tag.');
        } finally {
            setAssigningManual(false);
        }
    };

    const handleRemoveTag = async (studentId: string) => {
        if (!selectedTagId) return;
        try {
            await apiClient.delete(`/tags/students/${studentId}/tags/${selectedTagId}`);
            toast.success('Tag removed from student.');
            fetchTags();
            fetchTaggedStudents(selectedTagId);
        } catch (err: any) {
            toast.error(err.response?.data?.message || 'Failed to remove tag.');
        }
    };

    const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
        if (e.target.files && e.target.files[0]) {
            setFile(e.target.files[0]);
            setResult(null);
        }
    };

    const handleUpload = async (e: React.FormEvent) => {
        e.preventDefault();
        if (!selectedTagId) {
            toast.error('Please select a tag first.');
            return;
        }
        if (!file) {
            toast.error('Please select an Excel file to upload.');
            return;
        }

        setUploading(true);
        setResult(null);

        const formData = new FormData();
        formData.append('file', file);

        try {
            const res = await apiClient.post(
                `/tags/import/excel-by-tag?tagId=${selectedTagId}`,
                formData,
                { headers: { 'Content-Type': 'multipart/form-data' } }
            );

            setResult(res.data.data);
            toast.success(res.data.message || 'Excel processing completed!');
            fetchTags();
            fetchTaggedStudents(selectedTagId);
        } catch (err: any) {
            toast.error(err.response?.data?.message || 'Failed to process Excel file.');
        } finally {
            setUploading(false);
        }
    };

    const selectedTag = tags.find(t => t.id === selectedTagId);

    return (
        <div className="max-w-5xl mx-auto space-y-6">
            {/* Page Header */}
            <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
                <div className="flex items-center gap-3">
                    <Link to="/dashboard" className="p-2 border border-border rounded-lg hover:bg-muted transition-colors">
                        <ArrowLeft className="h-5 w-5 text-muted-foreground" />
                    </Link>
                    <div>
                        <h1 className="text-3xl font-bold tracking-tight flex items-center gap-2">
                            <TagIcon className="h-7 w-7 text-primary" />
                            Tag Creation & Assignment Management
                        </h1>
                        <p className="text-muted-foreground text-sm">
                            Create custom tags with any name you choose, assign them to students manually or in bulk via Excel.
                        </p>
                    </div>
                </div>

                <button
                    onClick={() => setIsCreateModalOpen(true)}
                    className="inline-flex items-center gap-2 px-5 py-2.5 bg-primary text-primary-foreground font-bold rounded-lg hover:bg-primary/90 transition-colors shadow-sm cursor-pointer shrink-0"
                >
                    <Plus className="h-4 w-4" /> Create Custom Tag
                </button>
            </div>

            {/* Tag selector bar */}
            <div className="bg-card border border-border rounded-xl p-5 shadow-sm space-y-3">
                <div className="flex items-center justify-between">
                    <label className="text-sm font-bold flex items-center gap-2">
                        <TagIcon className="h-4 w-4 text-primary" />
                        Select Active Tag:
                    </label>
                    <span className="text-xs text-muted-foreground font-semibold">Total Tags: {tags.length}</span>
                </div>

                {loadingTags ? (
                    <div className="p-3 text-sm animate-pulse text-muted-foreground">Loading tags...</div>
                ) : tags.length === 0 ? (
                    <div className="p-4 border border-dashed rounded-lg text-center text-sm text-muted-foreground">
                        No tags found. Click <strong>"Create Custom Tag"</strong> above to add your first tag.
                    </div>
                ) : (
                    <div className="flex flex-wrap gap-2">
                        {tags.map(t => {
                            const isSelected = t.id === selectedTagId;
                            return (
                                <button
                                    key={t.id}
                                    type="button"
                                    onClick={() => { setSelectedTagId(t.id); setResult(null); }}
                                    className={`flex items-center gap-2 px-3.5 py-2 rounded-lg border text-sm font-semibold transition-all cursor-pointer ${
                                        isSelected
                                            ? 'bg-primary text-primary-foreground border-primary shadow-sm'
                                            : 'bg-muted/40 border-border text-foreground hover:bg-muted'
                                    }`}
                                >
                                    <span>#{t.name}</span>
                                    <span className={`text-xs px-1.5 py-0.5 rounded-full ${isSelected ? 'bg-primary-foreground/20 text-primary-foreground' : 'bg-muted text-muted-foreground'}`}>
                                        {t.studentCount ?? 0}
                                    </span>
                                </button>
                            );
                        })}
                    </div>
                )}
            </div>

            {/* Assignment Methods Grid */}
            <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
                {/* Manual Student Assignment Card */}
                <form onSubmit={handleManualAssign} className="bg-card border border-border rounded-xl p-6 shadow-sm space-y-5 flex flex-col justify-between">
                    <div className="space-y-4">
                        <h2 className="text-xl font-bold flex items-center gap-2 border-b border-border pb-3">
                            <UserPlus className="h-5 w-5 text-primary" />
                            Option A: Assign Tag Manually
                        </h2>
                        <p className="text-xs text-muted-foreground">
                            Select a student from the system directory to assign the active tag <strong>#{selectedTag?.name || 'Selected Tag'}</strong>.
                        </p>

                        <div>
                            <label className="block text-xs font-semibold mb-1">Select Student *</label>
                            <select
                                value={selectedStudentId}
                                onChange={e => setSelectedStudentId(e.target.value)}
                                className="w-full px-3 py-2.5 border border-border rounded-lg bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary font-medium"
                                disabled={!selectedTagId}
                            >
                                <option value="">-- Choose a student --</option>
                                {students.map(s => (
                                    <option key={s.id} value={s.id}>
                                        {s.name} ({s.email}) {s.rollNumber ? `- Roll: ${s.rollNumber}` : ''}
                                    </option>
                                ))}
                            </select>
                        </div>
                    </div>

                    <div className="pt-4 border-t border-border flex justify-end">
                        <button
                            type="submit"
                            disabled={assigningManual || !selectedTagId || !selectedStudentId}
                            className="inline-flex items-center gap-2 px-5 py-2 bg-primary text-primary-foreground rounded-lg text-sm font-bold hover:bg-primary/90 disabled:opacity-50 transition-colors shadow-sm cursor-pointer"
                        >
                            <UserPlus className="h-4 w-4" />
                            {assigningManual ? 'Assigning...' : 'Assign Tag to Student'}
                        </button>
                    </div>
                </form>

                {/* Bulk Excel Tag Assignment Card */}
                <form onSubmit={handleUpload} className="bg-card border border-border rounded-xl p-6 shadow-sm space-y-5 flex flex-col justify-between">
                    <div className="space-y-4">
                        <h2 className="text-xl font-bold flex items-center gap-2 border-b border-border pb-3">
                            <FileSpreadsheet className="h-5 w-5 text-primary" />
                            Option B: Bulk Assign via Excel
                        </h2>
                        <div className="p-3 bg-muted/40 border border-border/80 rounded-lg text-xs text-muted-foreground flex items-start gap-2">
                            <Info className="h-4 w-4 text-primary shrink-0 mt-0.5" />
                            <div>
                                Excel file must contain a column named <code>Email</code> with student email IDs.
                            </div>
                        </div>

                        <label className="flex flex-col items-center justify-center border-2 border-dashed border-border hover:border-primary/60 rounded-xl p-6 text-center cursor-pointer transition-colors bg-muted/20">
                            <Upload className="h-8 w-8 text-primary/70 mb-2" />
                            <span className="text-sm font-semibold text-foreground">
                                {file ? file.name : 'Choose or drop Excel file (.xlsx / .xls)'}
                            </span>
                            <input
                                type="file"
                                accept=".xlsx, .xls"
                                onChange={handleFileChange}
                                className="hidden"
                            />
                        </label>
                    </div>

                    <div className="pt-4 border-t border-border flex justify-end">
                        <button
                            type="submit"
                            disabled={uploading || !file || !selectedTagId}
                            className="inline-flex items-center gap-2 px-5 py-2 bg-primary text-primary-foreground rounded-lg text-sm font-bold hover:bg-primary/90 disabled:opacity-50 transition-colors shadow-sm cursor-pointer"
                        >
                            <Upload className="h-4 w-4" />
                            {uploading ? 'Processing...' : 'Upload Excel Sheet'}
                        </button>
                    </div>
                </form>
            </div>

            {/* Excel Results section */}
            {result && (
                <div className="bg-card border border-border rounded-xl p-6 space-y-4 shadow-sm animate-in fade-in duration-200">
                    <h2 className="text-xl font-bold flex items-center gap-2">
                        <CheckCircle className="h-6 w-6 text-green-500" />
                        Excel Import Summary
                    </h2>

                    <div className="grid grid-cols-2 sm:grid-cols-4 gap-4">
                        <div className="p-4 bg-green-500/10 border border-green-500/20 rounded-lg">
                            <div className="text-2xl font-bold text-green-600">{result.successfulAssignments}</div>
                            <div className="text-xs font-medium text-muted-foreground mt-1">Successfully Assigned</div>
                        </div>
                        <div className="p-4 bg-amber-500/10 border border-amber-500/20 rounded-lg">
                            <div className="text-2xl font-bold text-amber-600">{result.alreadyAssigned}</div>
                            <div className="text-xs font-medium text-muted-foreground mt-1">Skipped (Already Had Tag)</div>
                        </div>
                        <div className="p-4 bg-blue-500/10 border border-blue-500/20 rounded-lg">
                            <div className="text-2xl font-bold text-blue-600">{result.studentNotFound}</div>
                            <div className="text-xs font-medium text-muted-foreground mt-1">Email Not Found</div>
                        </div>
                        <div className="p-4 bg-red-500/10 border border-red-500/20 rounded-lg">
                            <div className="text-2xl font-bold text-red-600">{result.errorRows}</div>
                            <div className="text-xs font-medium text-muted-foreground mt-1">Errors</div>
                        </div>
                    </div>
                </div>
            )}

            {/* Currently Tagged Students Section */}
            {selectedTagId && (
                <div className="bg-card border border-border rounded-xl p-6 shadow-sm space-y-4">
                    <div className="flex items-center justify-between border-b border-border pb-3">
                        <h2 className="text-xl font-bold flex items-center gap-2">
                            <Users className="h-5 w-5 text-primary" />
                            Students Assigned to Tag #{selectedTag?.name} ({taggedStudents.length})
                        </h2>
                    </div>

                    {loadingTaggedStudents ? (
                        <div className="p-4 text-center text-sm animate-pulse text-muted-foreground">Loading tagged students...</div>
                    ) : taggedStudents.length === 0 ? (
                        <div className="p-6 text-center border border-dashed rounded-lg text-sm text-muted-foreground">
                            No students are currently assigned to this tag.
                        </div>
                    ) : (
                        <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-3 max-h-72 overflow-y-auto p-1">
                            {taggedStudents.map(st => (
                                <div key={st.studentId} className="flex items-center justify-between p-3 bg-muted/40 rounded-lg border border-border text-xs">
                                    <div className="truncate pr-2">
                                        <p className="font-bold text-foreground truncate">{st.name}</p>
                                        <p className="text-muted-foreground truncate">{st.email}</p>
                                        {st.rollNumber && <p className="text-muted-foreground">Roll: {st.rollNumber}</p>}
                                    </div>
                                    <button
                                        type="button"
                                        onClick={() => handleRemoveTag(st.studentId)}
                                        className="p-1.5 text-muted-foreground hover:text-destructive hover:bg-destructive/10 rounded transition-colors"
                                        title="Remove tag from student"
                                    >
                                        <Trash2 className="h-4 w-4" />
                                    </button>
                                </div>
                            ))}
                        </div>
                    )}
                </div>
            )}

            {/* Create Custom Tag Modal */}
            {isCreateModalOpen && (
                <div className="fixed inset-0 z-50 bg-black/60 backdrop-blur-sm flex items-center justify-center p-4">
                    <div className="bg-card border border-border rounded-xl max-w-md w-full p-6 shadow-2xl space-y-5 animate-in fade-in zoom-in duration-150">
                        <div className="flex items-center justify-between border-b border-border pb-3">
                            <h2 className="text-xl font-bold flex items-center gap-2">
                                <TagIcon className="h-5 w-5 text-primary" /> Create Custom Tag
                            </h2>
                            <button onClick={() => setIsCreateModalOpen(false)} className="text-muted-foreground hover:text-foreground">
                                <X className="h-5 w-5" />
                            </button>
                        </div>

                        <form onSubmit={handleCreateTag} className="space-y-4">
                            <div>
                                <label className="block text-xs font-bold mb-1">Tag Name *</label>
                                <input
                                    type="text"
                                    required
                                    value={newTagName}
                                    onChange={e => setNewTagName(e.target.value)}
                                    placeholder="e.g. Smart Web App 2026, Section B, High Performers"
                                    className="w-full px-3 py-2 border border-border rounded-lg bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary font-medium"
                                />
                                <p className="text-[11px] text-muted-foreground mt-1">
                                    Teachers can choose any name for their tag.
                                </p>
                            </div>

                            <div>
                                <label className="block text-xs font-bold mb-1">Description (Optional)</label>
                                <textarea
                                    rows={2}
                                    value={newTagDescription}
                                    onChange={e => setNewTagDescription(e.target.value)}
                                    placeholder="Brief notes about this tag group..."
                                    className="w-full px-3 py-2 border border-border rounded-lg bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary"
                                />
                            </div>

                            <div className="flex justify-end gap-3 pt-2">
                                <button
                                    type="button"
                                    onClick={() => setIsCreateModalOpen(false)}
                                    className="px-4 py-2 border border-border rounded-lg text-sm font-medium hover:bg-muted"
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    disabled={creatingTag}
                                    className="px-5 py-2 bg-primary text-primary-foreground rounded-lg text-sm font-bold hover:bg-primary/90 disabled:opacity-50"
                                >
                                    {creatingTag ? 'Creating...' : 'Create Tag'}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
};
