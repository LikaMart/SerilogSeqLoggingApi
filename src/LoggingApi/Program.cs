using System.Reflection;
using System.Security.Claims;
using System.Text;
using LoggingApi.Data;
using LoggingApi.Middleware;
using LoggingApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ===== Serilog =====
// ყველა პარამეტრი (დონეები, Console, Seq-ის მისამართი) appsettings.json-ის "Serilog" სექციაშია
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// ===== ბაზა (SQL Server) =====
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// ===== სერვისები =====
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IActionLogService, ActionLogService>();
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.AddSingleton<IAuthService, AuthService>();

// ===== JWT ავტორიზაცია =====
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwt.Issuer,
        ValidateAudience = true,
        ValidAudience = jwt.Audience,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
    });
builder.Services.AddAuthorization();

builder.Services.AddControllers();

// ===== Swagger (Authorize ღილაკით) =====
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Logging API (Serilog + Seq)", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "ჯერ გამოიძახე POST /api/auth/login და აქ ჩასვი მიღებული token"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = []
    });

    var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(xml))
        c.IncludeXmlComments(xml);
});

var app = builder.Build();

// ბაზის შექმნა / მიგრაციების გაშვება სტარტზე (ტესტებში in-memory ბაზაა და მიგრაცია არ სჭირდება)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsRelational())
        db.Database.Migrate();
}

// ===== HTTP მოთხოვნების ლოგირება =====
// ყოველ მოთხოვნაზე ერთი ლოგი: Method, Path, Status Code, დრო (ms) და მომხმარებელი
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate =
        "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms (user: {UserId})";

    options.EnrichDiagnosticContext = (diagnostic, http) =>
    {
        diagnostic.Set("UserId", http.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous");
        diagnostic.Set("ClientIp", http.Connection.RemoteIpAddress?.ToString() ?? "unknown");
        diagnostic.Set("UserAgent", http.Request.Headers.UserAgent.ToString());
        diagnostic.Set("QueryString", http.Request.QueryString.Value ?? string.Empty);
    };
});

// შეცდომების დაჭერა და ლოგირება (Request logging-ის შიგნით, რომ 500 სტატუსი სწორად ჩაიწეროს)
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapControllers();

try
{
    Log.Information("Starting LoggingApi");
    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "LoggingApi terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

// ინტეგრაციული ტესტებისთვის
public partial class Program { }
