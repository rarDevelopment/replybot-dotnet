namespace Replybot.SlashCommands;

public class NukeChannelSlashCommand(RoleHelper roleHelper)
    : InteractionModuleBase<SocketInteractionContext>
{
    private const string YesToConfirmKey = "yes_to_confirm";
    private const string YesOrNoKey = "yes_or_no";
    private const string ChannelToNukeKey = "channel_to_nuke";
    private const string ChannelToNukeIdKey = "channel_to_nuke_id";
    private const string YesText = "yes";
    public const string ModalCustomId = "nuke_channel";

    [SlashCommand("nuke-channel", "Delete and re-create a channel.")]
    public async Task NukeChannel([Summary("channel_to_nuke","The channel you wish to delete (you will be asked to confirm)")] IGuildChannel channelToNuke)
    {
        var member = Context.Guild.Users.FirstOrDefault(u => u.Id == Context.User.Id);
        if (member == null)
        {
            await RespondAsync("Hmm, something is wrong, you aren't able to do that.");
            return;
        }

        if (await roleHelper.CanAdministrate(Context.Guild, member,
                otherPermissions: [member.GuildPermissions.ManageChannels]))
        {
            var mb = new ModalBuilder()
                .WithTitle("Nuke Channel")
                .WithCustomId(ModalCustomId)
                .AddTextInput("ChannelID (Don't Change)", ChannelToNukeIdKey, value: channelToNuke.Id.ToString())
                .AddTextInput("Re-enter the channel name to confirm", ChannelToNukeKey,
                    description: $"Channel: {channelToNuke.Name}")
                .AddSelectMenu("Are you sure you want to do this?",
                    YesOrNoKey,
                    [
                        new SelectMenuOptionBuilder("No",
                            "no",
                            "Abort the delete.",
                            new Emoji("👎🏼"),
                            true),
                        new SelectMenuOptionBuilder("Yes",
                            YesText,
                            "Confirm the delete.",
                            new Emoji("👍🏼"))
                    ])
                .AddTextInput("Type 'yes' to confirm.", YesToConfirmKey, maxLength: 3)
                .AddTextDisplay("Clicking Submit will delete the channel entirely and recreate it with the same properties. Your conversations will be gone.")
                ;

            await RespondWithModalAsync(mb.Build());
            return;
        }

        await RespondAsync("You aren't allowed to do that!");
    }

    public static async Task OnModalSubmitted(SocketModal modal)
    {
        await modal.DeferAsync();

        List<SocketMessageComponentData> components = modal.Data.Components.ToList();
        var channelToNukeIdString = components.First(x => x.CustomId == ChannelToNukeIdKey).Value;
        var channelToNukeConfirmation = components.First(x => x.CustomId == ChannelToNukeKey).Value;
        var yesOrNoConfirm = components.First(x => x.CustomId == YesOrNoKey).Values?.FirstOrDefault();
        var yesToConfirm = components.First(x => x.CustomId == YesToConfirmKey).Value;

        if (modal.Channel is not SocketTextChannel callingChannel)
        {
            await modal.FollowupAsync("You cannot run this outside of a server channel, and the channel must be a text channel.");
            return;
        }

        var guild = callingChannel.Guild;

        if (!ulong.TryParse(channelToNukeIdString, out var channelToNukeId))
        {
            await modal.FollowupAsync("You must provide a numerical Channel ID.");
            return;
        }

        var channelToDelete = callingChannel.Guild.GetChannel(channelToNukeId);

        if (channelToDelete == null)
        {
            await modal.FollowupAsync("Could not find a channel with that ID.");
            return;
        }

        if (channelToDelete is not SocketTextChannel textChannel)
        {
            await modal.FollowupAsync("Only text channels can be nuked.");
            return;
        }

        List<string> errorTexts = [];

        if (channelToNukeConfirmation != channelToDelete.Name)
        {
            errorTexts.Add("Your typed channel name did not match the channel you selected to delete.");
        }

        if (yesOrNoConfirm != YesText)
        {
            errorTexts.Add("Did not select Yes from the dropdown.");
        }

        if (yesToConfirm != YesText)
        {
            errorTexts.Add("Did not type 'yes' in the confirmation box.");
        }

        if (errorTexts.Count != 0)
        {
            await modal.FollowupAsync(
                $"You did not meet the confirmation requirements for the channel to be nuked so it will not be done. These requirements were not met:\n{string.Join("\n", errorTexts)}");
            return;
        }

        var channelCreated = await guild.CreateTextChannelAsync(textChannel.Name, p =>
        {
            p.Topic = textChannel.Topic;
            p.CategoryId = textChannel.CategoryId;
            p.Position = textChannel.Position;
            p.PermissionOverwrites = textChannel.PermissionOverwrites.ToList();
            p.IsNsfw = textChannel.IsNsfw;
            p.SlowModeInterval = textChannel.SlowModeInterval;
            p.DefaultSlowModeInterval = textChannel.DefaultSlowModeInterval;
            p.AutoArchiveDuration = textChannel.DefaultArchiveDuration;
            p.Flags = textChannel.Flags;
        });

        await textChannel.DeleteAsync();
        await channelCreated.ModifyAsync(p => p.Position = textChannel.Position);

        const string doneMessage = "Ahh, a fresh new channel.";
        if (callingChannel.Id == textChannel.Id)
        {
            // the interaction's channel no longer exists, so a followup can't be posted there
            await channelCreated.SendMessageAsync(doneMessage);
        }
        else
        {
            await modal.FollowupAsync(doneMessage);
        }
    }
}
