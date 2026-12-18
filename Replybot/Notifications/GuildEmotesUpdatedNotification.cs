namespace Replybot.Notifications;

public class GuildEmotesUpdatedNotification(SocketGuild oldGuild, SocketGuild newGuild)
{
    public SocketGuild OldGuild { get; } = oldGuild;
    public SocketGuild NewGuild { get; } = newGuild;
}
