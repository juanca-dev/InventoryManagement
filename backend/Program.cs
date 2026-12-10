using InventoryDB.Data;
using InventoryDB.Entities;
using InventoryDB.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;
using System.Text;

// ---- Logging (Serilog) ----
// Bootstrap logger: catches anything that fails before the full host is built
// (e.g. a bad connection string), so even startup crashes end up in the log file
// instead of vanishing when the console window closes.
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File("Logs/log-.txt",
        rollingInterval: RollingInterval.Day,   // one file per day
        retainedFileCountLimit: 30,             // auto-delete logs older than 30 days
        shared: true)                           // safe if IIS recycles the process while a file is open
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .WriteTo.Console()
    .WriteTo.File("Logs/log-.txt", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 30, shared: true));

try
{
    // ---- Database ----
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
 
    // ---- Identity ----
    builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequireDigit = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
    })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

    // ---- JWT Authentication ----
    var jwtSection = builder.Configuration.GetSection("Jwt");
    var key = Encoding.UTF8.GetBytes(jwtSection["Key"]!);

    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(key)
        };
    });

    builder.Services.AddAuthorization();

    // ---- CORS (adjust origin to Angular dev server / production domain) ----
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AngularClient", policy =>
            policy.WithOrigins("http://localhost:4200")
                  .AllowAnyHeader()
                  .AllowAnyMethod());
    });

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Pega solo el token JWT"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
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

    var app = builder.Build();

    // ---- Apply migrations automatically ----
    // With SQLite there's no separate database server to "install" — the .db file
    // is created (and kept up to date) right here on startup. This means the VPS
    // only needs the ASP.NET Core Runtime, not the full SDK or the `dotnet ef` tool.
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.Migrate();
    }

    // ---- Seed roles (Admin, Operator) ----
    using (var scope = app.Services.CreateScope())
    {
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Admin", "Operator" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    // First in the pipeline: catches anything downstream throws before it hits the client.
    app.UseMiddleware<ExceptionLoggingMiddleware>();

    app.UseHttpsRedirection();

    // Serves gallery/order photos from Uploads/ (outside wwwroot, survives redeploys)
    // at /uploads/... — needed in both Development and Production, unlike the
    // Angular wwwroot block below which is production-only.
    var uploadsPath = Path.Combine(app.Environment.ContentRootPath, "Uploads");
    Directory.CreateDirectory(uploadsPath);
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadsPath),
        RequestPath = "/uploads"
    });

    app.UseCors("AngularClient");
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();

    // ---- Serve the built Angular app (production only) ----
    // The frontend's `ng build --configuration production` output gets copied into
    // wwwroot/ before `dotnet publish` (see the deployment steps). In local
    // development, wwwroot/ doesn't exist and ng serve handles the frontend
    // separately on :4200, so this is skipped automatically — no config needed.
    if (app.Environment.IsProduction())
    {
        app.UseDefaultFiles();
        app.UseStaticFiles();
        // Any route that isn't an API call or an existing file falls back to
        // index.html, so Angular's own router (not IIS) decides what to show —
        // otherwise refreshing a page like /pos would 404 on the server.
        app.MapFallbackToFile("index.html");
    }

    Log.Information("InventoryDB API iniciado correctamente.");

    app.Run();
}
catch (Exception ex)
{
    // Anything that fails during setup (bad connection string, missing config, etc.)
    // lands here instead of just crashing silently in an IIS-managed process.
    Log.Fatal(ex, "InventoryDB API terminó de forma inesperada durante el arranque.");
    throw;
}
finally
{
    // Ensures buffered log entries are actually written to disk before the process exits.
    Log.CloseAndFlush();
}
