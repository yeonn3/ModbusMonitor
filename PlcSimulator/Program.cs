using System.Net;
using FluentModbus;

var ip = IPAddress.Parse("127.0.0.1");
const int port = 5020;
const byte unitId = 1;

var server = new ModbusTcpServer();
server.AddUnit(unitId);
server.Start(new IPEndPoint(ip, port));

Console.WriteLine("=========================================");
Console.WriteLine($"  PLC Simulator running at {ip}:{port}");
Console.WriteLine($"  Unit ID: {unitId}  |  Modbus TCP Server");
Console.WriteLine("=========================================");
Console.WriteLine("Keyboard shortcuts:");
Console.WriteLine("  [S] Toggle START / STOP (Coil 0)");
Console.WriteLine("  [A] Trigger Overtemp Alarm (82.5 C)");
Console.WriteLine("  [J] Trigger Jam Alarm");
Console.WriteLine("  [R] Reset Alarm & E-STOP");
Console.WriteLine("  [Q] Quit (Test HMI Auto-Reconnect)");
Console.WriteLine("=========================================");

var random = new Random();
double temperature = 32.0;
int rpm = 0;
int partCount = 0;
int alarmCode = 0; // 0=OK, 1=Overtemp, 2=Overspeed, 3=Jam, 4=E-STOP
bool manualOvertemp = false;
int tick = 0;

while (true)
{
    // รับคำสั่งคีย์บอร์ดสำหรับจำลองเหตุการณ์
    if (!Console.IsInputRedirected && Console.KeyAvailable)
    {
        var key = Console.ReadKey(intercept: true).Key;
        lock (server.Lock)
        {
            var coils = server.GetCoils(unitId);
            if (key == ConsoleKey.Q) break;
            if (key == ConsoleKey.S)
            {
                bool nextRun = coils.Get(0) == false;
                coils.Set(0, nextRun);
                Console.WriteLine($"\n>> [SIM] Coil 0 (CMD_RUN) = {(nextRun ? 1 : 0)}");
            }
            else if (key == ConsoleKey.A)
            {
                manualOvertemp = true;
                alarmCode = 1;
                temperature = 82.5;
                coils.Set(0, false);
                Console.WriteLine("\n>> [SIM] Triggered OVERTEMP ALARM (82.5 C)");
            }
            else if (key == ConsoleKey.J)
            {
                alarmCode = 3;
                coils.Set(0, false);
                Console.WriteLine("\n>> [SIM] Triggered MACHINE JAM ALARM");
            }
            else if (key == ConsoleKey.R)
            {
                manualOvertemp = false;
                alarmCode = 0;
                temperature = 35.0;
                coils.Set(1, false);
                Console.WriteLine("\n>> [SIM] Reset Alarm & E-STOP");
            }
        }
    }

    // อัปเดตค่า Register ทุก 500 ms
    int machineState;
    bool isRunning;
    bool isEstop;

    lock (server.Lock)
    {
        var coils = server.GetCoils(unitId);
        var registers = server.GetHoldingRegisters(unitId);

        isRunning = coils.Get(0); // Coil 0: CMD_RUN
        isEstop = coils.Get(1);   // Coil 1: CMD_ESTOP

        if (isEstop)
        {
            alarmCode = 4;
            coils.Set(0, false);
            isRunning = false;
            rpm = 0;
            temperature = Math.Max(30.0, temperature - 0.8);
            machineState = 3; // E-STOP
        }
        else if (alarmCode > 0)
        {
            coils.Set(0, false);
            isRunning = false;
            rpm = 0;
            if (!manualOvertemp)
                temperature = Math.Max(30.0, temperature - 0.4);
            machineState = 2; // ALARM
        }
        else if (isRunning)
        {
            rpm = 1480 + random.Next(-25, 26);
            temperature = Math.Min(68.0, temperature + 0.3 + random.NextDouble() * 0.4);
            if (tick % 2 == 0) partCount++; // นับเพิ่มทุก ~1 วินาที
            machineState = 1; // RUNNING
        }
        else
        {
            rpm = 0;
            temperature = Math.Max(30.0, temperature - 0.5);
            machineState = 0; // IDLE
        }

        // เขียนลง Holding Registers 0 - 4
        registers[0] = (short)machineState;              // MACHINE_STATE
        registers[1] = (short)Math.Round(temperature * 10); // TEMP x 10
        registers[2] = (short)rpm;                       // MOTOR_RPM
        registers[3] = (short)(partCount & 0x7FFF);      // PART_COUNTER
        registers[4] = (short)alarmCode;                 // ALARM_CODE
    }

    string stateText = machineState switch
    {
        1 => "RUNNING",
        2 => "ALARM  ",
        3 => "E-STOP ",
        _ => "IDLE   "
    };

    Console.Write($"\rState: {stateText} | Temp: {temperature,5:F1} C | RPM: {rpm,4} | Parts: {partCount,4} | Alarm: {alarmCode}   ");

    tick++;
    await Task.Delay(500);
}

server.Stop();
server.Dispose();
Console.WriteLine("\nPLC Simulator stopped.");
