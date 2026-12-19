# ModbusMonitor: ระบบมอนิเตอร์เครื่องจักรผ่าน Modbus TCP

โปรเจกต์ต้นแบบ **หน้าจอควบคุมและมอนิเตอร์เครื่องจักรในโรงงาน (PC-Based HMI)** พัฒนาด้วย **C# (.NET 10 WinForms)** สื่อสารกับ **ตัวจำลอง PLC (`PlcSimulator`)** ผ่านโปรโตคอลอุตสาหกรรม **Modbus TCP** (`FluentModbus`) มาพร้อมระบบ **Async Polling**, **Auto-Reconnect**, กราฟแนวโน้มเรียลไทม์ 2 แกนด้วย **OxyPlot**, ระบบแจ้งเตือน **Alarm** ตามค่าเกณฑ์ และบันทึกประวัติลง **MySQL 8.0**

> **จุดเด่นสำหรับพอร์ตโฟลิโอ/สมัครฝึกงาน:** แสดงทักษะการใช้โปรโตคอลอุตสาหกรรม (`Modbus TCP`), การออกแบบตาราง Register Map มาตรฐานโรงงาน, การทำงานแบบ Asynchronous ไม่ให้หน้าจอค้าง (`BeginInvoke`), ระบบกลับมาเชื่อมใหม่อัตโนมัติเมื่อเครือข่ายหลุด และฐานข้อมูล Time-series บน MySQL

---

## สถาปัตยกรรมระบบ (System Architecture)

```mermaid
flowchart LR
    A["PlcSimulator\n(.NET 10 Console App\nModbusTcpServer)"] <-->|"Modbus TCP\n127.0.0.1:5020\nUnit ID 1 (Poll 500 ms)"| B["ModbusHmi\n(C# .NET 10 WinForms\nModbusTcpClient + OxyPlot)"]
    B <-->|"MySqlConnector\n127.0.0.1:3306"| C[("MySQL 8.0\nmodbus_hmi_db")]
```

* **`PlcSimulator` (ฝั่ง PLC จำลอง):** จำลองเครื่องจักรที่เปิดพอร์ต **`127.0.0.1:5020`** (Unit ID `1`) คอยอัปเดตค่าอุณหภูมิ, ความเร็วรอบ (RPM) และจำนวนชิ้นงานทุก `500 ms` พร้อมปุ่มลัดจำลองเหตุขัดข้องสดบนคีย์บอร์ด
* **`ModbusHmi` (ฝั่งหน้าจอควบคุม):** อ่าน Holding Registers `0–4` แบบ Async ทุก `500 ms`, เขียน Coils `0–1` (`START` / `STOP` / `E-STOP`), วาดกราฟสด 2 แกน (**Temperature `°C`** และ **Motor RPM**) พร้อมเส้นขีดจำกัด `75.0 °C`, มีระบบ **Auto-Reconnect** ทุก `3 วินาที` เมื่อหลุดการเชื่อมต่อ และบันทึกลง MySQL
* **MySQL (`modbus_hmi_db`):** เก็บข้อมูล Telemetry (`telemetry_logs`) และประวัติแจ้งเตือนพร้อมสถานะการกดรับทราบ (`alarm_logs`)

---

## เทคโนโลยีที่ใช้ (Tech Stack)

| ชั้นการทำงาน | เทคโนโลยี |
| --- | --- |
| **Desktop HMI & PLC Simulator** | C# (`.NET 10`, Windows Forms & Console) |
| **โปรโตคอลอุตสาหกรรม** | `FluentModbus` (`ModbusTcpClient` / `ModbusTcpServer`) |
| **กราฟแบบเรียลไทม์** | `OxyPlot.WindowsForms` (กราฟ 2 แกน, แสดง 60 จุดล่าสุด) |
| **ฐานข้อมูล** | MySQL 8.0 (`modbus_hmi_db`), `MySqlConnector`, MySQL Workbench |

---

## ตาราง Modbus Register Map (`127.0.0.1:5020`, Unit ID `1`)

| ประเภท | Address | ชื่อ Tag | รูปแบบข้อมูล / ความหมาย |
| --- | --- | --- | --- |
| Coil (R/W) | `0` | `CMD_RUN` | `0 = STOP`, `1 = START` |
| Coil (R/W) | `1` | `CMD_ESTOP` | `1 = Emergency Stop` |
| Holding Register (R) | `0` | `MACHINE_STATE` | `0 = IDLE`, `1 = RUNNING`, `2 = ALARM`, `3 = E-STOP` |
| Holding Register (R) | `1` | `TEMPERATURE` | `INT16` (ค่า × 10 เช่น `425` = `42.5 °C`) |
| Holding Register (R) | `2` | `MOTOR_RPM` | `0–3000 RPM` |
| Holding Register (R) | `3` | `PART_COUNTER` | จำนวนชิ้นงานสะสม |
| Holding Register (R) | `4` | `ALARM_CODE` | `0 = OK`, `1 = Overtemp`, `2 = Overspeed`, `3 = Jam`, `4 = E-STOP` |

*(เลือกใช้พอร์ต `5020` แทนพอร์ตมาตรฐาน `502` เพื่อเลี่ยงปัญหาสิทธิ์ Admin และ Firewall บน Windows)*

---

## โครงสร้างฐานข้อมูล (`modbus_hmi_db`)

| ตาราง | หน้าที่ | คอลัมน์ |
| --- | --- | --- |
| `telemetry_logs` | ประวัติค่าเซนเซอร์และการผลิต (บันทึกทุก \~2 วินาทีขณะ `RUNNING`) | `id`, `machine_state` (`IDLE`/`RUNNING`/`ALARM`/`E-STOP`), `temperature` (`DECIMAL(5,1)`), `motor_rpm`, `part_count`, `recorded_at` |
| `alarm_logs` | ประวัติ Alarm และเหตุขัดข้องของเครื่องจักร | `id`, `alarm_code`, `severity` (`WARNING`/`CRITICAL`), `message`, `is_acked`, `acked_at`, `created_at` |

---

## โครงสร้างโฟลเดอร์โปรเจกต์

```text
ModbusMonitor/
├── ModbusMonitor.slnx
├── PlcSimulator/            # โปรแกรมจำลอง PLC (Modbus TCP Server, Console App)
│   ├── PlcSimulator.csproj
│   └── Program.cs
├── ModbusHmi/               # หน้าจอควบคุม C# WinForms HMI โทนพาสเทล
│   ├── ModbusHmi.csproj
│   ├── appsettings.json     # ค่าตั้งค่าเชื่อมต่อ MySQL (127.0.0.1:3306 / modbus_hmi_db)
│   ├── database.sql         # สคริปต์สร้างตาราง modbus_hmi_db
│   └── Models/
└── docs/                    # เก็บภาพหน้าจอสำหรับแสดงใน GitHub
```

---

## วิธีติดตั้งและรันใช้งาน

### 1. เตรียมฐานข้อมูล MySQL

1. เปิด **MySQL Workbench** (`Local instance MySQL80`, Port `3306`)
2. สร้างฐานข้อมูล **`modbus_hmi_db`** พร้อมตาราง `telemetry_logs` และ `alarm_logs` จากไฟล์ SQL Schema
3. แก้ไขรหัสผ่าน MySQL ในไฟล์ `ModbusHmi/appsettings.json`

### 2. เปิดตัวจำลอง PLC (Terminal หน้าต่างที่ 1)

```powershell
dotnet run --project PlcSimulator/PlcSimulator.csproj
```

**คีย์ลัดสำหรับจำลองเหตุการณ์ใน `PlcSimulator`:**

| ปุ่ม | การทำงาน |
| --- | --- |
| `S` | สลับ `START` / `STOP` (Coil `0`) |
| `A` | จำลอง **Overtemperature Alarm (`82.5 °C`, Alarm Code `1`)** |
| `J` | จำลอง **Machine Jam Alarm** (Alarm Code `3`) |
| `R` | รีเซ็ต Alarm และ `E-STOP` กลับสู่ปกติ |
| `Q` | ปิด Simulator (เพื่อทดสอบระบบ **Auto-Reconnect** ของ HMI) |

### 3. เปิดหน้าจอ C# Modbus HMI (Terminal หน้าต่างที่ 2)

```powershell
dotnet run --project ModbusHmi/ModbusHmi.csproj
```

1. ตรวจสอบป้ายสถานะด้านบนให้เป็นสีเขียวทั้งคู่: **`PLC: Connected`** และ **`MySQL: Connected`**
2. กดปุ่ม **`START`** เพื่อเดินเครื่อง — กราฟอุณหภูมิ/RPM จะเริ่มวิ่ง และข้อมูลจะถูกบันทึกลง **`telemetry_logs`** ทุก \~2 วินาที
3. กด **`A`** ในหน้าต่าง `PlcSimulator` เพื่อจำลอง **`Overtemperature Alarm (82.5 °C)`** — มอเตอร์ตัดหยุดที่ `0 RPM`, กราฟพุ่งทะลุเส้น `75.0 °C Limit` และบันทึกลง **`alarm_logs`** ระดับ `CRITICAL`
4. กดปุ่ม **`✓ Ack`** บนหน้าจอ HMI เพื่ออัปเดต `is_acked = 1` และบันทึกเวลา `acked_at`

---

## ผลการทดสอบที่ยืนยันแล้ว

* **การทำงานปกติ (Normal Run):** กด `START` สั่งเขียน Coil `0` → มอเตอร์วิ่งช่วง `~1460–1505 RPM`, อุณหภูมิไต่ขึ้นต่อเนื่อง, Part Count นับเพิ่ม และ `telemetry_logs` บันทึกทุก \~2 วินาที
* **กรณีเกิดความร้อนสูงเกินกำหนด (Fault & Alarm):** จำลอง `82.5 °C` → สถานะเปลี่ยนเป็น `ALARM`, มอเตอร์หยุดปลอดภัยที่ `0 RPM`, แจ้งเตือนทะลุ `75.0 °C Limit` และบันทึกลง `alarm_logs`
* **กรณีเครือข่าย/PLC หลุด (Auto-Reconnect):** ปิด `PlcSimulator` (`Q`) → HMI ไม่ Crash และขึ้น `PLC: Reconnecting (3s)...` เมื่อเปิด Simulator ใหม่จะกลับมาเชื่อมต่อและอ่านค่าต่อได้เองอัตโนมัติ

---

## ภาพหน้าจอ (Screenshots)

> นำภาพหน้าจอจริงไปวางไว้ในโฟลเดอร์ `docs/` และปรับชื่อไฟล์ตามต้องการ

* **หน้าจอขณะทำงานปกติ (`RUNNING`):** `docs/modbus-hmi-running.png`
* **หน้าจอขณะแจ้งเตือน (`ALARM 82.5 °C`):** `docs/modbus-hmi-alarm.png`
* **ข้อมูลใน MySQL Workbench:** `docs/modbus-mysql-logs.png`

---

## จุดเด่นเชิงวิศวกรรมและการแก้ไขปัญหา

* **Async Polling ไม่ทำให้หน้าจอค้าง:** อ่าน Holding Registers ทุก `500 ms` นอก UI Thread และส่งกลับมาอัปเดตหน้าจอผ่าน `BeginInvoke`
* **ความทนทานและแสดง Error ชัดเจน:** รองรับ Auto-Reconnect ทุก `3 วินาที` และแสดง SQL Exception จริงบนหน้าจอแทนการซ่อน Error เงียบ ๆ
* **แก้ไขบั๊กชื่อคอลัมน์ MySQL ไม่ตรงกัน:** ตรวจพบสาเหตุที่ป้าย `MySQL: Connected` ขึ้นเขียวแต่บันทึกไม่เข้า (`acknowledged` vs `is_acked`) และปรับให้ตรงกับโครงสร้างจริงจนบันทึกได้ครบทั้ง `telemetry_logs` และ `alarm_logs`

---

## ลิขสิทธิ์การใช้งาน (License)

โปรเจกต์เพื่อการศึกษาและการจัดทำพอร์ตโฟลิโอสำหรับสมัครฝึกงานด้านระบบอัตโนมัติในโรงงานอุตสาหกรรม (C#)
