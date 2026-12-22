namespace GamexBusinessPage.Models.Contact;

public sealed class SmtpSettings
{
    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 587;

    public bool EnableSsl { get; set; } = true;

    public string? UserName { get; set; }

    public string? Password { get; set; }

    public string FromAddress { get; set; } = string.Empty;

    /// <summary>
    /// How long one message may take. SmtpClient.Timeout does not cover SendMailAsync,
    /// which would wait forever for a server that accepts the connection and goes quiet.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;
}
