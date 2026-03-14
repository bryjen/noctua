using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Sinks.Grafana.Loki;
using SmartFinances.Web.Services.User;
using SmartFinances.Web.Services.User.Auth;
using SmartFinances.Web.Services.User.Jwt;

namespace SmartFinances.Web.Configuration.Builder;

[SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
[SuppressMessage("ReSharper", "ConvertToExtensionBlock")]
[SuppressMessage("ReSharper", "UnusedMember.Global")]
public static class GeneralConfiguration
{
    /// <summary>
    /// Resolves CORS allowed origins from configuration.
    /// If an environment variable is set, use it (comma-separated). Otherwise, fall back to `appsettings.json` array.
    /// </summary>
    internal static string[] GetCorsAllowedOrigins(IConfiguration configuration)
    {
        // Check environment variable first
        var corsOriginsString = configuration["Cors__AllowedOrigins"]
                              ?? Environment.GetEnvironmentVariable("Cors__AllowedOrigins");

        if (!string.IsNullOrWhiteSpace(corsOriginsString))
        {
            return corsOriginsString.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        // Fall back to appsettings.json array
        var corsOriginsArray = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
        return corsOriginsArray ?? Array.Empty<string>();
    }
    
    /// <summary>
    /// Configures Serilog logging for non-development environments.
    /// In development, the default ASP.NET logging pipeline is used to preserve
    /// console formatting and avoid shipping local logs to Loki.
    /// In production, logs are shipped to Grafana Loki via the host Docker gateway,
    /// labeled by app name and environment.
    /// </summary>
    /// <param name="builder">The <see cref="WebApplicationBuilder"/> to configure.</param>
    /// <returns>The same <see cref="WebApplicationBuilder"/> for chaining.</returns>
    public static WebApplicationBuilder ConfigureLogging(
        this WebApplicationBuilder builder)
    {
        if (builder.Environment.IsDevelopment())
            return builder;
        
        var lokiUrl = builder.Environment.IsDevelopment() 
            ? "http://100.111.130.40:3100" 
            : "http://host.docker.internal:3100";

        builder.Host.UseSerilog((context, services, configuration) => configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .WriteTo.Console(
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}",
                theme: Serilog.Sinks.SystemConsole.Themes.AnsiConsoleTheme.Code,
                applyThemeToRedirectedOutput: true
            )
            .WriteTo.GrafanaLoki(lokiUrl, new[]
            {
                new LokiLabel { Key = "app", Value = "noctua" },
                new LokiLabel { Key = "env", Value = builder.Environment.EnvironmentName }
            }));
    
        return builder;
    }

    /// <summary>
    /// Configures Cross-Origin Resource Sharing (CORS) for the application.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configuration">The configuration instance to read CORS settings from.</param>
    /// <returns>True if CORS was configured, false if CORS is disabled.</returns>
    /// <remarks>
    /// <para>
    /// CORS can be disabled by setting "Cors:Enabled" to false in configuration or environment variable "Cors__Enabled" to "false".
    /// When disabled, CORS services are still registered (for middleware compatibility) but no CORS policy is added,
    /// and UseCors() middleware will not be called in the pipeline.
    /// </para>
    /// <para>
    /// CORS origins are resolved from configuration in the following order:
    /// 1. Environment variable "Cors__AllowedOrigins" (comma-separated)
    /// 2. Configuration section "Cors:AllowedOrigins" (array)
    /// </para>
    /// <para>
    /// If no origins are configured, the policy allows all origins, methods, and headers (permissive mode).
    /// When specific origins are configured, the policy allows credentials and uses those origins only.
    /// </para>
    /// </remarks>
    public static bool ConfigureCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Check if CORS is disabled
        var corsEnabled = configuration.GetValue<bool>("Cors:Enabled", true);
        var corsEnabledEnv = configuration["Cors__Enabled"] ?? Environment.GetEnvironmentVariable("Cors__Enabled");
        if (!string.IsNullOrWhiteSpace(corsEnabledEnv) && bool.TryParse(corsEnabledEnv, out var parsed))
        {
            corsEnabled = parsed;
        }

        // Always register CORS services for middleware compatibility, but only add policy if enabled
        services.AddCors(options =>
        {
            if (corsEnabled)
            {
                var corsOrigins = GetCorsAllowedOrigins(configuration);
                options.AddDefaultPolicy(policy =>
                {
                    if (corsOrigins.Length == 0)
                    {
                        // Allow all origins (permissive mode) - cannot use AllowCredentials() with AllowAnyOrigin()
                        policy.AllowAnyOrigin()
                            .AllowAnyMethod()
                            .AllowAnyHeader();
                    }
                    else
                    {
                        // Specific origins - can use credentials
                        policy.WithOrigins(corsOrigins)
                            .AllowAnyMethod()
                            .AllowAnyHeader()
                            .AllowCredentials();
                    }
                });
            }
            // If CORS is disabled, no policy is added, so CORS headers won't be applied
        });

        return corsEnabled;
    }

    /// <summary>
    /// Configures JWT Bearer authentication and authorization for the application.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configuration">The configuration instance to read JWT settings from.</param>
    /// <param name="environment">The hosting environment to determine test mode behavior.</param>
    /// <remarks>
    /// <para>
    /// Reads JWT configuration from the "Jwt" section, including:
    /// - Secret: The signing key for JWT tokens (required)
    /// - Issuer: The token issuer (required)
    /// - Audience: The token audience (required)
    /// </para>
    /// <para>
    /// In test environments, if no JWT secret is configured, a default test secret is provided
    /// to allow the application to start deterministically.
    /// </para>
    /// <para>
    /// Token validation includes issuer, audience, lifetime, and signing key validation.
    /// Clock skew is set to zero for strict time validation.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">Thrown when JWT Secret is not configured in non-test environments.</exception>
    public static void ConfigureJwtAuth(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        // Add JWT Authentication
        var jwtSettings = configuration.GetSection("Jwt");

        // Tests (WebApplicationFactory) can run before test-specific configuration overrides are applied.
        // Provide a safe default JWT secret in Test environment so the host can start deterministically.
        if (environment.IsEnvironment("Test") && string.IsNullOrWhiteSpace(jwtSettings["Secret"]))
        {
            configuration["Jwt:Secret"] = "TestJwtSecret_ForLocalUnitTests_ChangeMe_1234567890";
            jwtSettings = configuration.GetSection("Jwt");
        }
        var secretKey = jwtSettings["Secret"] ?? throw new InvalidOperationException("JWT Secret not configured");

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings["Issuer"],
                    ValidAudience = jwtSettings["Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorization(options =>
        {
            // Allow anonymous access to API documentation endpoints
            options.FallbackPolicy = null; // No global authorization requirement
        });
    }
    
    /// <summary>
    /// Configures rate limiting for the application.
    /// </summary>
    /// <remarks>
    /// Sets up three rate limiting policies:
    /// - Global: Applies to all requests (100 requests per minute per IP/user)
    /// - Auth: Stricter limits for authentication endpoints (5 requests per minute per IP)
    /// - Authenticated: Higher limits for authenticated users (200 requests per minute per user)
    /// </remarks>
    public static void ConfigureRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var globalConfig = configuration.GetSection("RateLimiting:Global");
        var authConfig = configuration.GetSection("RateLimiting:Auth");
        var authenticatedConfig = configuration.GetSection("RateLimiting:Authenticated");

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Global rate limiter - applies to all requests
            var globalPermitLimit = globalConfig.GetValue<int>("PermitLimit", 100);
            var globalWindowMinutes = globalConfig.GetValue<int>("WindowMinutes", 1);
            var globalQueueLimit = globalConfig.GetValue<int>("QueueLimit", 10);

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                // Use authenticated user ID if available, otherwise use IP address
                var partitionKey = context.User.Identity?.Name
                    ?? context.Connection.RemoteIpAddress?.ToString()
                    ?? "anonymous";

                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: partitionKey,
                    factory: partition => new FixedWindowRateLimiterOptions
                    {
                        AutoReplenishment = true,
                        PermitLimit = globalPermitLimit,
                        Window = TimeSpan.FromMinutes(globalWindowMinutes),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = globalQueueLimit
                    });
            });

            // Auth endpoints policy - stricter limits to prevent brute force attacks (IP-based)
            var authPermitLimit = authConfig.GetValue<int>("PermitLimit", 5);
            var authWindowMinutes = authConfig.GetValue<int>("WindowMinutes", 1);
            var authQueueLimit = authConfig.GetValue<int>("QueueLimit", 2);

            options.AddPolicy("auth", context =>
            {
                var partitionKey = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: partitionKey,
                    factory: partition => new FixedWindowRateLimiterOptions
                    {
                        AutoReplenishment = true,
                        PermitLimit = authPermitLimit,
                        Window = TimeSpan.FromMinutes(authWindowMinutes),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = authQueueLimit
                    });
            });

            // Authenticated users policy - higher limits for authenticated users
            var authenticatedPermitLimit = authenticatedConfig.GetValue<int>("PermitLimit", 200);
            var authenticatedWindowMinutes = authenticatedConfig.GetValue<int>("WindowMinutes", 1);
            var authenticatedQueueLimit = authenticatedConfig.GetValue<int>("QueueLimit", 20);

            options.AddPolicy("authenticated", context =>
            {
                var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (userId == null)
                {
                    // If not authenticated, use no limiter (will fall back to global)
                    return RateLimitPartition.GetNoLimiter("anonymous");
                }

                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: userId,
                    factory: partition => new FixedWindowRateLimiterOptions
                    {
                        AutoReplenishment = true,
                        PermitLimit = authenticatedPermitLimit,
                        Window = TimeSpan.FromMinutes(authenticatedWindowMinutes),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = authenticatedQueueLimit
                    });
            });

            // Custom response when rate limit is exceeded
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.ContentType = "application/json";

                // Try to get retry after from metadata
                var retryAfter = 60; // default to 60 seconds
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfterValue))
                {
                    retryAfter = (int)((TimeSpan)retryAfterValue).TotalSeconds;
                }

                context.HttpContext.Response.Headers.RetryAfter = retryAfter.ToString();

                var response = new
                {
                    message = "Rate limit exceeded. Please try again later.",
                    retryAfter = retryAfter
                };

                await context.HttpContext.Response.WriteAsJsonAsync(response, cancellationToken);
            };
        });
    }

    /// <summary>
    /// Configures authentication-related services.
    /// </summary>
    public static void ConfigureAuthServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHttpClient();
        services.AddScoped<JwtTokenService>();
        services.AddScoped<RefreshTokenService>();
        services.AddScoped<PasswordValidator>();
        services.AddScoped<AuthService>();

        /*
        // Configure PasswordResetService
        services.AddScoped<PasswordResetService>(sp =>
        {
            var frontendUrl = configuration["Frontend:BaseUrl"] ?? throw new InvalidOperationException("Frontend URL not configured");
            return new PasswordResetService(
                sp.GetRequiredService<AppDbContext>(),
                sp.GetRequiredService<RenderMjmlEmailService>(),
                sp.GetRequiredService<PasswordValidator>(),
                frontendUrl);
        });
         */
    }

    /// <summary>
    /// Configures JSON serialization options for ASP.NET Core controllers.
    /// </summary>
    /// <param name="options">The JSON options to configure.</param>
    /// <remarks>
    /// <para>
    /// Applies the following JSON serialization settings:
    /// - WriteIndented: true - Formats JSON output with indentation for readability
    /// - PropertyNamingPolicy: SnakeCaseLower - Converts property names to snake_case
    /// - PropertyNameCaseInsensitive: true - Allows case-insensitive property name matching during deserialization
    /// </para>
    /// <para>
    /// This method is used internally by the JSON options configuration callback.
    /// </para>
    /// </remarks>
    public static void ConfigureJsonCallback(JsonOptions options)
    {
        var jsonSerializerOptions = options.JsonSerializerOptions;
        jsonSerializerOptions.WriteIndented = true;
        jsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
        jsonSerializerOptions.PropertyNameCaseInsensitive = true;
    }
}



