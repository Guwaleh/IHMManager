using Api.DAL;
using Api.Consumers;
using Microsoft.EntityFrameworkCore;
using Azure.Storage.Blobs;
using Api.Services;
using Api.Filters;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using MassTransit;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

//------- CORS ---------

var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("StrictFrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins ?? new[] { "http://localhost:5173" }) // Fallback: local Vite dev server
              .WithHeaders("Authorization", "Content-Type", "X-Company-Id")
              .AllowAnyMethod()
              .AllowCredentials(); // Required for the Zitadel JWT token
    });
});

//------- Database + repositories + services ---------

builder.Services.AddDbContext<VesselDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IVesselRepository, VesselRepository>();
builder.Services.AddScoped<IComponentRepository, ComponentRepository>();
builder.Services.AddScoped<ICompanyRepository, CompanyRepository>();

builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<ExcelService>();
builder.Services.AddScoped<PdfService>();
builder.Services.AddScoped<UserServices>();
builder.Services.AddScoped<DocumentCleanupService>();
builder.Services.AddScoped<PermissionService>();
builder.Services.AddScoped<ApiKeyService>();

builder.Services.AddScoped<ApiKeyAuthFilter>();
builder.Services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();

builder.Services.AddHttpClient();

//------- Controllers + authentication ---------

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.Authority = builder.Configuration["Zitadel:Authority"];

    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
    {
        ValidateIssuer = true,
        // Accept the issuer both with and without a trailing slash
        ValidIssuers = new[] {
            builder.Configuration["Zitadel:Authority"],
            builder.Configuration["Zitadel:Authority"]!.TrimEnd('/')
        },
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Zitadel:Audience"],
        ValidateLifetime = true
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton(x =>
{
    var config = x.GetRequiredService<IConfiguration>();
    return new BlobServiceClient(
        config["AzureBlob:ConnectionString"]
    );
});

//------- Rate limiting ---------
// Partitioned sliding window per client IP.
// In-memory: safe for single-instance (Azure App Service B1).
// Scale-out: replace GlobalLimiter with a Redis-backed implementation
// before adding instances.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Global gate — applies to every request before any endpoint logic runs.
    // Partitioned per client IP so one noisy client cannot starve others.
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        // Prefer X-Forwarded-For when running behind Azure Load Balancer / reverse proxy.
        // We only trust the leftmost (client-supplied) IP after the network hop.
        // UseForwardedHeaders() is responsible for sanitising the chain; here we
        // just read the already-processed RemoteIpAddress as the primary source.
        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwardedFor))
        {
            var firstIp = forwardedFor.Split(',', StringSplitOptions.TrimEntries)[0];
            if (System.Net.IPAddress.TryParse(firstIp, out _))
                clientIp = firstIp;
        }

        return RateLimitPartition.GetSlidingWindowLimiter(clientIp, _ => new SlidingWindowRateLimiterOptions
        {
            // 100 requests per 60-second window per IP.
            // Divided into 6 segments (evaluated every 10 s) for a smooth sliding curve
            // rather than a hard reset at the window boundary (fixed window vulnerability).
            PermitLimit = 100,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0  // Reject immediately — no queuing to prevent memory exhaustion
        });
    });

    options.OnRejected = async (context, cancellationToken) =>
    {
        // RFC 6585 §4: include Retry-After so clients can back off gracefully
        context.HttpContext.Response.Headers.RetryAfter = "60";

        var logger = context.HttpContext.RequestServices
            .GetRequiredService<ILogger<Program>>();

        logger.LogWarning(
            "Rate limit exceeded — IP: {ClientIp}, Path: {Path}, Method: {Method}",
            context.HttpContext.Connection.RemoteIpAddress,
            context.HttpContext.Request.Path,
            context.HttpContext.Request.Method);

        await context.HttpContext.Response.WriteAsync(
            "Too many requests. Please retry after 60 seconds.",
            cancellationToken);
    };
});

//------- MassTransit ---------

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<PurchaseOrderReceivedConsumer>();

    // In-memory queue; swap to RabbitMQ or Azure Service Bus for production
    x.UsingInMemory((context, cfg) =>
    {
        cfg.ConfigureEndpoints(context);
    });
});

var app = builder.Build();

// Apply migrations at startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<VesselDbContext>();
    db.Database.Migrate();
}

// Ensure the blob container exists — required on first run against a fresh
// storage account or the Azurite local emulator. If blob storage is not
// configured, log a warning instead of failing: the API still works, only
// document features are unavailable.
try
{
    var blobService = app.Services.GetRequiredService<BlobServiceClient>();
    blobService.GetBlobContainerClient(builder.Configuration["AzureBlob:ContainerName"])
        .CreateIfNotExists();
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex,
        "Blob storage is not configured or unreachable — document upload/download will be unavailable");
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

//------- Security headers ---------

app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    // Prevent sensitive API responses from being cached by browsers or proxies
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.Headers.Append("Cache-Control", "no-store");
    }
    await next();
});

// CORS must run before rate limiting and authentication
app.UseCors("StrictFrontendPolicy");

// Rate limiting after CORS so OPTIONS preflight requests are not counted against
// the limit, but before authentication so rejected requests never reach JWT validation
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();