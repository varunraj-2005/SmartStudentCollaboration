import { useAuthStore } from '../../../stores/authStore';
import { StudentDashboard } from './StudentDashboard';
import { TeacherDashboard } from '../../teacher/pages/TeacherDashboard';
import { AdminDashboard } from '../../admin/pages/AdminDashboard';

export const RoleBasedDashboard = () => {
    const { user } = useAuthStore();

    if (user?.role === 'Teacher') return <TeacherDashboard />;
    if (user?.role === 'Admin') return <AdminDashboard />;

    // Default fallback to student
    return <StudentDashboard />;
};
