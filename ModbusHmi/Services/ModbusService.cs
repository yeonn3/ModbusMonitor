using System.Net;
using FluentModbus;
using ModbusHmi.Models;

namespace ModbusHmi.Services;

public enum PlcConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting
}

public sealed class ModbusService : IAsyncDisposable
{
    private readonly SemaphoreSlim _ioLock = new(1, 1);
    private ModbusTcpClient? _client;
    private CancellationTokenSource? _pollingCts;
    private Task? _pollingTask;

    private string _host = "127.0.0.1";
    private int _port = 5020;
    private byte _unitId = 1;
    private int _pollIntervalMs = 500;
    private int _reconnectIntervalMs = 3000;

    public PlcConnectionState State { get; private set; } = PlcConnectionState.Disconnected;
    public bool IsConnected => State == PlcConnectionState.Connected && (_client?.IsConnected ?? false);
    public bool IsRunning => _pollingTask is { IsCompleted: false };

    public event Action<PlcConnectionState, string>? ConnectionStateChanged;
    public event Action<PlcTelemetry>? TelemetryReceived;
    public event Action<string>? ErrorOccurred;

    public void Start(string host, int port, byte unitId = 1, int pollIntervalMs = 500, int reconnectIntervalMs = 3000)
    {
        if (IsRunning)
            return;

        _host = host.Trim();
        _port = port;
        _unitId = unitId;
        _pollIntervalMs = Math.Max(100, pollIntervalMs);
        _reconnectIntervalMs = Math.Max(500, reconnectIntervalMs);

        _pollingCts = new CancellationTokenSource();
        var token = _pollingCts.Token;
        _pollingTask = Task.Run(() => PollingLoopAsync(token), token);
    }

    public async Task StopAsync()
    {
        if (_pollingCts is not null)
        {
            await _pollingCts.CancelAsync();
        }

        if (_pollingTask is not null)
        {
            try
            {
                await _pollingTask;
            }
            catch (OperationCanceledException)
            {
                // Expected on shutdown
            }
            catch
            {
                // Ignore loop exit exceptions
            }
        }

        await DisconnectClientAsync();

        _pollingCts?.Dispose();
        _pollingCts = null;
        _pollingTask = null;

        SetState(PlcConnectionState.Disconnected, "Disconnected");
    }

    public async Task<bool> WriteControlCoilsAsync(bool cmdRun, bool cmdEstop, CancellationToken cancellationToken = default)
    {
        await _ioLock.WaitAsync(cancellationToken);
        try
        {
            if (_client is null || !_client.IsConnected)
            {
                ErrorOccurred?.Invoke("PLC is not connected.");
                return false;
            }

            // Coil 0 = CMD_RUN, Coil 1 = CMD_ESTOP
            await _client.WriteSingleCoilAsync(_unitId, 0, cmdRun, cancellationToken);
            await _client.WriteSingleCoilAsync(_unitId, 1, cmdEstop, cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke($"Failed to write coils: {ex.Message}");
            await DisconnectClientUnsafeAsync();
            SetState(PlcConnectionState.Reconnecting, "Connection lost, reconnecting...");
            return false;
        }
        finally
        {
            _ioLock.Release();
        }
    }

    private async Task PollingLoopAsync(CancellationToken ct)
    {
        bool firstAttempt = true;

        while (!ct.IsCancellationRequested)
        {
            // Ensure connected
            if (_client is null || !_client.IsConnected)
            {
                SetState(
                    firstAttempt ? PlcConnectionState.Connecting : PlcConnectionState.Reconnecting,
                    firstAttempt ? $"Connecting to {_host}:{_port}..." : $"Reconnecting in {_reconnectIntervalMs / 1000}s...");

                bool connected = await TryConnectAsync(ct);
                firstAttempt = false;

                if (!connected)
                {
                    SetState(PlcConnectionState.Reconnecting, $"Reconnecting to {_host}:{_port}...");
                    try
                    {
                        await Task.Delay(_reconnectIntervalMs, ct);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    continue;
                }

                SetState(PlcConnectionState.Connected, $"Connected ({_host}:{_port})");
            }

            // Poll Holding Registers 0-4
            try
            {
                var telemetry = await ReadTelemetryAsync(ct);
                if (telemetry is not null)
                {
                    TelemetryReceived?.Invoke(telemetry);
                }

                await Task.Delay(_pollIntervalMs, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"PLC polling error: {ex.Message}");
                await DisconnectClientAsync();
                SetState(PlcConnectionState.Reconnecting, $"Connection lost. Retrying in {_reconnectIntervalMs / 1000}s...");

                try
                {
                    await Task.Delay(_reconnectIntervalMs, ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private async Task<bool> TryConnectAsync(CancellationToken ct)
    {
        await _ioLock.WaitAsync(ct);
        try
        {
            await DisconnectClientUnsafeAsync();

            if (!IPAddress.TryParse(_host, out var ipAddress))
            {
                var addresses = await Dns.GetHostAddressesAsync(_host, ct);
                ipAddress = addresses.FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    ?? addresses.FirstOrDefault()
                    ?? throw new InvalidOperationException($"Cannot resolve host '{_host}'.");
            }

            var endpoint = new IPEndPoint(ipAddress, _port);
            var client = new ModbusTcpClient
            {
                ReadTimeout = 2000,
                WriteTimeout = 2000
            };

            // Connect synchronously inside background polling thread so UI never blocks
            client.Connect(endpoint, ModbusEndianness.LittleEndian);
            _client = client;
            return _client.IsConnected;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke($"Connect failed: {ex.Message}");
            await DisconnectClientUnsafeAsync();
            return false;
        }
        finally
        {
            _ioLock.Release();
        }
    }

    private async Task<PlcTelemetry?> ReadTelemetryAsync(CancellationToken ct)
    {
        await _ioLock.WaitAsync(ct);
        try
        {
            if (_client is null || !_client.IsConnected)
                return null;

            // Holding Registers 0..4:
            // [0] MACHINE_STATE, [1] TEMP x10, [2] RPM, [3] PART_COUNT, [4] ALARM_CODE
            Memory<short> data = await _client.ReadHoldingRegistersAsync<short>(_unitId, 0, 5, ct);
            ReadOnlySpan<short> registers = data.Span;

            if (registers.Length < 5)
                return null;

            int rawState = registers[0];
            double temperature = registers[1] / 10.0;
            int rpm = Math.Max(0, (int)registers[2]);
            int partCount = Math.Max(0, (int)registers[3]);
            int alarmCode = Math.Max(0, (int)registers[4]);

            var state = Enum.IsDefined(typeof(MachineState), rawState)
                ? (MachineState)rawState
                : MachineState.Idle;

            return new PlcTelemetry(
                DateTime.Now,
                state,
                temperature,
                rpm,
                partCount,
                alarmCode);
        }
        finally
        {
            _ioLock.Release();
        }
    }

    private async Task DisconnectClientAsync()
    {
        await _ioLock.WaitAsync();
        try
        {
            await DisconnectClientUnsafeAsync();
        }
        finally
        {
            _ioLock.Release();
        }
    }

    private Task DisconnectClientUnsafeAsync()
    {
        if (_client is not null)
        {
            try
            {
                if (_client.IsConnected)
                    _client.Disconnect();
            }
            catch
            {
                // Ignore disconnect errors
            }

            try
            {
                _client.Dispose();
            }
            catch
            {
                // Ignore dispose errors
            }

            _client = null;
        }

        return Task.CompletedTask;
    }

    private void SetState(PlcConnectionState newState, string message)
    {
        State = newState;
        ConnectionStateChanged?.Invoke(newState, message);
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        _ioLock.Dispose();
    }
}
