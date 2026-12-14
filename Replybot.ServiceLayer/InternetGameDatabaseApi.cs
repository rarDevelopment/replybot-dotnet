using IGDB;
using IGDB.Models;

namespace Replybot.ServiceLayer;

public class InternetGameDatabaseApi(IGDBClient igdbClient)
{
    public async Task<IReadOnlyList<Game>> SearchGames(string searchTerm)
    {
        var queryFields = $"fields id,name,cover,release_dates.*,release_dates.status.*,platforms.*,status,url,websites,release_dates.release_region.*; search \"{searchTerm}\"; where version_parent = null & (game_type = 0  | game_type = 8);";
        var games = await igdbClient.QueryAsync<Game>(IGDBClient.Endpoints.Games, query: queryFields);
        return games.ToList();
    }

    public async Task<IReadOnlyList<GameTimeToBeat>> GetGameTimes(IEnumerable<long?> ids)
    {
        ids = ids.Where(id => id != null);
        var idList = string.Join(",", ids);
        var queryFields = $"fields game_id,hastily,normally,completely,count; where game_id = ({idList}); limit 500;";
        var gameTimeToBeats = await igdbClient.QueryAsync<GameTimeToBeat>(IGDBClient.Endpoints.GameTimeToBeats, query: queryFields);
        return gameTimeToBeats.ToList();
    }
}
