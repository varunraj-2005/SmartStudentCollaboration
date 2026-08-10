import React, { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import * as z from 'zod';
import { register as registerUser } from '../api/auth';
import { toast } from 'sonner';
import { apiClient } from '../../../api/axios';

const studentSchema = z.object({
    rollNumber: z.string().min(1, 'Roll number is required').max(50),
    departmentId: z.string().uuid('Please select a department'),
    year: z.coerce.number().min(1).max(4),
    section: z.string().min(1, 'Section is required').max(10),
});

const teacherSchema = z.object({
    employeeId: z.string().min(1, 'Employee ID is required').max(50),
    departmentId: z.string().uuid('Please select a department'),
    designation: z.string().min(2, 'Designation is required').max(200),
});

const baseSchema = z.object({
    name: z.string().min(2, 'Name is required').max(200),
    email: z.string().email('Please enter a valid email').max(320),
    password: z.string().min(8, 'Password must be at least 8 characters').max(100),
});

const registerSchema = z.discriminatedUnion('role', [
    baseSchema.extend({
        role: z.literal('Student'),
        studentData: studentSchema,
    }),
    baseSchema.extend({
        role: z.literal('Teacher'),
        teacherData: teacherSchema,
    })
]);

type RegisterSchema = z.infer<typeof registerSchema>;

export const RegisterForm = () => {
    const navigate = useNavigate();
    const [departments, setDepartments] = useState<{ id: string, name: string }[]>([]);
    const [loadingDepartments, setLoadingDepartments] = useState(true);

    const { register, handleSubmit, watch, setValue, formState: { errors, isSubmitting } } = useForm<RegisterSchema>({
        resolver: zodResolver(registerSchema),
        defaultValues: {
            role: 'Student',
            studentData: { year: 1, section: '', rollNumber: '', departmentId: '' },
            teacherData: { employeeId: '', departmentId: '', designation: '' }
        } as any
    });

    const role = watch('role');

    useEffect(() => {
        let isMounted = true;
        setLoadingDepartments(true);
        apiClient.get('/departments')
            .then(res => {
                if (isMounted && res.data?.data) {
                    setDepartments(res.data.data);
                }
            })
            .catch(err => {
                console.error('Failed to load departments:', err);
                if (isMounted) {
                    toast.error('Failed to load departments list. Please make sure the backend is running.');
                }
            })
            .finally(() => {
                if (isMounted) setLoadingDepartments(false);
            });
        return () => { isMounted = false; };
    }, []);

    const onSubmit = async (data: RegisterSchema) => {
        const payload = {
            ...data,
            studentData: data.role === 'Student' ? data.studentData : undefined,
            teacherData: data.role === 'Teacher' ? data.teacherData : undefined,
        };

        try {
            await registerUser(payload);
            toast.success('Registration successful!');
            navigate('/');
        } catch (error: any) {
            const data = error.response?.data;
            if (data?.errors && Array.isArray(data.errors)) {
                toast.error(`Validation Failed: ${data.errors.join(', ')}`);
            } else {
                toast.error(data?.message || 'Registration failed.');
            }
        }
    };

    return (
        <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">

            {/* Role Selection Segmented Control */}
            <div className="flex p-1 mb-6 bg-muted rounded-xl">
                <button
                    type="button"
                    onClick={() => setValue('role', 'Student')}
                    className={`flex-1 py-2 text-sm font-semibold rounded-lg transition-all duration-200 ${role === 'Student' ? 'bg-background text-primary shadow-sm ring-1 ring-border' : 'text-muted-foreground hover:text-foreground'}`}
                >
                    Student Account
                </button>
                <button
                    type="button"
                    onClick={() => setValue('role', 'Teacher')}
                    className={`flex-1 py-2 text-sm font-semibold rounded-lg transition-all duration-200 ${role === 'Teacher' ? 'bg-background text-primary shadow-sm ring-1 ring-border' : 'text-muted-foreground hover:text-foreground'}`}
                >
                    Teacher Account
                </button>
            </div>

            <div className="space-y-2">
                <label className="text-sm font-medium">Name</label>
                <input {...register('name')} className="flex h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm focus:ring-2 focus:ring-primary focus:outline-none transition-all" />
                {errors.name && <p className="text-sm text-destructive font-medium">{errors.name.message}</p>}
            </div>

            <div className="space-y-2">
                <label className="text-sm font-medium">Email</label>
                <input type="email" {...register('email')} className="flex h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm focus:ring-2 focus:ring-primary focus:outline-none transition-all" />
                {errors.email && <p className="text-sm text-destructive font-medium">{errors.email.message}</p>}
            </div>

            <div className="space-y-2">
                <label className="text-sm font-medium">Password</label>
                <input type="password" {...register('password')} className="flex h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm focus:ring-2 focus:ring-primary focus:outline-none transition-all" />
                {errors.password && <p className="text-sm text-destructive font-medium">{errors.password.message}</p>}
            </div>

            {role === 'Student' && (
                <div className="space-y-4 p-5 border border-border rounded-xl bg-card/50 shadow-sm mt-6">
                    <h3 className="font-semibold text-sm mb-2 text-primary font-heading tracking-tight">Student Academic Details</h3>

                    <div className="space-y-2">
                        <label className="text-sm font-medium text-foreground">Roll Number</label>
                        <input {...register('studentData.rollNumber')} className="flex h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm focus:ring-2 focus:ring-primary focus:outline-none transition-all" />
                        {(errors as any).studentData?.rollNumber && <p className="text-sm text-destructive font-medium">{(errors as any).studentData.rollNumber.message}</p>}
                    </div>

                    <div className="space-y-2">
                        <label className="text-sm font-medium text-foreground">Department</label>
                        <select {...register('studentData.departmentId')} className="flex h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm focus:ring-2 focus:ring-primary focus:outline-none transition-all">
                            <option value="">{loadingDepartments ? 'Loading departments...' : 'Select Department...'}</option>
                            {departments.map(d => <option key={d.id} value={d.id}>{d.name}</option>)}
                        </select>
                        {(errors as any).studentData?.departmentId && <p className="text-sm text-destructive font-medium">{(errors as any).studentData.departmentId.message}</p>}
                    </div>

                    <div className="grid grid-cols-2 gap-4">
                        <div className="space-y-2">
                            <label className="text-sm font-medium text-foreground">Year</label>
                            <input type="number" min="1" max="4" {...register('studentData.year')} className="flex h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm focus:ring-2 focus:ring-primary focus:outline-none transition-all" />
                            {(errors as any).studentData?.year && <p className="text-sm text-destructive font-medium">{(errors as any).studentData.year.message}</p>}
                        </div>
                        <div className="space-y-2">
                            <label className="text-sm font-medium text-foreground">Section</label>
                            <input {...register('studentData.section')} className="flex h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm focus:ring-2 focus:ring-primary focus:outline-none transition-all" />
                            {(errors as any).studentData?.section && <p className="text-sm text-destructive font-medium">{(errors as any).studentData.section.message}</p>}
                        </div>
                    </div>
                </div>
            )}

            {role === 'Teacher' && (
                <div className="space-y-4 p-5 border border-border rounded-xl bg-card/50 shadow-sm mt-6">
                    <h3 className="font-semibold text-sm mb-2 text-primary font-heading tracking-tight">Professor Credentials</h3>

                    <div className="space-y-2">
                        <label className="text-sm font-medium text-foreground">Employee ID</label>
                        <input {...register('teacherData.employeeId')} className="flex h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm focus:ring-2 focus:ring-primary focus:outline-none transition-all" />
                        {(errors as any).teacherData?.employeeId && <p className="text-sm text-destructive font-medium">{(errors as any).teacherData.employeeId.message}</p>}
                    </div>

                    <div className="space-y-2">
                        <label className="text-sm font-medium text-foreground">Department</label>
                        <select {...register('teacherData.departmentId')} className="flex h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm focus:ring-2 focus:ring-primary focus:outline-none transition-all">
                            <option value="">{loadingDepartments ? 'Loading departments...' : 'Select Department...'}</option>
                            {departments.map(d => <option key={d.id} value={d.id}>{d.name}</option>)}
                        </select>
                        {(errors as any).teacherData?.departmentId && <p className="text-sm text-destructive font-medium">{(errors as any).teacherData.departmentId.message}</p>}
                    </div>

                    <div className="space-y-2">
                        <label className="text-sm font-medium text-foreground">Designation</label>
                        <input {...register('teacherData.designation')} className="flex h-10 w-full rounded-lg border border-input bg-background px-3 py-2 text-sm focus:ring-2 focus:ring-primary focus:outline-none transition-all" />
                        {(errors as any).teacherData?.designation && <p className="text-sm text-destructive font-medium">{(errors as any).teacherData.designation.message}</p>}
                    </div>
                </div>
            )}

            <button
                type="submit"
                disabled={isSubmitting}
                className="inline-flex mt-8 items-center justify-center whitespace-nowrap rounded-lg text-sm font-bold transition-all bg-primary text-primary-foreground hover:bg-primary/90 h-11 px-4 py-2 w-full disabled:opacity-50 shadow-sm hover:shadow active:scale-95"
            >
                {isSubmitting ? 'Registering Account...' : 'Complete Registration'}
            </button>
        </form>
    );
};
