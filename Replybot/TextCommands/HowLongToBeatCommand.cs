using System.Text.RegularExpressions;
using DiscordDotNetUtilities.Interfaces;
using Replybot.BusinessLayer.Extensions;
using Replybot.Models;
using Replybot.ServiceLayer;
using Replybot.TextCommands.Models;

namespace Replybot.TextCommands;

public class HowLongToBeatCommand(InternetGameDatabaseSettings internetGameDatabaseSettings,
        HowLongToBeatSettings howLongToBeatSettings,
        InternetGameDatabaseApi internetGameDatabaseApi,
        IDiscordFormatter discordFormatter,
        ILogger<DiscordBot> logger)
    : ITextCommand
{
    private const string UrlKeyword = "{{URL}}";
    private const string QueryKeyword = "{{QUERY}}";
    private const string SearchUrlTemplate = $"{UrlKeyword}search?utf8=✓&q={QueryKeyword}";
    private const string HltbSearchUrlTemplate = $"{UrlKeyword}?q={QueryKeyword}#search";
    private const string SearchTermKey = "searchTerm";
    private const string TriggerRegexPattern = $"(hltb|how long to beat|game length) +(?<{SearchTermKey}>(.*))\\??";
    private const int MaxGames = 5;
    private readonly TimeSpan _matchTimeout = TimeSpan.FromMilliseconds(100);

    public bool CanHandle(TextCommandReplyCriteria replyCriteria)
    {
        return replyCriteria.IsBotNameMentioned &&
               Regex.IsMatch(replyCriteria.MessageText,
                   TriggerRegexPattern,
                   RegexOptions.IgnoreCase,
                   _matchTimeout);
    }

    public async Task<CommandResponse> Handle(SocketMessage message)
    {
        var embed = await GetHowLongToBeatEmbed(message);

        return new CommandResponse
        {
            Embed = embed,
            Reactions = null,
            StopProcessing = true,
            NotifyWhenReplying = true,
        };
    }

    private async Task<Embed?> GetHowLongToBeatEmbed(SocketMessage message)
    {
        var match = Regex.Match(message.Content, TriggerRegexPattern, RegexOptions.IgnoreCase, _matchTimeout);
        if (match.Success)
        {
            var searchText = match.Groups[SearchTermKey].Value.CleanString();
            var searchUrl =
                SearchUrlTemplate
                    .Replace(UrlKeyword, internetGameDatabaseSettings.WebsiteUrl)
                    .Replace(QueryKeyword, Uri.EscapeDataString(searchText));
            var hltbSearchUrl =
                HltbSearchUrlTemplate
                    .Replace(UrlKeyword, howLongToBeatSettings.BaseUrl)
                    .Replace(QueryKeyword, Uri.EscapeDataString(searchText));

            try
            {
                var gamesFound = await internetGameDatabaseApi.SearchGames(searchText);
                if (gamesFound.Count <= 0)
                {
                    return BuildErrorEmbed(message, searchUrl, hltbSearchUrl);
                }

                var gamesToProcess = gamesFound.Take(MaxGames).ToList();
                var gameIds = gamesToProcess.Select(g => g.Id).Where(id => id != null);
                var gameTimes = await internetGameDatabaseApi.GetGameTimes(gameIds);

                var embedFieldBuilders = new List<EmbedFieldBuilder>();

                foreach (var game in gamesToProcess)
                {
                    var gameTime = gameTimes.FirstOrDefault(gt => gt.GameId == game.Id);

                    var mainStoryOnly = gameTime?.Hastily != null ? ConvertSecondsToHoursForDisplay(gameTime.Hastily.Value, 1) : (decimal?)null;
                    var mainStoryPlusSome = gameTime?.Normally != null ? ConvertSecondsToHoursForDisplay(gameTime.Normally!.Value, 1) : (decimal?)null;
                    var completionist = gameTime?.Completely != null ? ConvertSecondsToHoursForDisplay(gameTime.Completely.Value, 1) : (decimal?)null;

                    var messageForField =
                        (mainStoryOnly != null
                            ? $"Mainline Only: {FormatHoursForDisplay(mainStoryOnly.Value)}\n"
                            : "")
                        + (mainStoryPlusSome != null ? $"With Some Side Stuff: {FormatHoursForDisplay(mainStoryPlusSome.Value)}\n" : "")
                        + (completionist != null
                            ? $"Completionist: {FormatHoursForDisplay(completionist.Value)}\n"
                            : "")
                        + $"[More Info on IGDB]({game.Url})"
                        + $"\n[Search HLTB instead]({hltbSearchUrl})";

                    if (mainStoryPlusSome == null && mainStoryOnly == null && completionist == null)
                    {
                        messageForField =
                            $"_It looks like this game might not have any information (yet?)_\n{messageForField}";
                    }

                    embedFieldBuilders.Add(new EmbedFieldBuilder
                    {
                        Name = game.Name,
                        Value = messageForField,
                        IsInline = false
                    });
                }

                var searchLinkTitle = embedFieldBuilders.Count > 0
                    ? "Not what you were looking for?"
                    : "I didn't find anything, but...";
                embedFieldBuilders.Add(new EmbedFieldBuilder
                {
                    Name = searchLinkTitle,
                    Value = $"[Click here for more results]({searchUrl})",
                    IsInline = false
                });

                return discordFormatter.BuildRegularEmbedWithUserFooter("Game Times",
                    "",
                    message.Author,
                    embedFieldBuilders,
                    searchUrl);

            }
            catch (Exception ex)
            {
                logger.Log(LogLevel.Error, "Error in Game Times Command - {0}", ex.Message);
                return discordFormatter.BuildErrorEmbed("Game Times",
                    $"Hmm, I had an issue, but here's a link to try yourself: {searchUrl}");
            }
        }

        logger.Log(LogLevel.Error, $"Error in HowLongToBeatCommand: CanHandle passed, but regular expression was not a match. Input: {message.Content}");
        return discordFormatter.BuildErrorEmbedWithUserFooter("Error Finding Game",
            "Sorry, I couldn't make sense of that for some reason. This shouldn't happen, so try again or let the developer know there's an issue!",
            message.Author);
    }

    private Embed BuildErrorEmbed(SocketMessage message, string searchUrl, string hltbSearchUrl)
    {
        var embedFieldBuilder = new List<EmbedFieldBuilder>
        {
            new()
            {
                Name = "Want to search on the website instead?",
                Value = $"[Click here to try a manual search]({searchUrl})" +
                        $"\n[Search HLTB instead]({hltbSearchUrl})",
                IsInline = false
            }
        };

        return discordFormatter.BuildErrorEmbedWithUserFooter("No Game Times Found",
            "Could not find any game times for that game. Try again, or there could be an issue.",
            message.Author,
            embedFieldBuilder,
            searchUrl);
    }

    private static string FormatHoursForDisplay(decimal mainStoryHours)
    {
        return mainStoryHours == 0 ? "-" : $"{mainStoryHours} hours";
    }

    private static decimal ConvertSecondsToHoursForDisplay(decimal seconds, int decimalPlaces)
    {
        return Math.Round(ConvertSecondsToHours(seconds), decimalPlaces);
    }

    private static decimal ConvertSecondsToHours(decimal seconds)
    {
        return seconds / 60m / 60m;
    }
}