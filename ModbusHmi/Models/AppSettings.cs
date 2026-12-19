using System.Text.Json;

namespace ModbusHmi.Models;

public sealed class AppSettings
{
    public ModbusSettings Modbus { get; set; } = new();
    public MySqlSettings MySql { get; set; } = new();

    public static AppSettings Load(string? filePath = null)
    {
        var path = filePath ?? Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
        {
            return new AppSettings();
        }

        try
        {
            var json = File.ReadAllText(path);
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
            return JsonSerializer.Deserialize<AppSettings>(json, options) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }
}

public sealed class ModbusSettings
{
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 5020;
    public byte UnitId { get; set; } = 1;
    public int PollIntervalMs { get; set; } = 500;
    public int ReconnectIntervalMs { get; set; } = 3000;
}

public sealed class MySqlSettings
{
    public string Host { get; set; } = "127.0.0.1";
    public uint Port { get; set; } = 3306;
    public string Database { get; set; } = "modbus_hmi_db";
    public string User { get; set; } = "root";
    public string Password { get; set; } = string.Empty;
}
