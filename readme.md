# ModbusMonitor: Modbus TCP Machine Monitoring HMI

A PC-based **industrial machine monitoring and HMI prototype** built with **C# (.NET 10 WinForms)** communicating with a custom **Modbus TCP PLC Simulator** (`FluentModbus`), featuring **asynchronous polling**, **automatic reconnection**, real-time dual-axis **OxyPlot** trend charts, threshold-based **alarm logging**, and **MySQL 8.0** telemetry persistence.

> **Portfolio Highlight:** Demonstrates industrial protocol integration (`Modbus TCP`), standardized PLC Register Mapping, non-blocking async I/O with thread-safe UI updates (`BeginInvoke`), fault-tolerant auto-reconnect, and real-time time-series logging in MySQL.

---

## System Architecture

```mermaid
flowchart LR
    A["PlcSimulator\n(.NET 10 Console App\nModbusTcpServer)"] <-->|"Modbus TCP\n127.0.0.1:5020\nUnit ID 1 (500 ms poll)"| B["ModbusHmi\n(C# .NET 10 WinForms\nModbusTcpClient + OxyPlot)"]
    B <-->|"MySqlConnector\n127.0.0.1:3306"| C[("MySQL 8.0\nmodbus_hmi_db")]
```

* **`PlcSimulator` (PLC Server):** Emulates a factory machine exposing Coils and Holding Registers over `127.0.0.1:5020` (Unit ID `1`). Updates temperature, RPM, and part count every `500 ms` and supports live keyboard fault injection.
* **`ModbusHmi` (Operator HMI Client):** Polls Holding Registers `0–4` asynchronously every `500 ms`, writes Coils `0–1` (`START`/`STOP`/`E-STOP`), plots live dual-axis **Temperature (`°C`)** & **Motor RPM** trends with a `75.0 °C` alarm limit, automatically reconnects every `3s` on disconnects, and logs telemetry/alarms to MySQL.
* **MySQL (`modbus_hmi_db`):** Stores time-series telemetry (`telemetry_logs`) and alarm events with acknowledgement tracking (`alarm_logs`).

---

## Tech Stack

| Layer | Technologies |
| --- | --- |
| **Desktop HMI & PLC Simulator** | C# (`.NET 10`, Windows Forms & Console) |
| **Industrial Protocol** | `FluentModbus` (`ModbusTcpClient` / `ModbusTcpServer`) |
| **Real-Time Visualization** | `OxyPlot.WindowsForms` (Dual-axis live trend, last 60 points) |
| **Database** | MySQL 8.0 (`modbus_hmi_db`), `MySqlConnector`, MySQL Workbench |

---

## Modbus Register Map (`127.0.0.1:5020`, Unit ID `1`)

| Type | Address | Tag Name | Data Format / Meaning |
| --- | --- | --- | --- |
| Coil (R/W) | `0` | `CMD_RUN` | `0 = STOP`, `1 = START` |
| Coil (R/W) | `1` | `CMD_ESTOP` | `1 = Emergency Stop` |
| Holding Register (R) | `0` | `MACHINE_STATE` | `0 = IDLE`, `1 = RUNNING`, `2 = ALARM`, `3 = E-STOP` |
| Holding Register (R) | `1` | `TEMPERATURE` | `INT16` scaled × 10 (e.g., `425` = `42.5 °C`) |
| Holding Register (R) | `2` | `MOTOR_RPM` | `0–3000 RPM` |
| Holding Register (R) | `3` | `PART_COUNTER` | Cumulative production count |
| Holding Register (R) | `4` | `ALARM_CODE` | `0 = OK`, `1 = Overtemp`, `2 = Overspeed`, `3 = Jam`, `4 = E-STOP` |

*(Port `5020` is used instead of default `502` to avoid administrator privilege and firewall conflicts on Windows.)*

---

## Database Schema (`modbus_hmi_db`)

| Table | Purpose | Columns |
| --- | --- | --- |
| `telemetry_logs` | Time-series machine telemetry (`~2s` interval while `RUNNING`) | `id`, `machine_state` (`IDLE`/`RUNNING`/`ALARM`/`E-STOP`), `temperature` (`DECIMAL(5,1)`), `motor_rpm`, `part_count`, `recorded_at` |
| `alarm_logs` | Threshold & PLC fault alarm history | `id`, `alarm_code`, `severity` (`WARNING`/`CRITICAL`), `message`, `is_acked`, `acked_at`, `created_at` |

---

## Repository Structure

```text
ModbusMonitor/
├── ModbusMonitor.slnx
├── PlcSimulator/            # Custom Modbus TCP PLC Server (Console App)
│   ├── PlcSimulator.csproj
│   └── Program.cs
├── ModbusHmi/               # Pastel-themed C# WinForms HMI Client
│   ├── ModbusHmi.csproj
│   ├── appsettings.json     # MySQL connection settings (127.0.0.1:3306 / modbus_hmi_db)
│   ├── database.sql         # Schema script for modbus_hmi_db
│   └── Models/
└── docs/                    # Add your screenshots here
```

---

## Setup & How to Run

### 1. Initialize MySQL Database

1. Open **MySQL Workbench** (`Local instance MySQL80`, Port `3306`).
2. Create **`modbus_hmi_db`** with the `telemetry_logs` and `alarm_logs` tables (using the SQL schema script).
3. Update the MySQL password inside `ModbusHmi/appsettings.json`.

### 2. Start the PLC Simulator (Terminal 1)

```powershell
dotnet run --project PlcSimulator/PlcSimulator.csproj
```

**Keyboard Shortcuts inside `PlcSimulator`:**

| Key | Action |
| --- | --- |
| `S` | Toggle `START` / `STOP` (Coil `0`) |
| `A` | Trigger **Overtemperature Alarm** (`82.5 °C`, Alarm Code `1`) |
| `J` | Trigger **Machine Jam Alarm** (Alarm Code `3`) |
| `R` | Reset Alarm & `E-STOP` back to normal |
| `Q` | Quit simulator (to test HMI **Auto-Reconnect**) |

### 3. Start the C# Modbus HMI (Terminal 2)

```powershell
dotnet run --project ModbusHmi/ModbusHmi.csproj
```

1. Verify both status pills turn green: **`PLC: Connected`** and **`MySQL: Connected`**.
2. Click **`START`** to run the motor — watch live temperature/RPM trends update and verify rows entering `telemetry_logs`.
3. Press **`A`** in `PlcSimulator` to trigger an **`Overtemperature Alarm (82.5 °C)`** — motor halts at `0 RPM`, graph crosses the `75.0 °C Limit`, and a `CRITICAL` row is recorded in `alarm_logs`.
4. Click **`✓ Ack`** on the HMI to update `is_acked = 1` and record `acked_at`.

---

## Verified Test Scenarios

* **Normal Operation:** `START` command sets Coil `0`, motor runs around `~1460–1505 RPM`, temperature ramps gradually, part counter increments, and `telemetry_logs` records every `~2s`.
* **Overtemperature Fault & Recovery:** Triggering Overtemp (`82.5 °C`) switches state to `ALARM`, forces motor to `0 RPM`, highlights the threshold violation, and logs a `CRITICAL` entry in `alarm_logs`.
* **Network Drop & Auto-Reconnect:** Closing `PlcSimulator` (`Q`) transitions HMI safely to `PLC: Reconnecting (3s)...` without crashing; restarting the simulator automatically restores live polling.

---

## Screenshots

> Drop your captured screenshots inside `docs/` and update filenames if needed.

* **Normal Running View:** `docs/modbus-hmi-running.png`
* **Overtemp Alarm View (`82.5 °C`):** `docs/modbus-hmi-alarm.png`
* **MySQL Telemetry & Alarm Logs:** `docs/modbus-mysql-logs.png`

---

## Key Engineering Highlights

* **Non-Blocking Async Polling:** Reads Holding Registers every `500 ms` off the UI thread and marshals updates via `BeginInvoke` so controls remain responsive.
* **Fault Tolerance & Visibility:** Handles disconnects gracefully with a `3s` auto-reconnect loop and surfaces real SQL exceptions in the UI status panel instead of silently swallowing errors.
* **Schema Alignment Debugging:** Resolved a silent insert issue caused by a column mismatch (`acknowledged` vs `is_acked`) and verified live persistence across both `telemetry_logs` and `alarm_logs`.

---

## License

Academic & portfolio project built for industrial automation and C# factory internship demonstration.
