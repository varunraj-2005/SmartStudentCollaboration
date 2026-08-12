import { createBrowserRouter, RouterProvider } from 'react-router-dom';
import { RequireRole } from '../components/shared/RequireRole';
import { LoginPage } from '../features/auth/pages/LoginPage';
import { RegisterPage } from '../features/auth/pages/RegisterPage';
import { AppShell } from '@/components/layout/AppShell';
import { RoleBasedDashboard } from '../features/dashboard/pages/RoleBasedDashboard';
import { CollaborationList } from '../features/collaborations/pages/CollaborationList';
import { CollaborationDetail } from '../features/collaborations/pages/CollaborationDetail';
import { StudentProfile } from '../features/student/pages/StudentProfile';
import { AssignmentList } from '../features/assignments/pages/AssignmentList';
import { AssignmentDetail } from '../features/assignments/pages/AssignmentDetail';
import { PlacementBoard } from '../features/placements/pages/PlacementBoard';
import { EventList } from '../features/events/pages/EventList';
import { AnnouncementList } from '../features/announcements/pages/AnnouncementList';
import { TaskList } from '../features/tasks/pages/TaskList';
import { GradingDashboard } from '../features/teacher/pages/GradingDashboard';
import { TeacherMessagePage } from '../features/teacher/pages/TeacherMessagePage';
import { TagExcelImportPage } from '../features/teacher/pages/TagExcelImportPage';
import { AskAi } from '../features/ai/pages/AskAi';
import { NotificationList } from '../features/notifications/pages/NotificationList';

export const AppRouter = () => {
    const router = createBrowserRouter([
        {
            path: '/login',
            element: <LoginPage />,
        },
        {
            path: '/register',
            element: <RegisterPage />,
        },
        {
            path: '/',
            element: <RequireRole roles={['Student', 'Teacher', 'Admin']} />,
            children: [
                {
                    path: '',
                    element: <AppShell />,
                    children: [
                        {
                            index: true,
                            element: <RoleBasedDashboard />,
                        },
                        {
                            path: 'profile',
                            element: <StudentProfile />,
                        },
                        {
                            path: 'students/:id',
                            element: <StudentProfile />,
                        },
                        {
                            path: 'assignments',
                            element: <AssignmentList />,
                        },
                        {
                            path: 'assignments/:id',
                            element: <AssignmentDetail />,
                        },
                        {
                            path: 'assignments/:id/grade',
                            element: <GradingDashboard />,
                        },
                        {
                            path: 'teacher/message',
                            element: <TeacherMessagePage />,
                        },
                        {
                            path: 'teacher/assign-tags',
                            element: <TagExcelImportPage />,
                        },
                        {
                            path: 'placements',
                            element: <PlacementBoard />,
                        },

                        {
                            path: 'collaborations',
                            element: <CollaborationList />,
                        },
                        {
                            path: 'collaborations/:id',
                            element: <CollaborationDetail />,
                        },
                        {
                            path: 'events',
                            element: <EventList />,
                        },
                        {
                            path: 'announcements',
                            element: <AnnouncementList />,
                        },
                        {
                            path: 'tasks',
                            element: <TaskList />,
                        },
                        {
                            path: 'ai/ask',
                            element: <AskAi />,
                        },
                        {
                            path: 'notifications',
                            element: <NotificationList />,
                        }
                    ]
                }
            ]
        },
        {
            path: '/unauthorized',
            element: (
                <div className="flex flex-col items-center justify-center min-h-screen bg-background text-foreground">
                    <h1 className="text-8xl font-black text-destructive/20 border-b-2 border-primary pb-4 mb-4">403</h1>
                    <h2 className="text-2xl font-bold tracking-tight">Access Denied</h2>
                    <p className="text-muted-foreground mt-2 max-w-md text-center">You do not have the required permissions to view this quadrant of VSBians.</p>
                </div>
            )
        },
        {
            path: '*',
            element: (
                <div className="flex flex-col items-center justify-center min-h-screen bg-background text-foreground">
                    <h1 className="text-8xl font-black text-primary/20 border-b-2 border-primary pb-4 mb-4">404</h1>
                    <h2 className="text-2xl font-bold tracking-tight">Page Not Found</h2>
                    <p className="text-muted-foreground mt-2 max-w-md text-center">The academic record or module you are looking for has been moved or does not exist.</p>
                </div>
            )
        }
    ]);

    return <RouterProvider router={router} />;
};
