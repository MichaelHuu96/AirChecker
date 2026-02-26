using AirChecker.Functions.Models;
using Microsoft.Data.Sqlite;

namespace AirChecker.Functions.Data;

public sealed class ReadingRepository
{
    private readonly string _dbPath;

    public ReadingRepository()
    {
        var configuredPath = Environment.GetEnvironmentVariable("AIRCHECKER_DB_PATH");
        _dbPath = string.IsNullOrWhiteSpace(configuredPath) ? "airchecker.db" : configuredPath;

        Initialize();
    }

    private void Initialize()
    {
        using var conn = CreateConnection();
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS readings (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                device_id TEXT NOT NULL,
                co2_ppm INTEGER NOT NULL,
                temperature_c REAL NOT NULL,
                humidity_rh REAL NOT NULL,
                timestamp TEXT NOT NULL,
                created_at TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }

    public async Task<long> InsertAsync(ReadingIn reading)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO readings (device_id, co2_ppm, temperature_c, humidity_rh, timestamp, created_at)
            VALUES ($device_id, $co2_ppm, $temperature_c, $humidity_rh, $timestamp, $created_at);
            SELECT last_insert_rowid();
            """;

        var tsUtc = reading.Timestamp.ToUniversalTime().ToString("O");
        var createdAtUtc = DateTimeOffset.UtcNow.ToString("O");

        cmd.Parameters.AddWithValue("$device_id", reading.DeviceId);
        cmd.Parameters.AddWithValue("$co2_ppm", reading.Co2Ppm);
        cmd.Parameters.AddWithValue("$temperature_c", reading.TemperatureC);
        cmd.Parameters.AddWithValue("$humidity_rh", reading.HumidityRh);
        cmd.Parameters.AddWithValue("$timestamp", tsUtc);
        cmd.Parameters.AddWithValue("$created_at", createdAtUtc);

        var raw = await cmd.ExecuteScalarAsync();
        return Convert.ToInt64(raw);
    }

    public async Task<ReadingRecord?> GetLatestAsync(string deviceId)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, device_id, co2_ppm, temperature_c, humidity_rh, timestamp, created_at
            FROM readings
            WHERE device_id = $device_id
            ORDER BY id DESC
            LIMIT 1;
            """;
        cmd.Parameters.AddWithValue("$device_id", deviceId);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new ReadingRecord
        {
            Id = reader.GetInt64(0),
            DeviceId = reader.GetString(1),
            Co2Ppm = reader.GetInt32(2),
            TemperatureC = reader.GetDouble(3),
            HumidityRh = reader.GetDouble(4),
            Timestamp = reader.GetString(5),
            CreatedAt = reader.GetString(6)
        };
    }

    public async Task<IReadOnlyList<ReadingRecord>> GetReadingsAsync(string deviceId, int limit)
    {
        await using var conn = CreateConnection();
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, device_id, co2_ppm, temperature_c, humidity_rh, timestamp, created_at
            FROM readings
            WHERE device_id = $device_id
            ORDER BY id DESC
            LIMIT $limit;
            """;
        cmd.Parameters.AddWithValue("$device_id", deviceId);
        cmd.Parameters.AddWithValue("$limit", limit);

        var items = new List<ReadingRecord>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new ReadingRecord
            {
                Id = reader.GetInt64(0),
                DeviceId = reader.GetString(1),
                Co2Ppm = reader.GetInt32(2),
                TemperatureC = reader.GetDouble(3),
                HumidityRh = reader.GetDouble(4),
                Timestamp = reader.GetString(5),
                CreatedAt = reader.GetString(6)
            });
        }

        return items;
    }

    private SqliteConnection CreateConnection()
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = _dbPath
        };
        return new SqliteConnection(builder.ConnectionString);
    }
}
