using Microsoft.EntityFrameworkCore;
using VSBians.API.Entities;
using VSBians.API.Enums;
using VSBians.API.Helpers;

namespace VSBians.API.Data.Seed;

/// <summary>
/// Seeds development data: departments, skills, tags, users (admin/teacher/students).
/// Only runs when the database is empty. Safe to call on every startup in development.
/// Migrations are applied by Program.cs before this runs — do not call MigrateAsync here.
/// Does NOT use real student data.
/// </summary>
public static class DataSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context)
    {
        // Seed is idempotent — skip if users already exist
        if (await context.Users.AnyAsync()) return;

        // ─── Departments ──────────────────────────────────────────────────────
        var itDept = new Department { Id = Guid.NewGuid(), Name = "Information Technology", Code = "IT" };
        var cseDept = new Department { Id = Guid.NewGuid(), Name = "Computer Science Engineering", Code = "CSE" };
        var eceDept = new Department { Id = Guid.NewGuid(), Name = "Electronics and Communication", Code = "ECE" };
        var mechDept = new Department { Id = Guid.NewGuid(), Name = "Mechanical Engineering", Code = "MECH" };

        await context.Departments.AddRangeAsync(itDept, cseDept, eceDept, mechDept);

        // ─── Skills ───────────────────────────────────────────────────────────
        var skills = new[]
        {
            new Skill { Id = Guid.NewGuid(), Name = "Java", Description = "Java programming language" },
            new Skill { Id = Guid.NewGuid(), Name = "Python", Description = "Python programming language" },
            new Skill { Id = Guid.NewGuid(), Name = "C#", Description = "C# programming language" },
            new Skill { Id = Guid.NewGuid(), Name = "JavaScript", Description = "JavaScript / TypeScript" },
            new Skill { Id = Guid.NewGuid(), Name = "React", Description = "React frontend framework" },
            new Skill { Id = Guid.NewGuid(), Name = "ASP.NET Core", Description = "ASP.NET Core backend framework" },
            new Skill { Id = Guid.NewGuid(), Name = "SQL", Description = "Structured Query Language" },
            new Skill { Id = Guid.NewGuid(), Name = "Machine Learning", Description = "ML and AI fundamentals" },
            new Skill { Id = Guid.NewGuid(), Name = "Data Structures", Description = "Data structures and algorithms" },
            new Skill { Id = Guid.NewGuid(), Name = "Docker", Description = "Containerization with Docker" },
        };
        await context.Skills.AddRangeAsync(skills);

        // ─── Admin User ───────────────────────────────────────────────────────
        var adminUser = new User
        {
            Id = Guid.NewGuid(),
            Name = "System Admin",
            Email = "admin@vsbians.edu",
            PasswordHash = PasswordHelper.Hash("Admin@123456"),
            Role = UserRole.Admin,
            IsActive = true
        };
        await context.Users.AddAsync(adminUser);
        await context.SaveChangesAsync(); // Save admin first so we can use its Id for tags

        // ─── Tags ─────────────────────────────────────────────────────────────
        var tags = new[]
        {
            new Tag { Id = Guid.NewGuid(), Name = "PLACEMENT_WILLING",    Description = "Student is willing to appear for placement",       CreatedBy = adminUser.Id },
            new Tag { Id = Guid.NewGuid(), Name = "PLACEMENT_UNWILLING",  Description = "Student is not interested in placement",           CreatedBy = adminUser.Id },
            new Tag { Id = Guid.NewGuid(), Name = "FINAL_YEAR",           Description = "Final year student (4th year)",                    CreatedBy = adminUser.Id },
            new Tag { Id = Guid.NewGuid(), Name = "THIRD_YEAR",           Description = "Third year student",                               CreatedBy = adminUser.Id },
            new Tag { Id = Guid.NewGuid(), Name = "SECOND_YEAR",          Description = "Second year student",                              CreatedBy = adminUser.Id },
            new Tag { Id = Guid.NewGuid(), Name = "FIRST_YEAR",           Description = "First year student",                               CreatedBy = adminUser.Id },
            new Tag { Id = Guid.NewGuid(), Name = "IT_STUDENT",           Description = "Student from Information Technology department",    CreatedBy = adminUser.Id },
            new Tag { Id = Guid.NewGuid(), Name = "CSE_STUDENT",          Description = "Student from Computer Science Engineering",         CreatedBy = adminUser.Id },
            new Tag { Id = Guid.NewGuid(), Name = "ECE_STUDENT",          Description = "Student from Electronics and Communication",        CreatedBy = adminUser.Id },
            new Tag { Id = Guid.NewGuid(), Name = "JAVA_INTERESTED",      Description = "Student interested in Java development",            CreatedBy = adminUser.Id },
            new Tag { Id = Guid.NewGuid(), Name = "PYTHON_INTERESTED",    Description = "Student interested in Python development",          CreatedBy = adminUser.Id },
            new Tag { Id = Guid.NewGuid(), Name = "HIGHER_STUDIES",       Description = "Student interested in higher studies / M.Tech",     CreatedBy = adminUser.Id },
            new Tag { Id = Guid.NewGuid(), Name = "INTERNSHIP_INTERESTED", Description = "Student looking for internship opportunities",     CreatedBy = adminUser.Id },
            new Tag { Id = Guid.NewGuid(), Name = "HACKATHON_INTERESTED", Description = "Student interested in hackathons",                  CreatedBy = adminUser.Id },
            new Tag { Id = Guid.NewGuid(), Name = "ML_INTERESTED",        Description = "Student interested in machine learning / AI",       CreatedBy = adminUser.Id },
        };
        await context.Tags.AddRangeAsync(tags);

        // ─── Teacher User ─────────────────────────────────────────────────────
        var teacherUser = new User
        {
            Id = Guid.NewGuid(),
            Name = "Prof. Ramesh Kumar",
            Email = "teacher@vsbians.edu",
            PasswordHash = PasswordHelper.Hash("Teacher@123456"),
            Role = UserRole.Teacher,
            IsActive = true
        };
        await context.Users.AddAsync(teacherUser);
        await context.SaveChangesAsync();

        var teacherProfile = new TeacherProfile
        {
            Id = Guid.NewGuid(),
            UserId = teacherUser.Id,
            EmployeeId = "EMP001",
            DepartmentId = itDept.Id,
            Designation = "Assistant Professor"
        };
        await context.TeacherProfiles.AddAsync(teacherProfile);

        // ─── Sample Student Users ─────────────────────────────────────────────
        var studentData = new[]
        {
            ("Alice Johnson",   "alice@student.vsbians.edu",   "IT2021001", itDept.Id,  4),
            ("Bob Smith",       "bob@student.vsbians.edu",     "IT2021002", itDept.Id,  4),
            ("Carol Davis",     "carol@student.vsbians.edu",   "CSE2021001", cseDept.Id, 4),
            ("David Wilson",    "david@student.vsbians.edu",   "IT2022001", itDept.Id,  3),
            ("Eva Martinez",    "eva@student.vsbians.edu",     "CSE2022001", cseDept.Id, 3),
        };

        var studentUsers = new List<User>();
        foreach (var (name, email, roll, deptId, year) in studentData)
        {
            var user = new User
            {
                Id = Guid.NewGuid(),
                Name = name,
                Email = email,
                PasswordHash = PasswordHelper.Hash("Student@123456"),
                Role = UserRole.Student,
                IsActive = true
            };
            studentUsers.Add(user);
            await context.Users.AddAsync(user);
        }
        await context.SaveChangesAsync();

        // Student profiles
        var studentProfiles = new List<StudentProfile>();
        for (int i = 0; i < studentData.Length; i++)
        {
            var (_, _, roll, deptId, year) = studentData[i];
            var profile = new StudentProfile
            {
                Id = Guid.NewGuid(),
                UserId = studentUsers[i].Id,
                RollNumber = roll,
                DepartmentId = deptId,
                Year = year,
                Section = "A",
                PlacementInterest = year == 4,
                HigherStudiesInterest = false
            };
            studentProfiles.Add(profile);
            await context.StudentProfiles.AddAsync(profile);
        }
        await context.SaveChangesAsync();

        // Assign sample tags to first two students (Alice and Bob — final year IT, placement willing)
        var placementWillingTag = tags.First(t => t.Name == "PLACEMENT_WILLING");
        var finalYearTag        = tags.First(t => t.Name == "FINAL_YEAR");
        var itStudentTag        = tags.First(t => t.Name == "IT_STUDENT");
        var javaTag             = tags.First(t => t.Name == "JAVA_INTERESTED");

        foreach (var profile in studentProfiles.Take(2))
        {
            foreach (var tag in new[] { placementWillingTag, finalYearTag, itStudentTag, javaTag })
            {
                await context.StudentTags.AddAsync(new StudentTag
                {
                    Id = Guid.NewGuid(),
                    StudentId = profile.Id,
                    TagId = tag.Id,
                    AssignedBy = adminUser.Id,
                    Source = TagSource.System
                });
            }
        }

        await context.SaveChangesAsync();
    }
}
