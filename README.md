# 📡 BlueForge

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-0078D4?style=for-the-badge&logo=windows)](https://microsoft.com)
[![Framework](https://img.shields.io/badge/Framework-.NET%208.0%20WPF-512BD4?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com/)
[![Language](https://img.shields.io/badge/Language-C%23%2012-239120?style=for-the-badge&logo=csharp)](https://docs.microsoft.com/en-us/dotnet/csharp/)
[![Architecture](https://img.shields.io/badge/Architecture-MVVM-FF6F00?style=for-the-badge)](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/architectural-principles)
[![License](https://img.shields.io/badge/License-MIT-green.style=for-the-badge)](LICENSE)

An advanced, intuitive Windows desktop suite designed specifically for **reverse engineering proprietary Bluetooth Low Energy (BLE) protocols**. Whether you are working with un-documented smart speakers, IoT gadgets, fitness trackers, or custom hardware peripherals, **BlueForge** provides all the tools needed to discover, introspect, analyze, fuzz, and reconstruct BLE payload structures empirically.

---

## 💡 Purpose & Core Philosophy

Standard BLE tools (such as *nRF Connect* or *LightBlue*) are built for standard GATT browsing and simple read/write operations. However, when dealing with **proprietary devices**, manufacturers wrap their commands inside custom binary framing (headers, length prefixes, sequence IDs, command opcodes, and CRC/checksums). 

**BlueForge** bridges this gap. It operates under **zero assumptions** about the target hardware:
1. **Discover & Inspect**: Connect to target BLE peripherals and map GATT services/characteristics.
2. **Sniff & Log**: Capture incoming notifications (`RX`) and outgoing commands (`TX`) with sub-millisecond precision.
3. **Analyze Heuristically**: Auto-detect header delimiters, static vs. dynamic byte fields, sequence increments, and checksum algorithms from traffic logs.
4. **Craft & Fuzz**: Interactively assemble checksummed payloads or run safe, rate-limited opcode sweeps to discover hidden commands.

---

## ⚡ What Makes It Different?

| Feature | Standard BLE Scanners (nRF Connect, etc.) | BlueForge |
| :--- | :---: | :---: |
| **GATT Browsing & Read/Write** | ✅ | ✅ |
| **Live Traffic Capture & Hex View** | Basic | ✅ (With Delta Timestamps & ASCII decoding) |
| **Heuristic Protocol Analyzer** | ❌ | ✅ (Auto-detects framing, static bytes & CRCs) |
| **Integrated Checksum Engine** | ❌ | ✅ (XOR, Sum8, Modulo 256, CRC16, CRC32) |
| **Safety-Bounded Brute Force** | ❌ | ✅ (Rate-limited opcode sweeper with auto-stop) |
| **Multi-Format Export** | Limited | ✅ (JSON, CSV, Raw Text) |
| **Native Windows WinRT Integration** | ❌ (Often requires custom dongles) | ✅ (Uses built-in Windows Bluetooth stack) |

---

## 🔥 Key Features

### 🔍 1. BLE Device Scanner
- **Real-Time Discovery**: Continuous scanning for nearby BLE peripherals with instant RSSI updates and Bluetooth MAC addresses.
- **Target Filtering**: Quick filtering for specific target devices or custom UUIDs (e.g. `AE00` service, `AE01` Write, `AE02` Notify).
- **Advertisement Inspection**: Inspect raw manufacturer data, service UUIDs, and connectable status.

### 🌳 2. GATT Explorer
- **Service & Characteristic Tree**: Visual breakdown of all exposed GATT Services, Characteristics, and Descriptors.
- **Property Introspection**: Instantly view capabilities (`Read`, `Write`, `WriteWithoutResponse`, `Notify`, `Indicate`).
- **Interactive CCCD Toggle**: Subscribe/unsubscribe to notifications with a single click.

### ✍️ 3. Raw Hex Write Console
- **Flexible Payload Input**: Send formatted or raw hex strings (e.g., `AA BB CC 01` or `AABBCC01`).
- **Direct Characteristic Targeting**: Directs writes to designated characteristics (e.g. `AE01` Write Without Response).
- **Auto-Checksum Calculation**: Optional auto-appending of calculated checksums/CRCs before transmission.

### 📥 4. Live Notification Sniffer
- **Real-Time Stream**: Captures incoming `RX` packets (e.g., from `AE02` Notify characteristic).
- **Rich Output**: View raw bytes, formatted Hex, ASCII representation, length, and timestamp deltas.
- **Auto-Scroll & Clear**: Keep track of high-frequency data streams easily.

### 📊 5. Packet Logger & Exporter
- **Complete Audit Trail**: Records every transmitted (`TX`) and received (`RX`) packet with timestamp markers.
- **Directional Filtering**: Filter by All, TX only, or RX only.
- **Export Capabilities**: Export logged sessions into **JSON**, **CSV**, or **TXT** format for external analysis in Wireshark, Python, or Excel.

### 🧠 6. Smart Protocol Heuristic Analyzer
- **Automatic Framing Detection**: Analyzes captured packet history to identify constant start bytes (Headers) and end bytes (Trailers).
- **Field Identification**: Distinguishes static bytes (fixed opcodes) from dynamic bytes (payload values/counters).
- **Checksum Reverse-Engineering**: Evaluates packet trailing bytes against common algorithms (XOR, Sum8, CRC16, CRC32) to reveal which checksum algorithm the target hardware uses!

### 🛠️ 7. Interactive Packet & Checksum Builder
- **Visual Payload Assembly**: Combine Header + Command ID + Parameter Data + Checksum effortlessly.
- **Real-Time Preview**: Live updating of the final byte array before sending.
- **Supported Checksums**:
  - `XOR 8-bit`
  - `Sum 8-bit (Modulo 256)`
  - `CRC-16 / CCITT` & `CRC-16 / MODBUS`
  - `CRC-32 / IEEE 802.3`

### 🛡️ 8. Safety-Bounded Brute-Force Sweeper
- **Opcode & Parameter Sweeping**: Interactively sweep opcode ranges (e.g., `0x00` to `0xFF`) to discover undocumented features (volume control, LED modes, hidden debug flags).
- **Hardware Protection Rules**:
  - Enforced minimum inter-packet delay floor (50ms - 1000ms).
  - Auto-pause on BLE disconnection.
  - Optional auto-stop when an unexpected notification is received (indicating a hit or state change).
  - Explicit Start/Pause/Resume/Stop controls that step safely between packet writes.

### 📋 9. Diagnostic App Logs
- **System Traceability**: Internal application logs with severity levels (`Info`, `Warning`, `Error`).
- **Troubleshooting**: Track Bluetooth stack responses, connection state changes, and exception details.

---

## 🛠️ Architecture & Tech Stack

The application is engineered following clean code and modern Windows development practices:

- **Language & Framework**: C# 12 / .NET 8.0 WPF (Windows Presentation Foundation)
- **UI Architecture**: Model-View-ViewModel (**MVVM**) with `RelayCommand` and `ViewModelBase` bindings. No business logic in UI code-behind.
- **Bluetooth Stack**: Native **Windows.Devices.Bluetooth** WinRT APIs (`BluetoothLEAdvertisementWatcher`, `BluetoothLEDevice`, `GattDeviceService`, `GattCharacteristic`). No third-party USB dongle drivers needed.
- **Dependency Injection**: Powered by `Microsoft.Extensions.DependencyInjection`. Singletons ensure state consistency (connection, logs, history) across all UI tabs.
- **Asynchronous Execution**: Fully `async`/`await` end-to-end for UI responsiveness during BLE IO operations.

```
src/BlueForge/
├── App.xaml / App.xaml.cs          # Composition root & DI Container setup
├── MainWindow.xaml / .cs           # Main WPF window host & Tab navigation
├── Configuration/
│   └── TargetDevice.cs             # Target service/characteristic UUIDs (AE00/AE01/AE02)
├── Models/                         # Data & Observable models (Device, GATT, Packet, Log)
├── Services/                       # Business logic & WinRT BLE wrappers
│   ├── BleScannerService.cs        # Continuous BLE device discovery
│   ├── BleConnectionService.cs     # Connection & GATT service/characteristic manager
│   ├── PacketLogService.cs         # Centralized packet logger
│   ├── ProtocolAnalyzerService.cs  # Heuristic pattern & CRC engine
│   ├── BruteForceService.cs        # Safe opcode sweeping engine
│   ├── ExportService.cs            # JSON/CSV/TXT export engine
│   └── AppLogService.cs            # Diagnostic log collector
├── ViewModels/                     # MVVM ViewModels corresponding to feature tabs
├── Converters/                     # WPF UI value converters
└── Themes/
    └── DarkTheme.xaml              # Modern dark WPF theme
```

---

## 🚀 Getting Started

### Prerequisites
- **Operating System**: Windows 10 (Build 1809+) or Windows 11
- **Hardware**: Bluetooth LE adapter (Internal laptop Bluetooth or USB BLE 4.0/5.0+ Dongle) enabled in Windows
- **Development Tools**:
  - [Visual Studio 2022](https://visualstudio.microsoft.com/) (v17.8 or newer) with the **.NET desktop development** workload installed.
  - [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Building from Visual Studio
1. Clone or download this repository.
2. Open `BlueForge.sln` in Visual Studio 2022.
3. Select **x64** as the solution platform.
4. Press `Ctrl + Shift + B` to build the solution (NuGet packages will be restored automatically).
5. Press `F5` to run the application.

### Building from .NET CLI
Run the following commands in PowerShell or Command Prompt:

```powershell
# Restore dependencies and build the solution
dotnet build BlueForge.sln -c Release -p:Platform=x64

# Launch the application
dotnet run --project src/BlueForge/BlueForge.csproj -c Release
```

---

## 📖 Practical Workflow: Reverse Engineering a Device

Here is a step-by-step example of how to use **BlueForge** to reverse engineer an undocumented device:

```
  ┌──────────────┐      ┌──────────────┐      ┌─────────────────┐      ┌──────────────┐
  │ 1. Scan &    │ ───> │ 2. Subscribe │ ───> │ 3. Capture &    │ ───> │ 4. Run       │
  │    Connect   │      │    to Notify │      │    Write Hex    │      │    Analyzer  │
  └──────────────┘      └──────────────┘      └─────────────────┘      └──────────────┘
                                                                               │
                                                                               ▼
  ┌──────────────┐      ┌──────────────┐      ┌─────────────────┐      ┌──────────────┐
  │  Documented  │ <─── │ 7. Export    │ <─── │ 6. Fuzz Opcode  │ <─── │ 5. Build     │
  │   Protocol   │      │    Logs      │      │    Sweeps       │      │    Packets   │
  └──────────────┘      └──────────────┘      └─────────────────┘      └──────────────┘
```

1. **Scan & Connect**: Go to the **Scanner** tab, start scanning, locate your target peripheral (e.g. `BLE_NAME`), and click **Connect**.
2. **Explore GATT**: In the **GATT Explorer** tab, expand service `AE00`. Locate notify characteristic `AE02` and click **Subscribe**.
3. **Capture Base Traffic**: Use the physical buttons or companion smartphone app on your BLE device while watching the **Notifications** tab. Observe incoming byte patterns on action.
4. **Send Test Commands**: Switch to the **Write Console** tab. Try sending hex sequences to write characteristic `AE01` (e.g., `AA 01 00 BB`).
5. **Run Protocol Analyzer**: Open the **Protocol Analyzer** tab and click **Analyze History**. The engine will highlight constant headers (e.g., `0xAA`), variable data fields, and test potential checksum matches.
6. **Construct & Fuzz**: Use the **Packet Builder** to construct validly framed packets with auto-checksums, or use the **Brute Force** tab with safety delays (e.g., 250ms) to sweep unknown opcodes safely.
7. **Export**: Export your complete capture log via the **Packet Logger** tab to JSON or CSV for documentation.

---

## 🔧 Troubleshooting: Scanning & Connection Recovery

If no devices appear during scanning or your target BLE device fails to connect, follow this step-by-step recovery process:

### 1. 📱 Disconnect from Other Devices (Most Common Cause)
> [!IMPORTANT]
> Most BLE peripherals **stop broadcasting advertising packets** as soon as they maintain an active connection with another host (e.g., your smartphone, companion app, or another PC).
> - **Disconnect** the target device from your phone/tablet.
> - Temporarily **turn off Bluetooth** on nearby smartphones to prevent background auto-reconnections.

### 2. 🔌 Disconnect & Reset Link in BlueForge
- If BlueForge was previously connected or stuck in a pending state, click the **Disconnect** button in the top bar.
- Wait 2–3 seconds for the Windows Bluetooth stack to release GATT service handles.

### 3. 🔄 Power Cycle the Peripheral
- Turn your target BLE device **OFF** and then **ON** again.
- Place it into **Pairing / Advertising Mode** if required by the hardware manufacturer (e.g., holding the Bluetooth button).

### 4. ⏹️ Restart the Scan
- In BlueForge's **Scanner** tab, click **Stop Scan**, wait 1 second, and click **Start Scan** to re-initialize the Windows BLE advertisement watcher.

### 5. 💻 Windows Bluetooth Stack Quick Toggle
- If Bluetooth devices are still not discovered by Windows:
  1. Open Windows Quick Settings (`Win + A`).
  2. Toggle **Bluetooth OFF**, wait 3 seconds, and toggle **Bluetooth ON**.
  3. Verify Bluetooth permissions were accepted when launching BlueForge.

---

## 🛡️ Safety & Disclaimer

> [!WARNING]
> Reverse engineering and opcode fuzzing can alter hardware configuration states or cause temporary device lockups if invalid control bytes are transmitted. Always ensure:
> - Hardware protection rate-limits (delays of **250ms+**) are active during brute-force sweeps.
> - You only reverse engineer hardware you own or have explicit permission to test.

---

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.
