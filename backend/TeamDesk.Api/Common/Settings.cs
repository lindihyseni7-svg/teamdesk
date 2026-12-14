namespace TeamDesk.Common;

// The settings classes. Each one is filled from a section of appsettings.json (see Program.cs).

public class AppOptions
{
    /// <summary>Used to build links in emails, e.g. http://localhost:3000/tickets/{id}.</summary>
    public string FrontendUrl { get; set; } = "http://localhost:3000";
}

public class EmailOptions
{
    /// <summary>Empty = no mail server, emails are written to the console. "localhost" = Mailpit.</summary>
    public string Host { get; set; } = "";
    public int Port { get; set; } = 1025;
    public bool UseSsl { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string FromAddress { get; set; } = "support@teamdesk.test";
    public string FromName { get; set; } = "TeamDesk Support";
}

public class JwtOptions
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}

public class StorageOptions
{
    public string RootPath { get; set; } = "uploads";
}
