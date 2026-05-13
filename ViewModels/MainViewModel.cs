using SteamTracker.Models;
using SteamTracker.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace SteamTracker.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly SteamApiService _steamService;
        private readonly DatabaseService _dbService;

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public MainViewModel()
        {
            _steamService = new SteamApiService();
            _dbService = new DatabaseService();
            Games = new ObservableCollection<GameModel>();
            FilteredGames = new ObservableCollection<GameModel>();
            Wishlist = new ObservableCollection<WishlistModel>();
            Recommendations = new ObservableCollection<RecommendModel>();
            GenreStats = new ObservableCollection<GenreStatModel>();
            Genres = new ObservableCollection<string> { "전체" };
            SearchCommand = new RelayCommand(async () => await SearchAsync());
            SaveSnapshotCommand = new RelayCommand(async () => await SaveSnapshotAsync());
            ExportExcelCommand = new RelayCommand(ExportExcel);
            _ = _dbService.InitAsync();
        }

        public ObservableCollection<GameModel> Games { get; }
        public ObservableCollection<GameModel> FilteredGames { get; }
        public ObservableCollection<WishlistModel> Wishlist { get; }
        public ObservableCollection<RecommendModel> Recommendations { get; }
        public ObservableCollection<GenreStatModel> GenreStats { get; }
        public ObservableCollection<string> Genres { get; }

        public ICommand SearchCommand { get; }
        public ICommand SaveSnapshotCommand { get; }
        public ICommand ExportExcelCommand { get; }

        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(); }
        }

        private PlayerModel? _player;
        public PlayerModel? Player
        {
            get => _player;
            set { _player = value; OnPropertyChanged(); }
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        private string _statusMessage = string.Empty;
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        private string _selectedGenre = "전체";
        public string SelectedGenre
        {
            get => _selectedGenre;
            set { _selectedGenre = value; OnPropertyChanged(); ApplyFilter(value); }
        }

        private string _lastSnapshotDate = string.Empty;
        public string LastSnapshotDate
        {
            get => _lastSnapshotDate;
            set { _lastSnapshotDate = value; OnPropertyChanged(); }
        }

        private int _totalGames;
        public int TotalGames
        {
            get => _totalGames;
            set { _totalGames = value; OnPropertyChanged(); }
        }

        private int _totalPlaytimeHours;
        public int TotalPlaytimeHours
        {
            get => _totalPlaytimeHours;
            set { _totalPlaytimeHours = value; OnPropertyChanged(); }
        }

        private int _selectedTabIndex;
        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set { _selectedTabIndex = value; OnPropertyChanged(); }
        }

        private List<GameModel> _top10Games = new();
        public List<GameModel> Top10Games
        {
            get => _top10Games;
            set { _top10Games = value; OnPropertyChanged(); }
        }

        private async Task SearchAsync()
        {
            if (string.IsNullOrWhiteSpace(SearchText)) return;

            IsLoading = true;
            StatusMessage = "검색 중...";
            Games.Clear();
            FilteredGames.Clear();
            Wishlist.Clear();
            Recommendations.Clear();
            GenreStats.Clear();
            Genres.Clear();
            Genres.Add("전체");

            try
            {
                var steamId = SearchText.Trim();
                if (!steamId.All(char.IsDigit))
                {
                    StatusMessage = "커스텀 URL 변환 중...";
                    steamId = await _steamService.ResolveVanityUrlAsync(steamId) ?? steamId;
                }

                StatusMessage = "플레이어 정보 조회 중...";
                Player = await _steamService.GetPlayerAsync(steamId);

                if (Player == null)
                {
                    StatusMessage = "❌ 플레이어를 찾을 수 없습니다.";
                    return;
                }

                if (!Player.IsPublic)
                {
                    StatusMessage = "❌ 비공개 프로필입니다.";
                    return;
                }

                StatusMessage = "게임 라이브러리 조회 중...";
                var games = await _steamService.GetGamesAsync(steamId);

                TotalGames = games.Count;
                TotalPlaytimeHours = games.Sum(g => g.PlaytimeForever) / 60;
                Top10Games = games.Take(10).ToList();

                foreach (var game in games)
                    Games.Add(game);

                ApplyFilter("전체");

                StatusMessage = "장르 분석 중...";
                await AnalyzeGenresAsync(games.Take(20).ToList());

                StatusMessage = "위시리스트 조회 중...";
                var wishlist = await _steamService.GetWishlistAsync(steamId);
                foreach (var w in wishlist)
                    Wishlist.Add(w);

                StatusMessage = "추천 게임 로딩 중...";
                var topGenres = GenreStats.Take(2).Select(g => g.Genre).ToList();
                if (topGenres.Any())
                {
                    var ownedAppIds = games.Select(g => g.AppId).ToHashSet();
                    var recs = await _steamService.GetRecommendationsAsync(topGenres);

                    // 보유 게임 제외
                    var filtered = recs.Where(r => !ownedAppIds.Contains(r.AppId)).ToList();
                    foreach (var r in filtered)
                        Recommendations.Add(r);
                }

                await _dbService.SaveSnapshotAsync(steamId, games);
                var lastDate = await _dbService.GetLastSnapshotDateAsync(steamId);
                LastSnapshotDate = lastDate.HasValue
                    ? $"마지막 저장: {lastDate.Value:yyyy-MM-dd HH:mm}"
                    : string.Empty;

                StatusMessage = $"✅ 완료! 총 {TotalGames}개 게임 · {TotalPlaytimeHours}시간 플레이";
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ 오류: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task SaveSnapshotAsync()
        {
            if (Player == null) return;
            await _dbService.SaveSnapshotAsync(Player.SteamId, Games.ToList());
            StatusMessage = $"✅ 스냅샷 저장 완료 ({DateTime.Now:HH:mm})";
        }

        private void ExportExcel()
        {
            if (!Games.Any()) return;
            try
            {
                using var wb = new ClosedXML.Excel.XLWorkbook();
                var ws = wb.Worksheets.Add("Steam 라이브러리");

                ws.Cell(1, 1).Value = "게임 이름";
                ws.Cell(1, 2).Value = "총 플레이타임";
                ws.Cell(1, 3).Value = "최근 2주";
                ws.Cell(1, 4).Value = "AppID";

                for (int i = 0; i < Games.Count; i++)
                {
                    var g = Games[i];
                    ws.Cell(i + 2, 1).Value = g.Name;
                    ws.Cell(i + 2, 2).Value = g.PlaytimeForeverText;
                    ws.Cell(i + 2, 3).Value = g.PlaytimeTwoWeeksText;
                    ws.Cell(i + 2, 4).Value = g.AppId;
                }

                var headerRange = ws.Range(1, 1, 1, 4);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.SteelBlue;
                headerRange.Style.Font.FontColor = ClosedXML.Excel.XLColor.White;
                ws.Columns().AdjustToContents();

                var path = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    $"Steam_Library_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");

                wb.SaveAs(path);
                StatusMessage = $"✅ Excel 저장 완료: {path}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"❌ Excel 오류: {ex.Message}";
            }
        }

        private void ApplyFilter(string genre)
        {
            FilteredGames.Clear();
            var filtered = genre == "전체"
                ? Games.ToList()
                : Games.Where(g => g.Genres.Contains(genre)).ToList();
            foreach (var g in filtered)
                FilteredGames.Add(g);
        }

        private async Task AnalyzeGenresAsync(List<GameModel> games)
        {
            var genrePlaytime = new Dictionary<string, int>();
            var genreCount = new Dictionary<string, int>();

            foreach (var game in games)
            {
                var genres = await _steamService.GetGameGenresAsync(game.AppId);
                game.Genres = genres;

                foreach (var genre in genres)
                {
                    if (!Genres.Contains(genre)) Genres.Add(genre);
                    genrePlaytime[genre] = genrePlaytime.GetValueOrDefault(genre) + game.PlaytimeForever;
                    genreCount[genre] = genreCount.GetValueOrDefault(genre) + 1;
                }
            }

            var stats = genrePlaytime
                .Select(kv => new GenreStatModel
                {
                    Genre = kv.Key,
                    TotalPlaytime = kv.Value,
                    GameCount = genreCount.GetValueOrDefault(kv.Key)
                })
                .OrderByDescending(s => s.TotalPlaytime)
                .ToList();

            foreach (var s in stats)
                GenreStats.Add(s);
        }
    }

    // RelayCommand 헬퍼
    public class RelayCommand : ICommand
    {
        private readonly Func<Task>? _asyncExecute;
        private readonly Action? _syncExecute;
        private bool _isExecuting;

        public RelayCommand(Func<Task> execute) => _asyncExecute = execute;
        public RelayCommand(Action execute) => _syncExecute = execute;

        public event EventHandler? CanExecuteChanged;
        public bool CanExecute(object? parameter) => !_isExecuting;

        public async void Execute(object? parameter)
        {
            if (_isExecuting) return;
            _isExecuting = true;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
            try
            {
                if (_asyncExecute != null) await _asyncExecute();
                else _syncExecute?.Invoke();
            }
            finally
            {
                _isExecuting = false;
                CanExecuteChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}