// SQLite 연결 생성, 센서 테이블 초기화, 측정값 저장을 담당합니다.
using Dapper;
using IoTLocalServer.Abstractions;
using IoTLocalServer.Models;
using Microsoft.Data.Sqlite;

namespace IoTLocalServer.Persistence;

public class SensorRepository : ISensorRepository
{
    private readonly string _connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = Path.Combine(AppContext.BaseDirectory, "iot_data.db")
    }.ToString();

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        using var connection = new SqliteConnection(_connectionString);
        const string sql = """
            CREATE TABLE IF NOT EXISTS SensorLogs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SensorId TEXT NOT NULL,
                Temperature REAL,
                Humidity REAL,
                LinkQuality INTEGER,
                RecordedAt TEXT NOT NULL,
                IsSynced INTEGER NOT NULL DEFAULT 0
            );
            """;
        await connection.ExecuteAsync(new CommandDefinition(sql, cancellationToken: cancellationToken));
    }

    public async Task InsertAsync(string sensorId, SensorPayLoad data, CancellationToken cancellationToken = default)
    {
        using var connection = new SqliteConnection(_connectionString);
        const string sql = """
            INSERT INTO SensorLogs (SensorId, Temperature, Humidity, LinkQuality, RecordedAt, IsSynced)
            VALUES (@SensorId, @Temperature, @Humidity, @LinkQuality, @RecordedAt, 0);
            """;
        await connection.ExecuteAsync(new CommandDefinition(sql, new
        {
            SensorId = sensorId,
            data.Temperature,
            data.Humidity,
            data.LinkQuality,
            RecordedAt = DateTime.UtcNow.ToString("O")
        }, cancellationToken: cancellationToken));
    }

    public Task UpdateFriendlyNameAsync(string sensorId, SensorPayLoad data, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
