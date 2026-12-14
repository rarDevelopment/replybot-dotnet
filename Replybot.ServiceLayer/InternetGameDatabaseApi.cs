using IGDB;
using IGDB.Models;

namespace Replybot.ServiceLayer;

public class InternetGameDatabaseApi(IGDBClient igdbClient)
{
    public async Task<IReadOnlyList<Game>> SearchGames(string searchTerm)
    {
        // version_parent = null: skip editions/versions of another game
        // game_type (game_types endpoint): 0 = Main Game, 1 = DLC/Add-on, 2 = Expansion, 3 = Bundle,
        //   4 = Standalone Expansion, 8 = Remake, 9 = Remaster, 10 = Expanded Game
        // game_status (game_statuses endpoint): exclude 6 = Cancelled, 7 = Rumored; most released games have no status set
        // keywords: exclude 2004 = "unofficial", 24124 = "fangame"
        var queryFields = $"fields id,name,cover,release_dates.*,release_dates.status.*,platforms.*,status,url,websites,release_dates.release_region.*; search \"{searchTerm}\"; where version_parent = null & game_type = (0,1,2,3,4,8,9,10) & (game_status = null | game_status != (6,7)) & keywords != (2004,24124);";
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
 