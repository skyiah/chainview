# Chain View

An industrial Web browser that helps orchestrating field automation networks.

## Key Features

---

Recognition & Judge through camera and SLM

Modbus TCP—Direct native bridge

Modbus outbound interface (TCP and RTU intercommunication)

MQTT (field + broker)—Native (MQTTnet)

Local SLM (qwen3.5:4b)—Embedded (LLamaSharp / Ollama)

Our platform combines a cloud-native web application with a native Avalonia host to seamlessly connect enterprise software with industrial devices in the field. Through a unified automation framework, applications can interact with industrial Ethernet protocols such as Modbus TCP and MQTT, fieldbus technologies including Modbus RTU and CAN bus, as well as wireless networks such as LoRa and Wi-Fi. This enables rapid development of monitoring, control, testing, and automation solutions that span from edge devices to cloud services while remaining independent of vendor-specific industrial ecosystems.

This maps cleanly onto the I/O layer that sits between IoPort and the Automation Object Model.
Serial

## Transports & Access Patterns

---

Serial

Poll: Modbus RTU / LoRa transparent, Custom RTU / LoRa transparent
Event: SLCAN

Ethernet

Poll: Modbus TCP, Custom TCP socket, BACnet/IP
Event: MQTT
