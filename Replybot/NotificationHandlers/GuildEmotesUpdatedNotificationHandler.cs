using DiscordDotNetUtilities.Interfaces;
using Replybot.BusinessLayer;
using Replybot.Notifications;

namespace Replybot.NotificationHandlers;

public class GuildEmotesUpdatedNotificationHandler(
    IGuildConfigurationBusinessLayer guildConfigurationBusinessLayer,
    SystemChannelPoster systemChannelPoster,
    ILogger<DiscordBot> logger
    ) : IEventHandler<GuildEmotesUpdatedNotification>
{
    public Task HandleAsync(GuildEmotesUpdatedNotification notification, CancellationToken cancellationToken)
    {
        _ = Task.Run(async () =>
        {
            var oldGuild = notification.OldGuild;
            var newGuild = notification.NewGuild;

            var addedEmotes = newGuild.Emotes.Where(e => !oldGuild.Emotes.Contains(e)).ToList();
            var removedEmoteNames = oldGuild.Emotes.Where(e => !newGuild.Emotes.Contains(e)).Select(e => $"{e.Name}").ToList();

            var changedEmotes = newGuild.Emotes.Where(e =>
            {
                var oldEmote = oldGuild.Emotes.FirstOrDefault(o => o.Id == e.Id);
                if (oldEmote == null)
                {
                    return false;
                }

                return oldEmote.Name != e.Name;
            })
            .Select(e =>
            {
                var oldEmote = oldGuild.Emotes.First(o => o.Id == e.Id);
                return $"{oldEmote.Name} ➡️ {e.Name} {e}";
            }).ToList();

            if (addedEmotes.Count == 0 && removedEmoteNames.Count == 0 && changedEmotes.Count == 0)
            {
                return Task.CompletedTask;
            }

            var guildConfig = await guildConfigurationBusinessLayer.GetGuildConfiguration(notification.NewGuild);

            if (guildConfig == null)
            {
                logger.LogError(
                    $"No guild configuration found for the guild with id {newGuild.Id} ({newGuild.Name})");
                return Task.CompletedTask;
            }

            if (!guildConfig.EnableEmoteUpdateAnnouncements)
            {
                return Task.CompletedTask;
            }

            var message = "";

            if (addedEmotes.Count > 0)
            {
                message += $"Added Emote{(addedEmotes.Count > 1 ? "s" : "")}: {string.Join(" ", addedEmotes)}\n";
            }

            if (removedEmoteNames.Count > 0)
            {
                message += $"Removed Emote{(removedEmoteNames.Count > 1 ? "s" : "")}: {string.Join(", ", removedEmoteNames)}\n";
            }

            if (changedEmotes.Count > 0)
            {
                message += $"Changed Emote{(changedEmotes.Count > 1 ? "s" : "")}:\n{string.Join("\n", changedEmotes)}\n";
            }

            await systemChannelPoster.PostMessageToGuildSystemChannel(newGuild,
                $"## Emote Update!\n{message}",
                $"Guild: {newGuild.Name} ({newGuild.Id})",
                typeof(GuildEmotesUpdatedNotificationHandler));

            return Task.CompletedTask;
        }, cancellationToken);
        return Task.CompletedTask;
    }
}
