import React, { useEffect, useState } from 'react';
import { apiClient } from '../../../api/axios';
import { Upload, FileSpreadsheet, Tag, ArrowLeft, AlertCircle, CheckCircle, Info } from 'lucide-react';
import { Link } from 'react-router-dom';
import { toast } from 'sonner';

export const TagExcelImportPage = () => {
    const [tags, setTags] = useState<any[]>([]);
    const [loadingTags, setLoadingTags] = useState(true);
    const [selectedTagId, setSelectedTagId] = useState('');
    const [file, setFile] = useState<File | null>(null);
    const [uploading, setUploading] = useState(false);
    const [result, setResult] = useState<any>(null);

    useEffect(() => {
        apiClient.get('/tags')
            .then(res => {
                setTags(res.data.data || []);
                if (res.data.data && res.data.data.length > 0) {
                    setSelectedTagId(res.data.data[0].id);
                }
            })
            .catch(() => toast.error('Failed to load tags'))
            .finally(() => setLoadingTags(false));
    }, []);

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
        } catch (err: any) {
            toast.error(err.response?.data?.message || 'Failed to process Excel file.');
        } finally {
            setUploading(false);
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
                        <FileSpreadsheet className="h-7 w-7 text-primary" />
                        Assign Tag via Excel File
                    </h1>
                    <p className="text-muted-foreground text-sm">
                        Upload an Excel sheet with student email IDs to assign a tag in bulk. Any extra columns in the file will be safely ignored.
                    </p>
                </div>
            </div>

            <form onSubmit={handleUpload} className="bg-card border border-border rounded-xl p-8 shadow-sm space-y-6">
                {/* Step 1: Tag selection */}
                <div>
                    <label className="block text-sm font-semibold mb-2 flex items-center gap-2">
                        <Tag className="h-4 w-4 text-primary" />
                        Step 1: Select Tag to Assign *
                    </label>
                    {loadingTags ? (
                        <div className="p-3 text-sm animate-pulse text-muted-foreground">Loading tags...</div>
                    ) : (
                        <select
                            value={selectedTagId}
                            onChange={e => setSelectedTagId(e.target.value)}
                            className="w-full px-4 py-2.5 border border-border rounded-lg bg-background text-foreground text-sm focus:outline-none focus:ring-2 focus:ring-primary font-medium"
                        >
                            {tags.map(t => (
                                <option key={t.id} value={t.id}>
                                    #{t.name} - {t.description || 'No description'}
                                </option>
                            ))}
                        </select>
                    )}
                </div>

                {/* Step 2: Excel file upload */}
                <div>
                    <label className="block text-sm font-semibold mb-2 flex items-center gap-2">
                        <Upload className="h-4 w-4 text-primary" />
                        Step 2: Upload Excel File (.xlsx / .xls) *
                    </label>
                    
                    <div className="p-4 bg-muted/40 border border-border/80 rounded-lg text-xs text-muted-foreground mb-3 flex items-start gap-2">
                        <Info className="h-4 w-4 text-primary shrink-0 mt-0.5" />
                        <div>
                            <strong>Column format rule:</strong> The file must have a column header named <code>Email</code> (or email addresses in the 1st column). If the student already has this tag assigned, it will be skipped automatically without error.
                        </div>
                    </div>

                    <label className="flex flex-col items-center justify-center border-2 border-dashed border-border hover:border-primary/60 rounded-xl p-8 text-center cursor-pointer transition-colors bg-muted/20">
                        <FileSpreadsheet className="h-12 w-12 text-primary/70 mb-3" />
                        <span className="text-sm font-semibold text-foreground mb-1">
                            {file ? file.name : 'Click to select or drop Excel file here'}
                        </span>
                        <span className="text-xs text-muted-foreground">
                            {file ? `${(file.size / 1024).toFixed(1)} KB` : 'Supports .xlsx and .xls files'}
                        </span>
                        <input
                            type="file"
                            accept=".xlsx, .xls"
                            onChange={handleFileChange}
                            className="hidden"
                        />
                    </label>
                </div>

                <div className="flex justify-end gap-3 border-t border-border pt-6">
                    <button
                        type="submit"
                        disabled={uploading || !file || !selectedTagId}
                        className="inline-flex items-center gap-2 px-6 py-2.5 bg-primary text-primary-foreground rounded-lg text-sm font-medium hover:bg-primary/90 disabled:opacity-50 transition-colors shadow-sm cursor-pointer"
                    >
                        <Upload className="h-4 w-4" />
                        {uploading ? 'Processing Excel...' : 'Assign Tag to Students'}
                    </button>
                </div>
            </form>

            {/* Results section */}
            {result && (
                <div className="bg-card border border-border rounded-xl p-6 space-y-4 shadow-sm animate-in fade-in duration-200">
                    <h2 className="text-xl font-bold flex items-center gap-2">
                        <CheckCircle className="h-6 w-6 text-green-500" />
                        Import Results Summary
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

                    {result.errors && result.errors.length > 0 && (
                        <div className="border border-destructive/30 bg-destructive/5 rounded-lg p-4 space-y-3">
                            <h3 className="text-sm font-semibold text-destructive flex items-center gap-1.5">
                                <AlertCircle className="h-4 w-4" />
                                Detailed Row Issues ({result.errors.length})
                            </h3>
                            <div className="max-h-48 overflow-y-auto space-y-1 text-xs font-mono">
                                {result.errors.map((err: any, idx: number) => (
                                    <div key={idx} className="p-2 bg-background/80 rounded border border-border flex items-center justify-between">
                                        <span>Row {err.row}: <strong>{err.email || 'N/A'}</strong></span>
                                        <span className="text-destructive font-sans font-medium">{err.reason}</span>
                                    </div>
                                ))}
                            </div>
                        </div>
                    )}
                </div>
            )}
        </div>
    );
};
