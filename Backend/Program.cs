using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using VSBians.API.Authentication;
using VSBians.API.Configuration;
using VSBians.API.Data;
using VSBians.API.Data.Seed;
using VSBians.API.Interfaces;
using VSBians.API.Middleware;
using VSBians.API.Services;

// ─── EPPlus license configuration (NonCommercial for academic use) ────────────
OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;

// ─── Bootstrap Serilog before the host is built ───────────────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

Log.Information("VSBians API starting up...");

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ─── Serilog ──────────────────────────────────────────────────────────────
    builder.Host.UseSerilog((context, services, configuration) =>
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext());

    // ─── Configuration bindings ──────────────────────────────────────────────
    builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JWT"));
    builder.Services.Configure<AiSettings>(builder.Configuration.GetSection("AI"));
    builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("App"));

    // ─── Database ─────────────────────────────────────────────────────────────
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseNpgsql(
            builder.Configuration.GetConnectionString("DefaultConnection"),
            npgsqlOptions =>
            {
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorCodesToAdd: null);
                npgsqlOptions.CommandTimeout(30);
            })
        // Column names are mapped explicitly via Fluent API (HasColumnName)
        // so no naming convention extension is needed here.
        );

    // ─── JWT Authentication ───────────────────────────────────────────────────
    var jwtSettings = builder.Configuration.GetSection("JWT").Get<JwtSettings>()
        ?? throw new InvalidOperationException("JWT settings are not configured.");

    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = jwtSettings.Issuer,
            ValidAudience            = jwtSettings.Audience,
            IssuerSigningKey         = new SymmetricSecurityKey(
                                           Encoding.UTF8.GetBytes(jwtSettings.Secret)),
            ClockSkew                = TimeSpan.FromSeconds(30)
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                if (context.Exception is SecurityTokenExpiredException)
                    context.Response.Headers.Append("Token-Expired", "true");
                return Task.CompletedTask;
            }
        };
    });

    // ─── Authorization policies ───────────────────────────────────────────────
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("AdminOnly",   p => p.RequireRole("Admin"));
        options.AddPolicy("TeacherOnly", p => p.RequireRole("Teacher"));
        options.AddPolicy("StudentOnly", p => p.RequireRole("Student"));

        options.AddPolicy("StaffOrAdmin",
            p => p.RequireRole("Teacher", "Admin"));

        options.AddPolicy("AnyRole",
            p => p.RequireRole("Student", "Teacher", "Admin"));
    });

    // ─── Application services ─────────────────────────────────────────────────
    builder.Services.AddSingleton<JwtTokenGenerator>();

    // ─── Phase 2: Authentication ───────────────────────────────────────────────
    builder.Services.AddScoped<IAuthService, AuthService>();

    // ─── Phase 3: Profiles, Departments, Skills ───────────────────────────────
    builder.Services.AddScoped<IDepartmentService, DepartmentService>();
    builder.Services.AddScoped<IStudentService, StudentService>();
    builder.Services.AddScoped<ITeacherService, TeacherService>();
    builder.Services.AddScoped<ISkillService, SkillService>();

    // ─── Phase 4: Tags ────────────────────────────────────────────────────────
    builder.Services.AddScoped<ITagService, TagService>();

    // ─── Phase 5: Excel Import ────────────────────────────────────────────────
    builder.Services.AddScoped<IExcelImportService, ExcelImportService>();

    // ─── Phase 6: Targeting + Announcements ──────────────────────────────────
    builder.Services.AddScoped<ITargetingService, TargetingService>();
    builder.Services.AddScoped<IAnnouncementService, AnnouncementService>();

    // ─── Phase 7: Events ──────────────────────────────────────────────────────
    builder.Services.AddScoped<IEventService, EventService>();

    // ─── Phase 8+9: Assignments + Google Drive ────────────────────────────────
    builder.Services.AddSingleton<IGoogleDriveService, GoogleDriveService>();
    builder.Services.AddScoped<IAssignmentService, AssignmentService>();

    // ─── Phase 10: Tasks + Background Reminder Service ────────────────────────
    builder.Services.AddScoped<ITaskService, TaskService>();
    builder.Services.AddHostedService<ReminderService>();

    // ─── Phase 11: Notifications ──────────────────────────────────────────────
    builder.Services.AddScoped<INotificationService, NotificationService>();

    // ─── Phase 12: Placements ─────────────────────────────────────────────────
    builder.Services.AddScoped<IPlacementService, PlacementService>();

    // ─── Phase 13: Collaborations ─────────────────────────────────────────────
    builder.Services.AddScoped<ICollaborationService, CollaborationService>();

    // ─── Phase 14: AI Assistant ────────────────────────────────────────────────
    builder.Services.AddScoped<IAssistantService, AssistantService>();

    // ─── Phase 15: Dashboard ──────────────────────────────────────────────────
    builder.Services.AddScoped<IDashboardService, DashboardService>();

    // ─── Phase 16: Search + Admin ─────────────────────────────────────────────
    builder.Services.AddScoped<ISearchService, SearchService>();

    // ─── Controllers ─────────────────────────────────────────────────────────
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            // Use camelCase in JSON responses
            options.JsonSerializerOptions.PropertyNamingPolicy =
                System.Text.Json.JsonNamingPolicy.CamelCase;

            // Serialize enums as strings (e.g. "Student" not 1)
            options.JsonSerializerOptions.Converters.Add(
                new System.Text.Json.Serialization.JsonStringEnumConverter());

            // Do not serialize null values
            options.JsonSerializerOptions.DefaultIgnoreCondition =
                System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
        });

    // ─── Swagger / OpenAPI ────────────────────────────────────────────────────
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title       = "VSBians API",
            Version     = "v1",
            Description = """
                **VSBians** — AI-Powered Smart Student Collaboration & Career Platform.

                This API provides the complete backend for VSBians including:
                - Tag-based personalized announcements
                - Assignment management with Google Drive submissions
                - AI student assistant
                - Placement opportunities
                - Event management
                - Student collaboration
                """,
            Contact = new OpenApiContact
            {
                Name  = "VSBians Team",
                Email = "admin@vsbians.edu"
            }
        });

        // JWT Bearer auth in Swagger UI
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name         = "Authorization",
            Type         = SecuritySchemeType.Http,
            Scheme       = "Bearer",
            BearerFormat = "JWT",
            In           = ParameterLocation.Header,
            Description  = "Enter ONLY your raw JWT token string (do NOT type 'Bearer ')."
        });

        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id   = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });

        // Include XML doc comments if generated
        var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
            options.IncludeXmlComments(xmlPath);
    });

    // ─── CORS ───────────────────────────────────────────────────────────────
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("DevelopmentCors", policy =>
            policy.SetIsOriginAllowed(_ => true)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials());

        options.AddPolicy("ProductionCors", policy =>
            policy.WithOrigins("https://vsbians.edu", "https://app.vsbians.edu", "http://localhost:5173", "http://localhost:5000", "http://127.0.0.1:5173")
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials());
    });

    // ─── HttpContextAccessor (needed for IP in audit logs) ────────────────────
    builder.Services.AddHttpContextAccessor();

    // ─── Build ────────────────────────────────────────────────────────────────
    var app = builder.Build();

    // ─── Exception middleware (must be first) ─────────────────────────────────
    app.UseMiddleware<ExceptionMiddleware>();

    // ─── CORS must come early in the middleware pipeline ──────────────────────
    app.UseCors("DevelopmentCors");

    // ─── Swagger ──────────────────────────────────────────────────────────────
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "VSBians API v1");
            options.RoutePrefix      = string.Empty; // Swagger UI at root
            options.DocumentTitle    = "VSBians API";
            options.DisplayRequestDuration();
        });
    }

    // ─── Pipeline ─────────────────────────────────────────────────────────────
    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate =
            "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    });

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    // ─── Database migration + seed ────────────────────────────────────────────
    // MigrateAsync applies any pending migrations and seeds data on startup.
    await RunDatabaseSetupAsync(app);

    Log.Information("VSBians API started successfully. Swagger at: {Url}", "/");

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "VSBians API failed to start");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

// ─── Helpers ──────────────────────────────────────────────────────────────────

static async Task RunDatabaseSetupAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;

    try
    {
        var context    = services.GetRequiredService<ApplicationDbContext>();
        var appSettings = app.Configuration.GetSection("App").Get<AppSettings>();
        var logger     = services.GetRequiredService<ILogger<Program>>();

        logger.LogInformation("Applying database migrations...");
        await context.Database.MigrateAsync();
        logger.LogInformation("Migrations applied successfully.");

        if (appSettings?.EnableDataSeeding == true)
        {
            logger.LogInformation("Running data seeder...");
            await DataSeeder.SeedAsync(context);
            logger.LogInformation("Data seeding complete.");
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Database setup failed. Ensure PostgreSQL is running and the connection string is correct.");
        throw;
    }
}
