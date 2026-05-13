using Microsoft.Data.Sqlite;
using SteamTracker.Models;
using System.IO;

namespace SteamTracker.Services
{
    public class DatabaseService
    {
        private readonly string _dbPath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SteamTracker", "steamtracker.db");

        private string ConnectionString => $"Data Source={_dbPath}";

        public async Task InitAsync()
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_dbPath)!);

            using var conn = new SqliteConnection(ConnectionString);
            await conn.OpenAsync();

            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS GameSnapshots (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SteamId TEXT NOT NULL,
                    AppId INTEGER NOT NULL,
                    GameName TEXT NOT NULL,
                    Playtime INTEGER NOT NULL,
                    SnapshotDate TEXT NOT NULL
                )";
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task SaveSnapshotAsync(string steamId, List<GameModel> games)
        {
            using var conn = new SqliteConnection(ConnectionString);
            await conn.OpenAsync();

            foreach (var game in games.Take(50))
            {
                var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                    INSERT INTO GameSnapshots (SteamId, AppId, GameName, Playtime, SnapshotDate)
                    VALUES ($steamId, $appId, $gameName, $playtime, $date)";
                cmd.Parameters.AddWithValue("$steamId", steamId);
                cmd.Parameters.AddWithValue("$appId", game.AppId);
                cmd.Parameters.AddWithValue("$gameName", game.Name);
                cmd.Parameters.AddWithValue("$playtime", game.PlaytimeForever);
                cmd.Parameters.AddWithValue("$date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                await cmd.ExecuteNonQueryAsync();
            }
        }

        public async Task<List<SnapshotModel>> GetSnapshotsAsync(string steamId)
        {
            using var conn = new SqliteConnection(ConnectionString);
            await conn.OpenAsync();

            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT * FROM GameSnapshots
                WHERE SteamId = $steamId
                ORDER BY SnapshotDate DESC";
            cmd.Parameters.AddWithValue("$steamId", steamId);

            var result = new List<SnapshotModel>();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add(new SnapshotModel
                {
                    Id = reader.GetInt32(0),
                    SteamId = reader.GetString(1),
                    AppId = reader.GetInt32(2),
                    GameName = reader.GetString(3),
                    Playtime = reader.GetInt32(4),
                    SnapshotDate = DateTime.Parse(reader.GetString(5))
                });
            }
            return result;
        }

        public async Task<DateTime?> GetLastSnapshotDateAsync(string steamId)
        {
            using var conn = new SqliteConnection(ConnectionString);
            await conn.OpenAsync();

            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT MAX(SnapshotDate) FROM GameSnapshots
                WHERE SteamId = $steamId";
            cmd.Parameters.AddWithValue("$steamId", steamId);

            var result = await cmd.ExecuteScalarAsync();
            if (result == null || result == DBNull.Value) return null;
            return DateTime.Parse(result.ToString()!);
        }
    }
}