using ICEComputer.API.Data;
using ICEComputer.API.Identity;
using ICEComputer.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers();
builder.Services.AddHttpClient();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<ISettingsService, SettingsService>();
builder.Services.AddScoped<ISmsService, SmsService>();
builder.Services.AddScoped<IPasswordResetService, PasswordResetService>();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter JWT token"
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Database connection
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(15),
            errorNumbersToAdd: null
        )
    )
);

// ASP.NET Core Identity
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = false;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT Key is missing.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT Issuer is missing.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT Audience is missing.");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)
            ),

            ClockSkew = TimeSpan.Zero
        };
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                Console.WriteLine(
                    "JWT AUTHENTICATION FAILED: " +
                    context.Exception.ToString()
                );

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// CORS configuration
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactClient", policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// Show detailed errors only in Development; return clean JSON errors in Production
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler(errorApp =>
    {
        errorApp.Run(async context =>
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new
            {
                message = "A server error occurred. Please verify database connectivity and configuration."
            });
        });
    });
}

// Apply database migrations and seed application roles (safe for cloud deployment)
try
{
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.MigrateAsync();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        await RoleSeeder.SeedRolesAsync(roleManager);
    }

    await SuperAdminSeeder.SeedAsync(
        app.Services,
        app.Configuration
    );
}
catch (Exception ex)
{
    Console.WriteLine($"[Startup Warning] Database initialization skipped: {ex.Message}");
}

// Swagger (Always enabled so you can test on Azure)
app.UseSwagger();

app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint(
        "/swagger/v1/swagger.json",
        "ICEComputer API v1"
    );

    options.RoutePrefix = "swagger";
});

if (app.Environment.IsDevelopment())
{

    // Auto-launch Vite frontend in development if not already running
    _ = Task.Run(() =>
    {
        try
        {
            using var tcpClient = new System.Net.Sockets.TcpClient();
            var isRunning = false;
            try
            {
                var connectResult = tcpClient.BeginConnect("localhost", 5173, null, null);
                isRunning = connectResult.AsyncWaitHandle.WaitOne(TimeSpan.FromMilliseconds(500));
                if (isRunning) tcpClient.EndConnect(connectResult);
            }
            catch
            {
                isRunning = false;
            }

            if (!isRunning)
            {
                var clientDir = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "ICEComputer.client"));
                if (Directory.Exists(clientDir))
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = "/c npm run dev",
                        WorkingDirectory = clientDir,
                        UseShellExecute = true,
                        WindowStyle = System.Diagnostics.ProcessWindowStyle.Minimized
                    });
                }
            }
        }
        catch
        {
            // Ignore if launching failed or already handled
        }
    });
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors("ReactClient");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

// Fallback to React Frontend
app.MapFallbackToFile("index.html");

// Diagnostic endpoint to check cloud database connection
app.MapGet("/api/test-db", async (ApplicationDbContext db) =>
{
    try
    {
        var canConnect = await db.Database.CanConnectAsync();
        return Results.Ok(new
        {
            success = true,
            message = "Connected to Azure SQL Database!",
            database = db.Database.GetDbConnection().Database,
            server = db.Database.GetDbConnection().DataSource
        });
    }
    catch (Exception ex)
    {
        return Results.Problem(detail: ex.ToString(), title: "Database Connection Error");
    }
});

// Endpoint to run migrations and seed roles/SuperAdmin on demand from Swagger
app.MapPost("/api/migrate-db", async (
    ApplicationDbContext db,
    RoleManager<IdentityRole> roleManager,
    IServiceProvider services,
    IConfiguration configuration) =>
{
    try
    {
        await db.Database.MigrateAsync();
        await RoleSeeder.SeedRolesAsync(roleManager);
        await SuperAdminSeeder.SeedAsync(services, configuration);
        return Results.Ok(new
        {
            success = true,
            message = "All database tables created and roles/SuperAdmin seeded successfully!"
        });
    }
    catch (Exception ex)
    {
        return Results.Problem(detail: ex.ToString(), title: "Migration Error");
    }
});

app.Run();