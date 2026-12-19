namespace ModbusHmi.Models;

public sealed class AlarmEntry
{
    public long? DatabaseId { get; set; }
    public DateTime OccurredAt { get; set; }
    public int AlarmCode { get; set; }
    public string Severity { get; set; } = "CRITICAL";
    public string Message { get; set; } = string.Empty;
    public double Temperature { get; set; }
    public bool Acknowledged { get; set; }
    public DateTime? AcknowledgedAt { get; set; }

    public string TimeText => OccurredAt.ToString("HH:mm:ss");
    public string StatusText => Acknowledged ? "Ack" : "ACTIVE";
}
