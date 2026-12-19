using ModbusHmi.Models;
using MySqlConnector;

namespace ModbusHmi.Services;

public sealed class DatabaseService
{
    private readonly MySqlSettings _settings;
    private readonly string _connectionString;
    private bool _schemaInitialized;
    private bool _hasReportedInitialStatus;

    public bool IsConnected { get; private set; }
    public string LastError { get; private set; } = string.Empty;

    public event Action<bool, string>? ConnectionStatusChanged;
    public event Action<string>? ErrorOccurred;

    public DatabaseService(MySqlSettings settings)
    {
        _settings = settings;

        var builder = new MySqlConnectionStringBuilder
        {
            Server = settings.Host,
            Port = settings.Port,
            Database = settings.Database,
            UserID = settings.User,
            Password = settings.Password,
            SslMode = MySqlSslMode.Preferred,
            AllowPublicKeyRetrieval = true,
            ConnectionTimeout = 3,
            DefaultCommandTimeout = 5
        };

        _connectionString = builder.ConnectionString;
    }

    public async Task<bool> TestAndInitializeAsync(CancellationToken ct = default)
    {
        try
        {
            await EnsureDatabaseExistsAsync(ct);

            await using var conn = new MySqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            if (!_schemaInitialized)
            {
                await EnsureTablesExistAsync(conn, ct);
                _schemaInitialized = true;
            }

            SetStatus(true, $"MySQL Connected ({_settings.Database})");
            return true;
        }
        catch (Exception ex)
        {
            ReportError($"Connect failed: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> InsertTelemetryAsync(PlcTelemetry telemetry, CancellationToken ct = default)
    {
        try
        {
            await using var conn = new MySqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            if (!_schemaInitialized)
            {
                await EnsureTablesExistAsync(conn, ct);
                _schemaInitialized = true;
            }

            const string sql = """
                INSERT INTO telemetry_logs
                    (machine_state, temperature, motor_rpm, part_count, recorded_at)
                VALUES
                    (@machine_state, @temperature, @motor_rpm, @part_count, @recorded_at);
                """;

            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@machine_state", telemetry.StateLabel);
            cmd.Parameters.AddWithValue("@temperature", Math.Round((decimal)telemetry.Temperature, 1));
            cmd.Parameters.AddWithValue("@motor_rpm", telemetry.Rpm);
            cmd.Parameters.AddWithValue("@part_count", telemetry.PartCount);
            cmd.Parameters.AddWithValue("@recorded_at", telemetry.Timestamp);

            await cmd.ExecuteNonQueryAsync(ct);
            SetStatus(true, $"MySQL Connected ({_settings.Database})");
            return true;
        }
        catch (Exception ex)
        {
            ReportError($"INSERT telemetry_logs failed: {ex.Message}");
            return false;
        }
    }

    public async Task<long?> InsertAlarmAsync(AlarmEntry alarm, CancellationToken ct = default)
    {
        try
        {
            await using var conn = new MySqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            if (!_schemaInitialized)
            {
                await EnsureTablesExistAsync(conn, ct);
                _schemaInitialized = true;
            }

            const string sql = """
                INSERT INTO alarm_logs
                    (alarm_code, severity, message, is_acked, acked_at, created_at)
                VALUES
                    (@alarm_code, @severity, @message, @is_acked, @acked_at, @created_at);
                """;

            string safeMessage = alarm.Message.Length > 128
                ? alarm.Message[..128]
                : alarm.Message;
            sbyte safeCode = (sbyte)Math.Clamp(alarm.AlarmCode, 0, 127);
            string severity = alarm.Severity == "WARNING" ? "WARNING" : "CRITICAL";

            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@alarm_code", safeCode);
            cmd.Parameters.AddWithValue("@severity", severity);
            cmd.Parameters.AddWithValue("@message", safeMessage);
            cmd.Parameters.AddWithValue("@is_acked", alarm.Acknowledged ? 1 : 0);
            cmd.Parameters.AddWithValue("@acked_at", alarm.AcknowledgedAt.HasValue ? alarm.AcknowledgedAt.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@created_at", alarm.OccurredAt);

            await cmd.ExecuteNonQueryAsync(ct);
            long insertedId = cmd.LastInsertedId;

            SetStatus(true, $"MySQL Connected ({_settings.Database})");
            return insertedId > 0 ? insertedId : null;
        }
        catch (Exception ex)
        {
            ReportError($"INSERT alarm_logs failed: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> AcknowledgeAlarmAsync(long alarmId, DateTime acknowledgedAt, CancellationToken ct = default)
    {
        try
        {
            await using var conn = new MySqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            const string sql = """
                UPDATE alarm_logs
                SET is_acked = 1, acked_at = @acked_at
                WHERE id = @id;
                """;

            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@acked_at", acknowledgedAt);
            cmd.Parameters.AddWithValue("@id", alarmId);

            await cmd.ExecuteNonQueryAsync(ct);
            SetStatus(true, $"MySQL Connected ({_settings.Database})");
            return true;
        }
        catch (Exception ex)
        {
            ReportError($"UPDATE alarm_logs failed: {ex.Message}");
            return false;
        }
    }

    public async Task<(int TelemetryCount, int AlarmCount, List<AlarmEntry> RecentAlarms)> GetSummaryAndRecentAlarmsAsync(
        int limit = 50,
        CancellationToken ct = default)
    {
        try
        {
            await using var conn = new MySqlConnection(_connectionString);
            await conn.OpenAsync(ct);

            int telemetryCount;
            await using (var cmd = new MySqlCommand("SELECT COUNT(*) FROM telemetry_logs;", conn))
            {
                telemetryCount = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
            }

            int alarmCount;
            await using (var cmd = new MySqlCommand("SELECT COUNT(*) FROM alarm_logs;", conn))
            {
                alarmCount = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
            }

            var alarms = new List<AlarmEntry>();
            const string selectAlarmsSql = """
                SELECT id, alarm_code, severity, message, is_acked, acked_at, created_at
                FROM alarm_logs
                ORDER BY id DESC
                LIMIT @limit;
                """;

            await using (var cmd = new MySqlCommand(selectAlarmsSql, conn))
            {
                cmd.Parameters.AddWithValue("@limit", Math.Max(1, limit));
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    alarms.Add(new AlarmEntry
                    {
                        DatabaseId = reader.GetInt64("id"),
                        AlarmCode = reader.GetSByte("alarm_code"),
                        Severity = reader.GetString("severity"),
                        Message = reader.GetString("message"),
                        Acknowledged = reader.GetBoolean("is_acked"),
                        AcknowledgedAt = reader.IsDBNull(reader.GetOrdinal("acked_at"))
                            ? null
                            : reader.GetDateTime("acked_at"),
                        OccurredAt = reader.GetDateTime("created_at")
                    });
                }
            }

            SetStatus(true, $"MySQL Connected ({_settings.Database})");
            return (telemetryCount, alarmCount, alarms);
        }
        catch (Exception ex)
        {
            ReportError($"SELECT failed: {ex.Message}");
            return (0, 0, []);
        }
    }

    private async Task EnsureDatabaseExistsAsync(CancellationToken ct)
    {
        try
        {
            var serverBuilder = new MySqlConnectionStringBuilder
            {
                Server = _settings.Host,
                Port = _settings.Port,
                UserID = _settings.User,
                Password = _settings.Password,
                SslMode = MySqlSslMode.Preferred,
                AllowPublicKeyRetrieval = true,
                ConnectionTimeout = 3,
                DefaultCommandTimeout = 5
            };

            await using var conn = new MySqlConnection(serverBuilder.ConnectionString);
            await conn.OpenAsync(ct);

            string safeDb = _settings.Database.Replace("`", "``");
            await using var cmd = new MySqlCommand($"CREATE DATABASE IF NOT EXISTS `{safeDb}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;", conn);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch
        {
            // Fall through to direct database connection so real connection error is reported
        }
    }

    private static async Task EnsureTablesExistAsync(MySqlConnection conn, CancellationToken ct)
    {
        const string createTelemetry = """
            CREATE TABLE IF NOT EXISTS telemetry_logs (
                id BIGINT AUTO_INCREMENT PRIMARY KEY,
                machine_state ENUM('IDLE','RUNNING','ALARM','E-STOP') NOT NULL,
                temperature DECIMAL(5,1) NOT NULL,
                motor_rpm INT NOT NULL,
                part_count INT NOT NULL,
                recorded_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                INDEX idx_telemetry_recorded_at (recorded_at)
            );
            """;

        const string createAlarms = """
            CREATE TABLE IF NOT EXISTS alarm_logs (
                id BIGINT AUTO_INCREMENT PRIMARY KEY,
                alarm_code TINYINT NOT NULL,
                severity ENUM('WARNING','CRITICAL') NOT NULL DEFAULT 'CRITICAL',
                message VARCHAR(128) NOT NULL,
                is_acked TINYINT(1) NOT NULL DEFAULT 0,
                acked_at DATETIME NULL,
                created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                INDEX idx_alarm_is_acked (is_acked)
            );
            """;

        await using (var cmd1 = new MySqlCommand(createTelemetry, conn))
        {
            await cmd1.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd2 = new MySqlCommand(createAlarms, conn))
        {
            await cmd2.ExecuteNonQueryAsync(ct);
        }
    }

    private void ReportError(string errorMessage)
    {
        SetStatus(false, errorMessage);
        ErrorOccurred?.Invoke(errorMessage);
    }

    private void SetStatus(bool connected, string message)
    {
        string normalizedError = connected ? string.Empty : message;
        bool changed = !_hasReportedInitialStatus || IsConnected != connected || LastError != normalizedError;
        _hasReportedInitialStatus = true;
        IsConnected = connected;
        LastError = normalizedError;

        if (changed)
        {
            ConnectionStatusChanged?.Invoke(connected, message);
        }
    }
}
