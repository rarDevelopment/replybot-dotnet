namespace Replybot.Models;

public class InternetGameDatabaseSettings(string clientId, string clientSecret, string websiteUrl)
{
    public string ClientId { get; } = clientId;
    public string ClientSecret { get; } = clientSecret;
    public string WebsiteUrl { get; } = websiteUrl;
}