using SharedLayer.ConfigClasses;

namespace BlogBack.Tests;

public class EmailSettingsTests
{
    [Fact]
    public void AuthUsername_FallsBackToSenderEmail_WhenUsernameNotSet()
    {
        var settings = new EmailSettings { SenderEmail = "blog@example.com" };

        Assert.Equal("blog@example.com", settings.AuthUsername);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AuthUsername_FallsBackToSenderEmail_WhenUsernameBlank(string username)
    {
        var settings = new EmailSettings
        {
            SenderEmail = "blog@example.com",
            Username = username,
        };

        Assert.Equal("blog@example.com", settings.AuthUsername);
    }

    [Fact]
    public void AuthUsername_UsesUsername_WhenSet()
    {
        // Relay providers (Brevo/Resend/Mailjet) authenticate with a login that
        // differs from the verified sender address.
        var settings = new EmailSettings
        {
            SenderEmail = "blog@example.com",
            Username = "relay-login@example.com",
        };

        Assert.Equal("relay-login@example.com", settings.AuthUsername);
    }

    [Fact]
    public void AuthUsername_TrimsUsername()
    {
        var settings = new EmailSettings
        {
            SenderEmail = "blog@example.com",
            Username = "  relay-login@example.com  ",
        };

        Assert.Equal("relay-login@example.com", settings.AuthUsername);
    }

    [Fact]
    public void AuthUsername_TrimsSenderEmailFallback()
    {
        var settings = new EmailSettings { SenderEmail = "  blog@example.com  " };

        Assert.Equal("blog@example.com", settings.AuthUsername);
    }
}
