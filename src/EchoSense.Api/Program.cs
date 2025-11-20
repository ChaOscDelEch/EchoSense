using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using EchoSense.Shared.Data;
using EchoSense.Api.Services;
using System.Text;
using FFMpegCore;

var builder = WebApplication.CreateBuilder(args);

// Configure FFMpeg (will use system FFmpeg or download if needed)
GlobalFFOptions.Configure(options =>
{
    // FFMpegCore will look for ffmpeg in PATH or use bundled binaries
    options.BinaryFolder = Path.Combine(AppContext.BaseDirectory, "ffmpeg");
});

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "EchoSense API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new()
    {
        Description = "JWT Authorization header using the Bearer scheme",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new()
    {
        {
            new()
            {
                Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// Database - SQLite for persistent storage, InMemory for testing
var useInMemoryDb = builder.Configuration.GetValue<bool>("UseInMemoryDatabase", false);

if (useInMemoryDb)
{
    builder.Services.AddDbContext<EchoSenseDbContext>(options =>
        options.UseInMemoryDatabase("EchoSenseDemo"));
}
else
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ??
        "Data Source=echosense.db";
    builder.Services.AddDbContext<EchoSenseDbContext>(options =>
        options.UseSqlite(connectionString,
            b => b.MigrationsAssembly("EchoSense.Api")));
}

// Authentication & JWT
var jwtSecret = builder.Configuration["JWT:Secret"] ?? "your-super-secret-jwt-key-that-is-at-least-32-characters-long";
var key = Encoding.ASCII.GetBytes(jwtSecret);

builder.Services.AddAuthentication(x =>
{
    x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(x =>
{
    x.RequireHttpsMetadata = false; // Set to true in production
    x.SaveToken = true;
    x.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = false,
        ValidateAudience = false,
        ClockSkew = TimeSpan.Zero
    };
});

// Custom services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IClassificationService, ClassificationService>();
builder.Services.AddScoped<IPdfService, PdfService>();
builder.Services.AddScoped<IPdfReportService, PdfReportService>();
builder.Services.AddScoped<IAiService, AiService>();
builder.Services.AddScoped<IAudioAnalysisService, AudioAnalysisService>();
builder.Services.AddScoped<IAudioConversionService, AudioConversionService>();
builder.Services.AddScoped<IEmailService, EmailService>();
// Staging / temp audio storage (ephemeral uploads)
builder.Services.AddSingleton<ITempAudioService, TempAudioService>();
builder.Services.AddHostedService<TempAudioCleanupService>();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// HTTP Client for ML service
builder.Services.AddHttpClient();
builder.Services.AddHttpClient("MLService", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["MLService:BaseUrl"] ?? "http://localhost:8000");
    client.Timeout = TimeSpan.FromMinutes(2);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Commented out for local development (HTTP only)
// app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Ensure database is created and migrations are applied
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<EchoSenseDbContext>();
    context.Database.Migrate();

    // Ensure demo user exists for unauthenticated testing
    var demoUserId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    var demoUser = context.Users.Find(demoUserId);

    if (demoUser == null)
    {
        demoUser = new EchoSense.Shared.Models.User
        {
            Id = demoUserId,
            Name = "Demo User",
            Email = "demo@echosense.app",
            HashedPassword = "", // Demo user doesn't need a password
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            HasConsentedToPrivacyPolicy = true,
            HasConsentedToAiProcessing = true,
            ConsentDate = DateTime.UtcNow,
            AiProcessingConsentDate = DateTime.UtcNow,
            DailyAudioUploadCount = 0,
            LastUploadResetDate = DateTime.UtcNow
        };

        context.Users.Add(demoUser);
        context.SaveChanges();

        Console.WriteLine("✅ Demo user created: 00000000-0000-0000-0000-000000000001");
    }
}

app.Run();