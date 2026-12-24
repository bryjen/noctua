using Microsoft.Extensions.Options;
using Mjml.Net;
using Resend;
using SmartFinances.Configuration.Options;

namespace SmartFinances.Services.Email;

/// <summary>
/// Service for sending emails using Resend and MJML templates.
/// </summary>
public class EmailService(IResend resendClient, IOptions<EmailSettings> emailSettings)
{
    private readonly EmailSettings _settings = emailSettings.Value;
    private string FromAddress => $"noreply@{_settings.Domain}";

    public async Task SendPasswordResetEmailAsync(string toEmail, string resetLink, CancellationToken cancellationToken = default)
    {
        var emailMjmlTemplate = MjmlTemplates.PasswordResetTemplate(resetLink);
        var emailHtmlBody = await new MjmlRenderer().RenderAsync(emailMjmlTemplate, options: null, cancellationToken);
        await SendHtmlEmailAsync(toEmail, "Reset your Noctua password", emailHtmlBody.Html, cancellationToken);
    }

    public async Task SendConfirmationEmailAsync(string toEmail, string confirmationLink, CancellationToken cancellationToken = default)
    {
        var emailMjmlTemplate = MjmlTemplates.ConfirmationEmailTemplate(confirmationLink);
        var emailHtmlBody = await new MjmlRenderer().RenderAsync(emailMjmlTemplate, options: null, cancellationToken);
        await SendHtmlEmailAsync(toEmail, "Confirm your Noctua account", emailHtmlBody.Html, cancellationToken);
    }

    public async Task SendHtmlEmailAsync(
        string toEmail, 
        string subject, 
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        var message = new EmailMessage
        {
            From = FromAddress,
            To = toEmail,
            Subject = subject,
            HtmlBody = htmlBody
        };

        var resp = await resendClient.EmailSendAsync(message, cancellationToken);
        
        if (resp.Exception is not null)
        {
            throw resp.Exception;
        }
    }
}

internal static class MjmlTemplates
{
    public static string PasswordResetTemplate(string resetLink) =>
$$"""
<mjml>
  <mj-head>
    <mj-title>Reset Your Noctua Password</mj-title>
    <mj-preview>Security verification for your Noctua account password reset.</mj-preview>
    <mj-attributes>
      <mj-all font-family="'Inter', ui-sans-serif, system-ui, sans-serif" />
      <mj-text line-height="1.6" color="#1f2937" />
      <mj-section padding="0px" />
    </mj-attributes>
    <mj-style>
      .link-secondary { color: #6b7280 !important; text-decoration: none !important; }
      @media only screen and (max-width:480px) {
        .mobile-padding { padding: 24px !important; }
      }
    </mj-style>
    <mj-font name="Inter" href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700&display=swap" />
  </mj-head>
  <mj-body background-color="#f8fafc">

    <!-- Header / Simpler Lucide-style Logo -->
    <mj-section padding="40px 20px 24px">
      <mj-column>
        <!-- Simple Lucide "Bird" Icon -->
        <mj-image width="40px" src="https://raw.githubusercontent.com/lucide-icons/lucide/main/icons/bird.svg" alt="noctua logo" padding-bottom="12px" />
        <mj-text align="center" font-size="22px" font-weight="700" color="#0f172a" letter-spacing="-0.03em">
          Noctua
        </mj-text>
      </mj-column>
    </mj-section>

    <!-- Main Content Card -->
    <mj-section padding="0px 20px">
      <mj-column background-color="#ffffff" border-radius="8px" border="1px solid #e2e8f0" padding="40px" css-class="mobile-padding">
        
        <mj-text align="center" font-size="20px" font-weight="700" color="#0f172a" padding-bottom="12px">
          Reset your password
        </mj-text>

        <mj-text align="center" font-size="15px" color="#475569" padding-bottom="24px">
          We received a request to reset your password for your <b>Noctua</b> account. Click the button below to proceed.
        </mj-text>

        <!-- Centered Primary Button -->
        <mj-button background-color="#facc15" color="#0f172a" font-size="15px" font-weight="600" border-radius="6px" align="center" padding="0px" inner-padding="14px 28px" href="{{resetLink}}">
          Reset Password
        </mj-button>

        <mj-text align="center" font-size="13px" color="#94a3b8" padding-top="24px">
          This link will expire in 60 minutes for your security.
        </mj-text>

        <mj-divider border-width="1px" border-color="#f1f5f9" padding="32px 0" />

        <mj-text align="center" font-size="14px" font-weight="600" color="#0f172a" padding-bottom="4px">
          Didn't request this?
        </mj-text>
        <mj-text align="center" font-size="14px" color="#64748b">
          If you didn't make this request, you can safely ignore this email. Your password will remain unchanged.
        </mj-text>

        <mj-text align="center" font-size="12px" color="#94a3b8" padding-top="32px" line-height="1.4">
          Button not working? Copy and paste this link:<br />
          <a href="{{resetLink}}" style="color: #facc15; text-decoration: none; word-break: break-all;">{{resetLink}}</a>
        </mj-text>

      </mj-column>
    </mj-section>

    <!-- Simple Footer -->
    <mj-section padding="32px 20px">
      <mj-column>
        <mj-text align="center" font-size="12px" color="#94a3b8">
          &copy; 2026 Noctua. All rights reserved.
        </mj-text>
        <mj-text align="center" font-size="12px" color="#94a3b8" padding-top="8px">
          <a href="#" class="link-secondary">Privacy</a> &nbsp;•&nbsp; 
          <a href="#" class="link-secondary">Terms</a> &nbsp;•&nbsp; 
          <a href="#" class="link-secondary">Support</a>
        </mj-text>
      </mj-column>
    </mj-section>

  </mj-body>
</mjml>

""";

    public static string ConfirmationEmailTemplate(string confirmationLink) =>
$$"""
<mjml>
  <mj-head>
    <mj-title>Confirm Your Noctua Account</mj-title>
    <mj-preview>Please confirm your email address to activate your Noctua account.</mj-preview>
    <mj-attributes>
      <mj-all font-family="'Inter', ui-sans-serif, system-ui, sans-serif" />
      <mj-text line-height="1.6" color="#1f2937" />
      <mj-section padding="0px" />
    </mj-attributes>
    <mj-style>
      .link-secondary { color: #6b7280 !important; text-decoration: none !important; }
      @media only screen and (max-width:480px) {
        .mobile-padding { padding: 24px !important; }
      }
    </mj-style>
    <mj-font name="Inter" href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700&display=swap" />
  </mj-head>
  <mj-body background-color="#f8fafc">

    <!-- Header -->
    <mj-section padding="40px 20px 24px">
      <mj-column>
        <mj-image width="40px" src="https://raw.githubusercontent.com/lucide-icons/lucide/main/icons/bird.svg" alt="noctua logo" padding-bottom="12px" />
        <mj-text align="center" font-size="22px" font-weight="700" color="#0f172a" letter-spacing="-0.03em">
          Noctua
        </mj-text>
      </mj-column>
    </mj-section>

    <!-- Main Content Card -->
    <mj-section padding="0px 20px">
      <mj-column background-color="#ffffff" border-radius="8px" border="1px solid #e2e8f0" padding="40px" css-class="mobile-padding">
        
        <mj-text align="center" font-size="20px" font-weight="700" color="#0f172a" padding-bottom="12px">
          Confirm your email
        </mj-text>

        <mj-text align="center" font-size="15px" color="#475569" padding-bottom="24px">
          Welcome to <b>Noctua</b>! Please click the button below to confirm your email address and activate your account.
        </mj-text>

        <!-- Centered Primary Button -->
        <mj-button background-color="#facc15" color="#0f172a" font-size="15px" font-weight="600" border-radius="6px" align="center" padding="0px" inner-padding="14px 28px" href="{{confirmationLink}}">
          Confirm Email
        </mj-button>

        <mj-divider border-width="1px" border-color="#f1f5f9" padding="32px 0" />

        <mj-text align="center" font-size="14px" color="#64748b">
          If you didn't create an account with Noctua, you can safely ignore this email.
        </mj-text>

        <mj-text align="center" font-size="12px" color="#94a3b8" padding-top="32px" line-height="1.4">
          Button not working? Copy and paste this link:<br />
          <a href="{{confirmationLink}}" style="color: #facc15; text-decoration: none; word-break: break-all;">{{confirmationLink}}</a>
        </mj-text>

      </mj-column>
    </mj-section>

    <!-- Simple Footer -->
    <mj-section padding="32px 20px">
      <mj-column>
        <mj-text align="center" font-size="12px" color="#94a3b8">
          &copy; 2026 Noctua. All rights reserved.
        </mj-text>
      </mj-column>
    </mj-section>

  </mj-body>
</mjml>
""";
}
