using Microsoft.EntityFrameworkCore;
using VSBians.API.Data;
using VSBians.API.Entities;
using VSBians.API.Enums;

namespace VSBians.API.Services;

public class ReminderService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ReminderService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromHours(1); // Run every hour

    public ReminderService(IServiceProvider serviceProvider, ILogger<ReminderService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ReminderService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessRemindersAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ReminderService");
            }

            await Task.Delay(_interval, stoppingToken);
        }

        _logger.LogInformation("ReminderService stopped");
    }

    private async Task ProcessRemindersAsync(CancellationToken cancellationToken)
    {
        using (var scope = _serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // 1. Update task statuses based on due dates
            await UpdateOverdueTasksAsync(context, cancellationToken);

            // 2. Create reminder notifications for upcoming deadlines
            await CreateReminderNotificationsAsync(context, cancellationToken);

            _logger.LogInformation("Reminder processing completed at {Timestamp}", DateTime.UtcNow);
        }
    }

    private async Task UpdateOverdueTasksAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var overdueTasks = await context.StudentTasks
            .Where(t => t.Status != StudentTaskStatus.Completed
                && t.DueDate.HasValue
                && t.DueDate < now
                && t.Status != StudentTaskStatus.Overdue)
            .ToListAsync(cancellationToken);

        foreach (var task in overdueTasks)
        {
            task.Status = StudentTaskStatus.Overdue;
        }

        if (overdueTasks.Any())
        {
            await context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Updated {Count} tasks to Overdue status", overdueTasks.Count);
        }
    }

    private async Task CreateReminderNotificationsAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var reminderWindows = new[] { 1, 3, 7 }; // Remind 1, 3, 7 days before

        foreach (var days in reminderWindows)
        {
            var targetDate = now.AddDays(days);
            var startOfDay = targetDate.Date;
            var endOfDay = startOfDay.AddDays(1);

            var upcomingDeadlines = await context.StudentTasks
                .Where(t => t.Status != StudentTaskStatus.Completed
                    && t.DueDate.HasValue
                    && t.DueDate >= startOfDay
                    && t.DueDate < endOfDay)
                .ToListAsync(cancellationToken);

            foreach (var task in upcomingDeadlines)
            {
                // Check if reminder already sent (using notification records)
                var existingNotification = await context.Notifications
                    .FirstOrDefaultAsync(n => n.UserId == task.StudentId
                        && n.Title.Contains($"Reminder: {task.Title}")
                        && n.CreatedAt > now.AddHours(-2), // Within 2 hours
                        cancellationToken: cancellationToken);

                if (existingNotification == null)
                {
                    var notification = new Notification
                    {
                        Id = Guid.NewGuid(),
                        UserId = task.StudentId,
                        Title = $"Reminder: {task.Title}",
                        Message = $"Your task \"{task.Title}\" is due on {task.DueDate:g}",
                        CreatedAt = now,
                        IsRead = false,
                        Priority = task.Priority,
                        DeliveryType = NotificationDeliveryType.InApp
                    };

                    context.Notifications.Add(notification);
                }
            }

            if (upcomingDeadlines.Any())
            {
                await context.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Created reminder notifications for {Count} tasks due in {Days} days",
                    upcomingDeadlines.Count, days);
            }
        }
    }
}
