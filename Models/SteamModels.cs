namespace SteamTracker.Models
{
    // 플레이어 정보
    public class PlayerModel
    {
        public string SteamId { get; set; } = string.Empty;
        public string PersonaName { get; set; } = string.Empty;
        public string AvatarUrl { get; set; } = string.Empty;
        public string ProfileUrl { get; set; } = string.Empty;
        public int VisibilityState { get; set; }
        public bool IsPublic => VisibilityState == 3;
    }

    // 게임 정보
    public class GameModel
    {
        public int AppId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int PlaytimeForever { get; set; }
        public int PlaytimeTwoWeeks { get; set; }
        public string IconUrl => $"https://media.steampowered.com/steamcommunity/public/images/apps/{AppId}/{ImgIconUrl}.jpg";
        public string ImgIconUrl { get; set; } = string.Empty;
        public List<string> Genres { get; set; } = new();

        public string PlaytimeForeverText =>
            PlaytimeForever < 60
            ? $"{PlaytimeForever}분"
            : $"{PlaytimeForever / 60}시간 {PlaytimeForever % 60}분";

        public string PlaytimeTwoWeeksText =>
            PlaytimeTwoWeeks == 0 ? "최근 없음"
            : PlaytimeTwoWeeks < 60 ? $"{PlaytimeTwoWeeks}분"
            : $"{PlaytimeTwoWeeks / 60}시간 {PlaytimeTwoWeeks % 60}분";
    }

    // 위시리스트 게임
    public class WishlistModel
    {
        public int AppId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string HeaderImage { get; set; } = string.Empty;
        public string DiscountText { get; set; } = string.Empty;
        public int DiscountPercent { get; set; }
        public string FinalPrice { get; set; } = string.Empty;
        public bool IsOnSale => DiscountPercent > 0;
        public string PriceText => IsOnSale
            ? $"💰 {DiscountPercent}% 할인 → {FinalPrice}"
            : FinalPrice;
    }

    // 장르별 통계
    public class GenreStatModel
    {
        public string Genre { get; set; } = string.Empty;
        public int TotalPlaytime { get; set; }
        public int GameCount { get; set; }
        public string PlaytimeText =>
            TotalPlaytime < 60
            ? $"{TotalPlaytime}분"
            : $"{TotalPlaytime / 60}시간";
    }

    // 게임 추천
    public class RecommendModel
    {
        public int AppId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string HeaderImage { get; set; } = string.Empty;
        public string Genre { get; set; } = string.Empty;
        public double ReviewScore { get; set; }
        public string StoreUrl => $"https://store.steampowered.com/app/{AppId}";
        public string ReviewText => $"⭐ {ReviewScore:F1}";
    }

    // DB 스냅샷
    public class SnapshotModel
    {
        public int Id { get; set; }
        public string SteamId { get; set; } = string.Empty;
        public int AppId { get; set; }
        public string GameName { get; set; } = string.Empty;
        public int Playtime { get; set; }
        public DateTime SnapshotDate { get; set; }
    }
}