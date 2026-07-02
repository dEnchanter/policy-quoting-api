using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using PolicyQuoting.Api.Data;
using PolicyQuoting.Api.Fraud;
using PolicyQuoting.Api.Middleware;
using PolicyQuoting.Api.Realtime;
using PolicyQuoting.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(options =>
{
    // Adds an "Authorize" button to Swagger UI and lets it attach the Bearer token.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT (without the 'Bearer ' prefix)."
    });

    options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", doc, null)] = new List<string>()
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// --- Auth configuration ---
// Bind the "Jwt" config section (key comes from user-secrets, not committed).
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();

// Fail fast with a clear message rather than starting with a weak/missing signing key.
if (string.IsNullOrWhiteSpace(jwtOptions.Key) || Encoding.UTF8.GetByteCount(jwtOptions.Key) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key is missing or too short (need at least 32 bytes). Set it via user-secrets: " +
        "dotnet user-secrets set \"Jwt:Key\" \"<a long random secret>\"");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key))
        };

        // Browsers can't set an Authorization header on a WebSocket handshake, so the
        // SignalR client passes the token as ?access_token=... . Read it from the query
        // string, but only for hub paths, so normal API calls keep using the header.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddScoped<IPremiumCalculator, PremiumCalculator>();
builder.Services.AddScoped<IQuoteService, QuoteService>();
builder.Services.AddScoped<IPolicyService, PolicyService>();
builder.Services.AddScoped<IClaimService, ClaimService>();

// Real-time: SignalR server (in the shared framework) + the notifier ClaimService uses.
builder.Services.AddSignalR();
builder.Services.AddScoped<IClaimNotifier, SignalRClaimNotifier>();

// Fraud scoring (ML.NET). Ensure the model file exists (trains synthetic data on first
// run), then register the scorer as a singleton so the model loads once.
var fraudModelPath = Path.Combine(builder.Environment.ContentRootPath, "fraud-model.zip");
FraudModelTrainer.EnsureModelExists(
    fraudModelPath, LoggerFactory.Create(b => b.AddConsole()).CreateLogger("FraudModelTrainer"));
builder.Services.AddSingleton<IFraudScorer>(sp =>
    new FraudScorer(fraudModelPath, sp.GetService<ILogger<FraudScorer>>()));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseHttpsRedirection();

// Serve the static real-time test page from wwwroot (e.g. /index.html).
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ClaimsHub>("/hubs/claims");

app.Run();
