# NVIDIA Driver Manager - Usage Guide

A complete command-line tool for NVIDIA driver and 3D settings management with **14 granular commands**.

## 🚀 **Quick Start**

```bash
# Check current driver status
NvidiaGet current-version

# Install latest drivers
NvidiaGet install-latest

# Set maximum performance for gaming
NvidiaGet set-power-mode maximum
NvidiaGet set-opengl-gpu high-performance --global
```

## 📋 **All Commands**

### **Driver Management Commands**

| Command | Purpose | Example |
|---------|---------|---------|
| `current-version` | Get current driver version | `NvidiaGet current-version` |
| `list-available` | List available versions | `NvidiaGet list-available --workstation` |
| `list-installed` | List installed versions | `NvidiaGet list-installed` |
| `install-latest` | Install latest driver | `NvidiaGet install-latest --workstation` |
| `install-version` | Install specific version | `NvidiaGet install-version 537.13` |
| `uninstall-current` | Uninstall current driver | `NvidiaGet uninstall-current --force` |
| `uninstall-version` | Uninstall specific version | `NvidiaGet uninstall-version 537.13` |

### **3D Settings Commands (Registry-Based)**

| Command | Purpose | Example |
|---------|---------|---------|
| `get-power-mode` | Get power management mode | `NvidiaGet get-power-mode` |
| `set-power-mode` | Set power mode | `NvidiaGet set-power-mode maximum` |
| `get-opengl-gpu` | Get OpenGL GPU settings | `NvidiaGet get-opengl-gpu --application game.exe` |
| `set-opengl-gpu` | Set OpenGL GPU preference | `NvidiaGet set-opengl-gpu nvidia --global` |

### **Future Settings Commands (Placeholders)**

| Command | Purpose | Status |
|---------|---------|--------|
| `get-settings` | Get NVIDIA Control Panel settings | 🚧 Placeholder |
| `set-settings` | Set NVIDIA Control Panel settings | 🚧 Placeholder |
| `reset-settings` | Reset settings to defaults | 🚧 Placeholder |

## 🎯 **Common Use Cases**

### **Gaming Setup**
```bash
# Maximum performance configuration
NvidiaGet install-latest                           # Latest drivers
NvidiaGet set-power-mode maximum --force           # Max performance
NvidiaGet set-opengl-gpu high-performance --global # Use NVIDIA GPU
```

### **Professional Workstation Setup (RTX/Quadro Cards)**
```bash
# Maximum stability for professional work
NvidiaGet install-latest --workstation             # Workstation drivers (maximum stability)
NvidiaGet set-power-mode maximum --force           # Max performance 
NvidiaGet set-opengl-gpu high-performance --global # Use professional GPU
```

### **Battery Saving (Laptops)**
```bash
# Power saving configuration  
NvidiaGet set-power-mode optimal --force          # Power saving
NvidiaGet set-opengl-gpu integrated --global      # Use integrated GPU
```

### **Game-Specific Settings**
```bash
# Per-application GPU selection
NvidiaGet set-opengl-gpu nvidia --application "Cyberpunk2077.exe"
NvidiaGet set-opengl-gpu integrated --application "browser.exe"
```

### **Driver Management**
```bash
# Check status and install specific version
NvidiaGet current-version
NvidiaGet list-available
NvidiaGet install-version 537.13 --force

# Clean uninstall and reinstall
NvidiaGet uninstall-current --force
NvidiaGet install-latest
```

## ⚙️ **Global Options**

| Option | Short | Description |
|--------|-------|-------------|
| `--verbose` | `-v` | Detailed output and registry information |
| `--silent` | `-s` | Suppress all output except errors |
| `--help` | `-h` | Show command help |

## 🛡️ **Admin Requirements**

| Feature | Admin Required | Reason |
|---------|----------------|--------|
| **Driver installation/uninstall** | ✅ Yes | System driver modification |
| **Power management mode** | ✅ Yes | NVIDIA driver registry (HKLM) |
| **OpenGL GPU preferences** | ❌ No | User-level Windows registry (HKCU) |

## 🔧 **How Registry-Based Settings Work**

### **Power Management Mode**
- **Registry**: `HKLM\SYSTEM\CurrentControlSet\Control\Class\{4D36E968-E325-11CE-BFC1-08002BE10318}\0000`
- **Key**: `PowerMizerEnable` (0=Adaptive, 1=Maximum Performance, 2=Optimal Power)
- **Equivalent**: NVIDIA Control Panel → Manage 3D settings → Power management mode

### **OpenGL GPU Preferences**  
- **Registry**: `HKCU\Software\Microsoft\DirectX\UserGpuPreferences`
- **Format**: `"AppName"="GpuPreference=X;"` (0=Auto, 1=Integrated, 2=High-performance)
- **Equivalent**: Windows Settings → Display → Graphics settings

## 📖 **Examples**

### **Check Everything**
```bash
NvidiaGet current-version --verbose
NvidiaGet get-power-mode --verbose  
NvidiaGet get-opengl-gpu --verbose
```

### **Ultimate Gaming Setup**
```bash
NvidiaGet install-latest --force
NvidiaGet set-power-mode maximum --force
NvidiaGet set-opengl-gpu high-performance --global --force
```

### **Troubleshooting**
```bash
# Silent operation for scripts
NvidiaGet current-version --silent
echo $?  # Check exit code

# Verbose for debugging
NvidiaGet set-power-mode maximum --verbose
```

## 🌟 **Key Features**

- ✅ **14 granular commands** for specific control
- ✅ **Registry-based 3D settings** that actually work
- ✅ **No admin required** for OpenGL GPU settings
- ✅ **Platform-safe** with Windows OS checks
- ✅ **Progress reporting** for downloads/installations
- ✅ **Rich console output** with emojis and formatting
- ✅ **Safety confirmations** for destructive operations

## 🔗 **Alternative Methods**

For settings not yet implemented via command line:
- **NVIDIA Control Panel**: Right-click desktop → NVIDIA Control Panel
- **Windows Graphics Settings**: Settings → System → Display → Graphics settings  
- **NVIDIA Profile Inspector**: Third-party tool for advanced settings
- **Registry editing**: Direct modification (advanced users with backups)
