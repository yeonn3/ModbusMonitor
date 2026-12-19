namespace ModbusHmi.Models;

public enum MachineState
{
    Idle = 0,
    Running = 1,
    Alarm = 2,
    EmergencyStop = 3
}

public sealed record PlcTelemetry(
    DateTime Timestamp,
    MachineState State,
    double Temperature,
    int Rpm,
    int PartCount,
    int AlarmCode)
{
    public const double HighTempThreshold = 75.0;

    public bool IsHighTemp => Temperature > HighTempThreshold;

    public bool HasAlarm => AlarmCode > 0 || IsHighTemp;

    public string StateLabel => State switch
    {
        MachineState.Running => "RUNNING",
        MachineState.Alarm => "ALARM",
        MachineState.EmergencyStop => "E-STOP",
        _ => "IDLE"
    };

    public static string GetAlarmMessage(int alarmCode, double temperature) => alarmCode switch
    {
        1 => $"Overtemperature Alarm ({temperature:F1} °C)",
        2 => "Motor Overspeed Alarm",
        3 => "Machine Jam Detected",
        4 => "Emergency Stop Activated (E-STOP)",
        _ when temperature > HighTempThreshold => $"High Temperature Warning ({temperature:F1} °C > {HighTempThreshold:F1} °C)",
        _ => $"Unknown Alarm (Code {alarmCode})"
    };
}
