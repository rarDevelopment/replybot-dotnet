using Replybot.BusinessLayer;

namespace Replybot;

public class RoleHelper(IGuildConfigurationBusinessLayer configurationBusinessLayer)
{
    public async Task<bool> CanAdministrate(IGuild guild, IGuildUser guildUser, bool[]? otherPermissions = null)
    {
        return guildUser.GuildPermissions.Administrator
               || await configurationBusinessLayer.CanUserAdmin(guild, guildUser)
               || (otherPermissions != null && otherPermissions.Any(p => p));
    }
}