using System.Diagnostics.CodeAnalysis;

namespace SmartFinances.Configuration.Options;

#region Auth
    /// Settings for hard coded account, if set.
    [SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
    public sealed class AuthModeOptions
    {
        public const string SectionName = "AuthMode";
        
        public string Mode { get; set; } = "Live";
        public Guid DemoUserId { get; set; } = Guid.Parse("00000000-0000-0000-0000-000000000001");
        public string DemoEmail { get; set; } = "default@smartfinances.local";
        public bool IsDemoMode => string.Equals(Mode, "Demo", StringComparison.OrdinalIgnoreCase);
    }

    /// JWT authentication settings.
    public class JwtSettings
    {
        public const string SectionName = "Jwt";

        public string Secret { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public int AccessTokenExpirationMinutes { get; set; } = 120;
        public int RefreshTokenExpirationDays { get; set; } = 30;
    }

    /// OAuth provider settings.
    public class OAuthSettings
    {
        public const string SectionName = "OAuth";

        public GoogleOAuthSettings Google { get; set; } = new();
        public MicrosoftOAuthSettings Microsoft { get; set; } = new();
    }

    /// Google OAuth settings.
    public class GoogleOAuthSettings
    {
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
    }

    /// Microsoft OAuth settings.
    public class MicrosoftOAuthSettings
    {
        public string ClientId { get; set; } = string.Empty;
        public string TenantId { get; set; } = "common";
        public string ClientSecret { get; set; } = string.Empty;
    }
    /// Email sending settings (Resend).
    public class EmailSettings
    {
        public const string SectionName = "Email:Resend";
        public string ApiKey { get; set; } = string.Empty;
        public string Domain { get; set; } = string.Empty; // e.g. "noctua.app"
    }

    /// Local registration and sign-in policy.
    public sealed class LocalAuthOptions
    {
        public const string SectionName = "Auth:Local";

        /// <summary>
        /// When true, local sign-in requires <see cref="Microsoft.AspNetCore.Identity.IdentityUser.EmailConfirmed"/>
        /// and registration sends a confirmation email.
        /// </summary>
        public bool RequireEmailConfirmationForSignIn { get; set; }
    }
#endregion
