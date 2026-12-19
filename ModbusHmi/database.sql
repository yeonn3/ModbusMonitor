CREATE DATABASE IF NOT EXISTS modbus_hmi_db
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE modbus_hmi_db;

CREATE TABLE IF NOT EXISTS telemetry_logs (
    id BIGINT AUTO_INCREMENT PRIMARY KEY,
    machine_state ENUM('IDLE','RUNNING','ALARM','E-STOP') NOT NULL,
    temperature DECIMAL(5,1) NOT NULL,
    motor_rpm INT NOT NULL,
    part_count INT NOT NULL,
    recorded_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    INDEX idx_telemetry_recorded_at (recorded_at)
);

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
