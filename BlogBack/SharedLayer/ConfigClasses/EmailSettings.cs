using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharedLayer.ConfigClasses;

public class EmailSettings
{
    public const string SectionName = "EmailSettings";
    public string Server { get; set; } = string.Empty;
    public int Port { get; set; }

    /// <summary>
    /// Optional SMTP login. Leave empty when the provider authenticates with the
    /// sender address itself (e.g. Gmail). Free relay providers such as Brevo,
    /// Resend, and Mailjet issue a separate SMTP username that differs from the
    /// verified sender address — set it here for those.
    /// </summary>
    public string Username { get; set; } = string.Empty;
    public string SenderEmail { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    /// <summary>Credential used to authenticate to the SMTP server.</summary>
    public string AuthUsername =>
        string.IsNullOrWhiteSpace(Username)
            ? (SenderEmail ?? string.Empty).Trim()
            : Username.Trim();
}
