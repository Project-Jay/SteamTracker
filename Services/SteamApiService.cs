using System.Net.Http;
using System.Text.Json;
using SteamTracker.Helpers;
using SteamTracker.Models;

namespace SteamTracker.Services
{
    public class SteamApiService
    {
        private readonly HttpClient _httpClient;

        public SteamApiService()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(15);
        }

        // Steam ID로 플레이어 정보 조회
        public async Task<PlayerModel?> GetPlayerAsync(string steamId)
        {
            try
            {
                var url = $"{Constants.SteamApiBase}/ISteamUser/GetPlayerSummaries/v2/?key={Constants.SteamApiKey}&steamids={steamId}";
                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode) return null;

                var json = await response.Content.ReadAsStringAsync();
                var doc = JsonDocument.Parse(json);
                var players = doc.RootElement
                    .GetProperty("response")
                    .GetProperty("players");

                if (players.GetArrayLength() == 0) return null;

                var p = players[0];
                return new PlayerModel
                {
                    SteamId = p.GetProperty("steamid").GetString() ?? "",
                    PersonaName = p.GetProperty("personaname").GetString() ?? "",
                    AvatarUrl = p.GetProperty("avatarfull").GetString() ?? "",
                    ProfileUrl = p.GetProperty("profileurl").GetString() ?? "",
                    VisibilityState = p.GetProperty("communityvisibilitystate").GetInt32()
                };
            }
            catch { return null; }
        }

        // 커스텀 URL → SteamID 변환
        public async Task<string?> ResolveVanityUrlAsync(string vanityUrl)
        {
            try
            {
                var url = $"{Constants.SteamApiBase}/ISteamUser/ResolveVanityURL/v1/?key={Constants.SteamApiKey}&vanityurl={vanityUrl}";
                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode) return null;

                var json = await response.Content.ReadAsStringAsync();
                var doc = JsonDocument.Parse(json);
                var result = doc.RootElement.GetProperty("response");

                if (result.GetProperty("success").GetInt32() != 1) return null;
                return result.GetProperty("steamid").GetString();
            }
            catch { return null; }
        }

        // 게임 라이브러리 조회
        public async Task<List<GameModel>> GetGamesAsync(string steamId)
        {
            try
            {
                var url = $"{Constants.SteamApiBase}/IPlayerService/GetOwnedGames/v1/?key={Constants.SteamApiKey}&steamid={steamId}&include_appinfo=true&include_played_free_games=true";
                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode) return new();

                var json = await response.Content.ReadAsStringAsync();
                var doc = JsonDocument.Parse(json);

                if (!doc.RootElement.GetProperty("response").TryGetProperty("games", out var games))
                    return new();

                var result = new List<GameModel>();
                foreach (var g in games.EnumerateArray())
                {
                    result.Add(new GameModel
                    {
                        AppId = g.GetProperty("appid").GetInt32(),
                        Name = g.TryGetProperty("name", out var name) ? name.GetString() ?? "" : "",
                        PlaytimeForever = g.TryGetProperty("playtime_forever", out var pt) ? pt.GetInt32() : 0,
                        PlaytimeTwoWeeks = g.TryGetProperty("playtime_2weeks", out var pt2) ? pt2.GetInt32() : 0,
                        ImgIconUrl = g.TryGetProperty("img_icon_url", out var icon) ? icon.GetString() ?? "" : ""
                    });
                }

                return result.OrderByDescending(g => g.PlaytimeForever).ToList();
            }
            catch { return new(); }
        }

        // 게임 장르 조회
        public async Task<List<string>> GetGameGenresAsync(int appId)
        {
            try
            {
                var url = $"{Constants.SteamStoreBase}/appdetails?appids={appId}&filters=genres&l=korean";
                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode) return new();

                var json = await response.Content.ReadAsStringAsync();
                var doc = JsonDocument.Parse(json);
                var appData = doc.RootElement.GetProperty(appId.ToString());

                if (!appData.GetProperty("success").GetBoolean()) return new();

                var genres = appData.GetProperty("data").GetProperty("genres");
                return genres.EnumerateArray()
                    .Select(g => g.GetProperty("description").GetString() ?? "")
                    .ToList();
            }
            catch { return new(); }
        }

        // 위시리스트 조회
        public async Task<List<WishlistModel>> GetWishlistAsync(string steamId)
        {
            try
            {
                var url = $"{Constants.SteamStoreBase}/wishlist/profiles/{steamId}/wishlistsortedpages/?p=0";
                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode) return new();

                var json = await response.Content.ReadAsStringAsync();
                var doc = JsonDocument.Parse(json);

                if (!doc.RootElement.TryGetProperty("items", out var items)) return new();

                var result = new List<WishlistModel>();
                foreach (var item in items.EnumerateObject())
                {
                    var appId = int.Parse(item.Name);
                    var data = item.Value;

                    var wishlist = new WishlistModel
                    {
                        AppId = appId,
                        Name = data.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "",
                        HeaderImage = data.TryGetProperty("capsule", out var cap) ? cap.GetString() ?? "" : ""
                    };

                    if (data.TryGetProperty("subs", out var subs) && subs.GetArrayLength() > 0)
                    {
                        var sub = subs[0];
                        wishlist.DiscountPercent = sub.TryGetProperty("discount_pct", out var disc) ? disc.GetInt32() : 0;
                        var price = sub.TryGetProperty("price", out var p) ? p.GetInt32() : 0;
                        wishlist.FinalPrice = price == 0 ? "무료" : $"{price / 100:N0}원";
                    }

                    result.Add(wishlist);
                }

                return result;
            }
            catch { return new(); }
        }

        // 장르 기반 인기 게임 추천
        public async Task<List<RecommendModel>> GetRecommendationsAsync(List<string> topGenres)
        {
            // 한국어 → 영어 장르 변환
            var genreMap = new Dictionary<string, string>
    {
        { "액션", "Action" },
        { "인디", "Indie" },
        { "어드벤처", "Adventure" },
        { "RPG", "RPG" },
        { "전략", "Strategy" },
        { "시뮬레이션", "Simulation" },
        { "캐주얼", "Casual" },
        { "스포츠", "Sports" },
        { "레이싱", "Racing" },
        { "공포", "Horror" },
        { "퍼즐", "Puzzle" },
        { "격투", "Fighting" }
    };

            try
            {
                var result = new List<RecommendModel>();

                foreach (var genre in topGenres.Take(2))
                {
                    // 한국어면 영어로 변환, 없으면 그대로
                    var englishGenre = genreMap.GetValueOrDefault(genre, genre);

                    var url = $"https://steamspy.com/api.php?request=genre&genre={Uri.EscapeDataString(englishGenre)}";
                    System.Diagnostics.Debug.WriteLine($"=== 요청 URL: {url} ===");

                    var response = await _httpClient.GetAsync(url);
                    if (!response.IsSuccessStatusCode) continue;

                    var json = await response.Content.ReadAsStringAsync();
                    System.Diagnostics.Debug.WriteLine($"=== JSON 앞부분: {json.Substring(0, Math.Min(200, json.Length))} ===");

                    var doc = JsonDocument.Parse(json);

                    var games = doc.RootElement.EnumerateObject()
                        .Take(5)
                        .Select(g => new RecommendModel
                        {
                            AppId = int.Parse(g.Name),
                            Name = g.Value.TryGetProperty("name", out var name) ? name.GetString() ?? "" : "",
                            Genre = genre,
                            ReviewScore = g.Value.TryGetProperty("score_rank", out var score)
                                ? (double.TryParse(score.GetString(), out var s) ? s : 0)
                                : 0,
                            HeaderImage = $"https://cdn.cloudflare.steamstatic.com/steam/apps/{g.Name}/header.jpg"
                        });

                    result.AddRange(games);
                }

                return result
                    .OrderByDescending(r => r.ReviewScore)
                    .Take(10)
                    .ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"추천 오류: {ex.Message}");
                return new();
            }
        }
    }
}