# ModbusMonitor: สรุปโปรเจกต์ คู่มือเปิดใช้งาน และเตรียมสัมภาษณ์

**ชื่อเต็ม:** Modbus TCP Machine Monitoring HMI\
**Tech Stack:** C# (`.NET 10 WinForms`), `FluentModbus` (`ModbusTcpClient` & `ModbusTcpServer`), `OxyPlot.WindowsForms`, `MySqlConnector`, MySQL 8.0 (`modbus_hmi_db`)

---

## 1. ข้อความสำหรับใส่ในเรซูเม่

### ภาษาอังกฤษ (EN)

**Modbus TCP Machine Monitoring HMI** | *C# (.NET 10 WinForms), FluentModbus, OxyPlot, MySQL*

* Developed a PC-based HMI communicating with a custom **Modbus TCP PLC Simulator** (`127.0.0.1:5020`, Unit ID `1`) via **asynchronous polling (`500 ms`)** and **automatic reconnection (`3s` retry)** on network drops.
* Designed a standardized **Register Map** (Coils `0–1` for `START`/`STOP`/`E-STOP`; Holding Registers `0–4` for state, temperature, RPM, part count, and alarm code) with dual-axis **OxyPlot** real-time trend charts.
* Implemented **MySQL (`modbus_hmi_db`)** telemetry logging (`~2s` intervals while `RUNNING`) and threshold-based **alarm logging** (`> 75.0 °C`) with acknowledgement tracking (`is_acked`, `acked_at`).

### ภาษาไทย (TH)

**ระบบมอนิเตอร์เครื่องจักรผ่าน Modbus TCP (ModbusMonitor)** | *C# (.NET 10 WinForms), FluentModbus, OxyPlot, MySQL*

* พัฒนาโปรแกรม **C# HMI** เชื่อมต่อกับ **PLC Simulator** ผ่านโปรโตคอลอุตสาหกรรม **Modbus TCP** (`127.0.0.1:5020`) ด้วยการทำ **Async Polling ทุก 500 ms** และระบบ **Auto-Reconnect** อัตโนมัติทุก 3 วินาทีเมื่อการเชื่อมต่อหลุด
* แสดงกราฟแนวโน้มอุณหภูมิและความเร็วรอบ (RPM) แบบเรียลไทม์ด้วย **OxyPlot** พร้อมปุ่มควบคุม `START / STOP / E-STOP` ผ่าน Coil และระบบแจ้งเตือน Alarm เมื่ออุณหภูมิเกิน `75.0 °C`
* บันทึกข้อมูลการผลิต (`telemetry_logs`) และประวัติแจ้งเตือน (`alarm_logs` พร้อมสถานะ `is_acked`) ลง **MySQL (`modbus_hmi_db`)**

---

## 2. สรุปวิธีเปิดใช้งานจริง (Launch Cheat Sheet)

### เตรียมก่อนรัน

* ตรวจสอบว่า **MySQL80** เปิดทำงานอยู่ (`127.0.0.1:3306`, ฐานข้อมูล `modbus_hmi_db` มีตาราง `telemetry_logs` และ `alarm_logs`)

### หน้าต่าง PowerShell ที่ 1 — เปิด PLC Simulator

```powershell
dotnet run --project C:\Users\Rinrada\Desktop\ModbusMonitor\PlcSimulator\PlcSimulator.csproj
```

**คีย์ลัดสำหรับจำลองเหตุการณ์ในหน้าต่าง `PlcSimulator`:**

* **`S`** — สลับ `START` / `STOP` (Coil `0`)
* **`A`** — จำลอง **Overtemp Alarm (`82.5 °C`, Alarm Code `1`)**
* **`J`** — จำลอง **Machine Jam (`Alarm Code 3`)**
* **`R`** — Reset Alarm และ `E-STOP` กลับสู่ปกติ
* **`Q`** — ปิด Simulator เพื่อทดสอบระบบ **Auto-Reconnect** ของ HMI

### หน้าต่าง PowerShell ที่ 2 — เปิด C# Modbus HMI

```powershell
dotnet run --project C:\Users\Rinrada\Desktop\ModbusMonitor\ModbusHmi\ModbusHmi.csproj
```

1. ตรวจสอบป้ายมุมขวาบน **`● PLC: Connected`** และ **`● MySQL: Connected`** (ทั้งคู่เป็นสีเขียว)
2. กดปุ่ม **`START`** เพื่อเดินเครื่อง — กราฟอุณหภูมิ/RPM จะวิ่งสด และข้อมูลจะถูกบันทึกลง **`telemetry_logs`** ทุก \~2 วินาที
3. ทดสอบ Alarm: กด **`A`** ในหน้าต่าง `PlcSimulator` → HMI ตัดเป็น **`ALARM` (`0 RPM`)**, กราฟพุ่งทะลุเส้น **`75.0 °C Limit`**, แถวใหม่เข้า **`alarm_logs`** → กด **`✓ Ack`** เพื่อรับทราบ

### วิธีปิดโปรแกรม

* ปิดหน้าต่าง **C# Modbus HMI**
* กด **`Q`** หรือ **`Ctrl + C`** ในหน้าต่าง PowerShell ของ `PlcSimulator`

---

## 3. ตาราง Register Map (`127.0.0.1:5020`, Unit ID `1`)

| ประเภท | Address | ชื่อข้อมูล | รูปแบบ / ความหมาย |
| --- | --- | --- | --- |
| Coil (R/W) | `0` | `CMD_RUN` | `0 = STOP`, `1 = START` |
| Coil (R/W) | `1` | `CMD_ESTOP` | `1 = Emergency Stop` |
| Holding Reg (R) | `0` | `MACHINE_STATE` | `0=IDLE, 1=RUNNING, 2=ALARM, 3=E-STOP` |
| Holding Reg (R) | `1` | `TEMPERATURE` | `INT16` (ค่า × 10 เช่น `425` = `42.5 °C`) |
| Holding Reg (R) | `2` | `MOTOR_RPM` | `0–3000 RPM` |
| Holding Reg (R) | `3` | `PART_COUNTER` | จำนวนชิ้นงานสะสม |
| Holding Reg (R) | `4` | `ALARM_CODE` | `0=OK, 1=Overtemp, 2=Overspeed, 3=Jam, 4=E-STOP` |

---

## 4. สคริปต์นำเสนอตอนสัมภาษณ์ (45–60 วินาที)

> *"โปรเจกต์ **ModbusMonitor** ทำขึ้นเพื่อฝึกโปรโตคอลอุตสาหกรรมที่โรงงานใช้คุยกับ **PLC** จริงครับ โดยสร้าง **PLC Simulator** ด้วย **Modbus TCP (`FluentModbus`)** คู่กับหน้าจอ **C# (.NET 10 WinForms)** ที่อ่าน Holding Registers ทุก `500 ms` แบบ Async วาดกราฟคู่ **Temperature (°C)** และ **Motor RPM** ด้วย **OxyPlot** สั่งงาน **START / STOP / E-STOP** ผ่าน Coil มีระบบ **Auto-Reconnect** ทุก 3 วินาทีเมื่อการเชื่อมต่อหลุด และบันทึกประวัติ Telemetry กับ Alarm ลง **MySQL (`modbus_hmi_db`)** ครบทั้งวงจรครับ"*

---

## 5. ปัญหาที่แก้จริงและคำถามที่อาจเจอ

* **Serial (UART) vs Modbus TCP:** Serial (`BC-RPS`) เป็นการคุยผ่านสายแบบจุดต่อจุดด้วยข้อความ Protocol ที่ออกแบบเอง ส่วน **Modbus TCP** คุยผ่าน LAN/TCP-IP ด้วยมาตรฐานกลาง **Coils / Registers** ที่เชื่อมกับ PLC อุตสาหกรรมได้หลายยี่ห้อ
* **วิธีป้องกันหน้าจอค้าง:** ใช้ `async/await` Poll ข้อมูลทุก `500 ms` บน Background Thread และใช้ `BeginInvoke` เมื่ออัปเดต UI/กราฟ
* **วิธีจัดการเมื่อ PLC หรือเน็ตหลุด:** จับ Exception แล้วเปลี่ยนสถานะเป็น `Reconnecting (3s)...` และวนเชื่อมใหม่อัตโนมัติโดยโปรแกรมไม่ Crash
* **การดีบักบั๊กสำคัญที่เจอจริง:** เคยเจออาการป้าย **`MySQL: Connected`** สีเขียวแต่ **`telemetry_logs` / `alarm_logs` ขึ้น `0` แถว** ไล่ตรวจพบว่าชื่อคอลัมน์ในโค้ดไม่ตรงกับฐานข้อมูลจริง (`acknowledged` vs `is_acked`) จึงแก้ให้ตรงกันและแสดง SQL Exception จริงบน UI แทนการกลืน Error เงียบ ๆ จนบันทึกได้จริงครบทั้ง 2 ตาราง