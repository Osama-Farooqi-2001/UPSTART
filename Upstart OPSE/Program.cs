using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using Upstart.Authorization;
using Upstart.Constants;
using Upstart.Models.Auth;
using Upstart.Models.Email;
using Upstart.Models.Platform;
using Upstart.Middleware;
using Upstart.Services.Auth;
using Upstart.Services.Email;
using Upstart.Services.Platform;
using Upstart.Validators;

var builder = WebApplication.CreateBuilder(args);

const string ReactDevOrigin = "http://localhost:5173";

// Ensure local wwwroot exists (avoids DirectoryNotFoundException from stale staticwebassets paths)
var webRootPath = Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
Directory.CreateDirectory(Path.Combine(webRootPath, "uploads"));
builder.WebHost.UseWebRoot(webRootPath);

// Bind via launchSettings.json / Kestrel config only — calling UseUrls() here
// makes Visual Studio register SelfHostWebServer twice (duplicate-key dialog).

// So RemoteIpAddress / ClientIpResolver see the real browser IP behind Vite/proxy/ngrok/IIS.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Accept forwarded headers from any proxy (Vite, IIS, reverse proxy). ClientIpResolver
    // also reads X-Forwarded-For directly as a belt-and-suspenders fallback.
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Upstart")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Keep Identity aligned with Helpers.PasswordPolicy (single source of truth).
    Upstart.Helpers.PasswordPolicy.ApplyTo(options.Password);
    options.User.RequireUniqueEmail = true;
}).AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();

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
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
        RoleClaimType = System.Security.Claims.ClaimTypes.Role
    };
});

builder.Services.AddAuthorization(options =>
{
    foreach (var role in AppRoles.All)
    {
        options.AddPolicy($"Dashboard:{role}", policy =>
            policy.AddRequirements(new RoleOrSuperAdminRequirement(role)));
    }

    options.AddPolicy("PlatformEmail", policy =>
        policy.AddRequirements(new AnyRoleOrSuperAdminRequirement(AppRoles.Admin, AppRoles.Marketing)));

    options.AddPolicy("SuperAdminOnly", policy =>
        policy.AddRequirements(new SuperAdminRequirement()));
});

builder.Services.AddSingleton<IAuthorizationHandler, RoleOrSuperAdminHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, AnyRoleOrSuperAdminHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, SuperAdminHandler>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        var configured = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                         ?? Array.Empty<string>();
        var origins = new[]
            {
                // ReactDevOrigin, // old frontend: http://localhost:5173
                // "http://localhost:5185", // old local backend
                // "http://127.0.0.1:5185",
                // "http://127.0.0.1:5173",
                // "http://upstartsolutions.runasp.net", // old MonsterASP site
                // "https://upstartsolutions.runasp.net",
                "https://one-point-solution-for-entrepreneur.vercel.app"
            }
            .Concat(configured)
            .Where(o => !string.IsNullOrWhiteSpace(o))
            .Select(o => o.Trim().TrimEnd('/'))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        policy.WithOrigins(origins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .SetPreflightMaxAge(TimeSpan.FromMinutes(10));
    });
});

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<CreateServiceOfferingRequestValidator>();

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .ToDictionary(
                    k => k.Key,
                    v => v.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

            var first = errors.Values.SelectMany(v => v).FirstOrDefault()
                ?? "Invalid request. Please check the fields and try again.";

            return new BadRequestObjectResult(new { success = false, message = first, errors });
        };
    });

builder.Services.AddHttpClient("OpenRouter", client =>
{
    // Per-call CancelAfter in YutaOpenRouterClient; keep HttpClient ceiling generous.
    var openRouterTimeout = builder.Configuration.GetValue("OpenRouter:TimeoutSeconds", 60);
    client.Timeout = TimeSpan.FromSeconds(Math.Clamp(openRouterTimeout <= 0 ? 60 : openRouterTimeout + 5, 15, 130));
});

// Used by NetworkIpService to resolve the machine's current public Wi‑Fi/network IP for login emails.
builder.Services.AddHttpClient("PublicIpLookup", client =>
{
    client.Timeout = TimeSpan.FromSeconds(5);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Upstart-LoginAlert/1.0");
});
builder.Services.AddSingleton<INetworkIpService, NetworkIpService>();

builder.Services.AddEndpointsApiExplorer();

// Swagger setup — keep it simple so /swagger always loads the same JSON document
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Upstart API",
        Version = "v1",
        Description = "Upstart backend — auth, OTP, and platform APIs"
    });

    // avoid name clashes when two classes share a short name
    options.CustomSchemaIds(type => type.FullName?.Replace("+", ".") ?? type.Name);

    // let you paste a JWT in Swagger UI when testing protected endpoints
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Type: Bearer {your JWT token}"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddMemoryCache();

builder.Services.Configure<SmtpSettings>(options =>
{
    builder.Configuration.GetSection("SmtpSettings").Bind(options);

    // Prefer environment overrides so keys can rotate without editing appsettings.
    var server = Environment.GetEnvironmentVariable("SMTP_SERVER");
    var portRaw = Environment.GetEnvironmentVariable("SMTP_PORT");
    var senderName = Environment.GetEnvironmentVariable("SMTP_SENDER_NAME");
    var senderEmail = Environment.GetEnvironmentVariable("SMTP_SENDER_EMAIL");
    var username = Environment.GetEnvironmentVariable("SMTP_USERNAME");
    var password = Environment.GetEnvironmentVariable("SMTP_PASSWORD");

    if (!string.IsNullOrWhiteSpace(server)) options.Server = server.Trim();
    if (int.TryParse(portRaw, out var port) && port > 0) options.Port = port;
    if (!string.IsNullOrWhiteSpace(senderName)) options.SenderName = senderName.Trim();
    if (!string.IsNullOrWhiteSpace(senderEmail)) options.SenderEmail = senderEmail.Trim();
    if (!string.IsNullOrWhiteSpace(username)) options.Username = username.Trim();
    if (!string.IsNullOrWhiteSpace(password)) options.Password = password.Trim();
});

builder.Services.Configure<PasswordResetSettings>(builder.Configuration.GetSection("PasswordReset"));

builder.Services.Configure<SuperAdminSettings>(builder.Configuration.GetSection("SuperAdmin"));

builder.Services.Configure<StripeSettings>(options =>
{
    builder.Configuration.GetSection("Stripe").Bind(options);
    // Prefer environment / user-secrets over committed config (never commit sk_live_).
    var secret = Environment.GetEnvironmentVariable("STRIPE_SECRET_KEY");
    var publishable = Environment.GetEnvironmentVariable("STRIPE_PUBLISHABLE_KEY");
    var webhook = Environment.GetEnvironmentVariable("STRIPE_WEBHOOK_SECRET");

    if (!string.IsNullOrWhiteSpace(secret))
    {
        options.SecretKey = secret.Trim();
    }

    if (!string.IsNullOrWhiteSpace(publishable))
    {
        options.PublishableKey = publishable.Trim();
    }

    if (!string.IsNullOrWhiteSpace(webhook))
    {
        options.WebhookSecret = webhook.Trim();
    }
});
builder.Services.AddSingleton<Upstart.Services.Platform.StripeSecurity.IStripeCheckoutRateLimiter,
    Upstart.Services.Platform.StripeSecurity.StripeCheckoutRateLimiter>();

builder.Services.Configure<OpenRouterSettings>(options =>
{
    builder.Configuration.GetSection("OpenRouter").Bind(options);
    var envKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");
    if (!string.IsNullOrWhiteSpace(envKey))
    {
        options.ApiKey = envKey.Trim();
    }
});

builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddSingleton<BackgroundEmailQueue>();
builder.Services.AddSingleton<IBackgroundEmailQueue>(sp => sp.GetRequiredService<BackgroundEmailQueue>());
builder.Services.AddHostedService<BackgroundEmailWorker>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<ITemporaryCredentialService, TemporaryCredentialService>();
builder.Services.AddScoped<IUserRegistrationService, UserRegistrationService>();
builder.Services.AddSingleton<IOtpService, OtpService>(); // create / verify / resend helpers
builder.Services.AddScoped<ISignupOtpService, SignupOtpService>();
builder.Services.AddScoped<ILoginService, LoginService>();
builder.Services.AddScoped<IProfileCompletionService, ProfileCompletionService>();
builder.Services.AddScoped<ISuperAdminGuardService, SuperAdminGuardService>();
builder.Services.AddScoped<IPasswordResetService, PasswordResetService>();
builder.Services.AddScoped<IPlatformStoredProcedureService, PlatformStoredProcedureService>();
builder.Services.AddScoped<IReportProcedureService, ReportProcedureService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IVerificationStatusService, VerificationStatusService>();
builder.Services.AddScoped<IProfileRequirementsService, ProfileRequirementsService>();
builder.Services.AddScoped<IRoleMasterSyncService, RoleMasterSyncService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IBankAccountService, BankAccountService>();
builder.Services.AddScoped<IUserAdminService, UserAdminService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.Configure<Upstart.Services.Search.SmartSearchOptions>(
    builder.Configuration.GetSection(Upstart.Services.Search.SmartSearchOptions.SectionName));
builder.Services.AddScoped<Upstart.Services.Search.ISearchEntityProvider, Upstart.Services.Search.Providers.ProductSearchEntityProvider>();
builder.Services.AddScoped<Upstart.Services.Search.ISearchEntityProvider, Upstart.Services.Search.Providers.ProviderSearchEntityProvider>();
builder.Services.AddScoped<Upstart.Services.Search.ISearchEntityProvider, Upstart.Services.Search.Providers.CategorySearchEntityProvider>();
builder.Services.AddScoped<Upstart.Services.Search.ISearchEntityProvider, Upstart.Services.Search.Providers.UserSearchEntityProvider>();
builder.Services.AddScoped<Upstart.Services.Search.IUniversalSearchEngine, Upstart.Services.Search.UniversalSearchEngine>();
builder.Services.AddScoped<ISearchService, SearchService>();
builder.Services.AddScoped<IProviderCatalogService, ProviderCatalogService>();
builder.Services.AddScoped<IBookmarkService, BookmarkService>();
builder.Services.AddScoped<IConnectionService, ConnectionService>();
builder.Services.AddScoped<IInquiryService, InquiryService>();
builder.Services.AddScoped<ICourierCompareService, CourierCompareService>();
builder.Services.AddScoped<IServiceDiscoveryService, ServiceDiscoveryService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IServiceOfferingService, ServiceOfferingService>();
builder.Services.AddScoped<IMarketplaceService, MarketplaceService>();
builder.Services.AddScoped<IVendorProductService, VendorProductService>();
builder.Services.AddScoped<IStockReservationService, StockReservationService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IStockAlertService, StockAlertService>();
builder.Services.AddScoped<IInvoicePdfService, InvoicePdfService>();
builder.Services.AddScoped<IOrderNumberService, OrderNumberService>();
builder.Services.AddScoped<IMessagingService, MessagingService>();
builder.Services.AddScoped<Upstart.Services.Platform.Yuta.IYutaIntentGate, Upstart.Services.Platform.Yuta.YutaIntentGate>();
builder.Services.AddScoped<Upstart.Services.Platform.Yuta.IYutaDbQueryService, Upstart.Services.Platform.Yuta.YutaDbQueryService>();
builder.Services.AddScoped<Upstart.Services.Platform.Yuta.IYutaOpenRouterClient, Upstart.Services.Platform.Yuta.YutaOpenRouterClient>();
builder.Services.AddSingleton<Upstart.Services.Platform.Yuta.IYutaRateLimiter, Upstart.Services.Platform.Yuta.YutaRateLimiter>();
builder.Services.AddScoped<IYutaAiService, YutaAiService>();
builder.Services.AddHostedService<PaymentVerificationReminderWorker>();
builder.Services.AddHostedService<StripeCheckoutReconciliationWorker>();
builder.Services.AddHostedService<ReservationExpiryWorker>();
builder.Services.AddHostedService<UnreadMessageEscalationWorker>();

var app = builder.Build();

// Fail loud at boot if transactional email cannot send (login alerts, OTP, etc.).
{
    var smtp = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<SmtpSettings>>().Value;
    var startupLogger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("SmtpStartup");
    if (!smtp.IsConfigured)
    {
        startupLogger.LogError(
            "SmtpSettings incomplete — login/OTP emails will NOT send. Set SmtpSettings in appsettings or SMTP_* env vars (Server, Port, SenderEmail, Username, Password).");
    }
    else
    {
        startupLogger.LogInformation(
            "SMTP ready: {Server}:{Port} as {Sender} (timeout {TimeoutMs}ms, maxAttempts {MaxAttempts}).",
            smtp.Server,
            smtp.Port,
            smtp.SenderEmail,
            smtp.TimeoutMs,
            smtp.MaxAttempts);
    }
}

// Roles are seeded by Scripts/usp_InsertUserPersonalAndPlatform.sql (MERGE into SETUP_ROLES_MASTER).
// IdentitySeeder is no longer used at startup.
await Upstart.Services.Platform.ReportProcedureInstaller.EnsureAsync(app.Services);
await Upstart.Services.Platform.InquirySchemaInstaller.EnsureAsync(app.Services);
await Upstart.Services.Platform.ProfileBannerSchemaInstaller.EnsureAsync(app.Services);

// Must run first so Connection.RemoteIpAddress and X-Forwarded-For resolve correctly.
app.UseForwardedHeaders();

// HTTPS redirect only when explicitly enabled (MonsterASP free often has HTTP-only until SSL is requested).
if (app.Environment.IsProduction()
    && string.Equals(builder.Configuration["Hosting:ForceHttps"], "true", StringComparison.OrdinalIgnoreCase))
{
    app.UseHttpsRedirection();
}

// Order matters: routing → CORS → Swagger → auth → controllers
app.UseRouting();
app.UseCors("AllowReactApp");

// Swagger in Development (and any non-Production) — after CORS so the UI can fetch swagger.json
if (!app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        // relative path under /swagger — more reliable than an absolute URL
        options.SwaggerEndpoint("v1/swagger.json", "Upstart API v1");
        options.RoutePrefix = "swagger";
        options.DisplayRequestDuration();
        options.EnableTryItOutByDefault();
        options.ConfigObject.AdditionalItems["persistAuthorization"] = true;
    });

    // opening the root URL lands on Swagger so F5 feels consistent
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<PasswordSetupMiddleware>();
app.UseMiddleware<ProfileCompletionMiddleware>();
app.MapControllers();

app.Run();