# NvidiaGet - NVIDIA Driver Management Tool

A comprehensive command-line tool for NVIDIA driver management and 3D settings control. Features 14 granular commands for precise control over driver installation, version management, and registry-based settings configuration.

## Features

### 🚀 **Driver Management (7 Commands)**
- **Granular Control**: Individual commands for each driver operation
- **Version Management**: Install specific versions or latest drivers  
- **Uninstall Support**: Remove current or specific driver versions
- **Progress Reporting**: Real-time download progress with speed and ETA
- **Multiple Device Types**: Supports GeForce, RTX/Quadro, and Tesla devices
- **Form Factor Detection**: Automatically detects desktop vs laptop configurations

### 🎯 **3D Settings Control (4 Working Commands)**
- **Power Management**: Control NVIDIA power modes via registry
- **OpenGL GPU Selection**: Per-application GPU preferences  
- **Registry-Based**: Direct Windows registry manipulation for reliable settings
- **No Admin Required**: OpenGL settings use user-level registry (HKCU)

### 🚧 **Future Settings (3 Placeholder Commands)**
- **Comprehensive Settings**: Framework for full NVIDIA Control Panel access
- **Profile Management**: Application-specific driver profiles

## Architecture

The solution follows SOLID principles with clear separation of concerns:

- **NvidiaGet.Core**: Core business logic and services
- **NvidiaGet.Console**: Command-line interface using System.CommandLine
- **NvidiaGet.Core.Tests**: Comprehensive unit tests using MSTest

### Key Components

- **IDeviceDetectionService**: Detects NVIDIA devices using WMI
- **IDriverSearchService**: Searches for drivers using NVIDIA's API
- **IDriverDownloadService**: Downloads drivers with progress reporting
- **IDriverInstallationService**: Handles silent driver installation
- **INvidiaDriverManager**: Orchestrates the entire workflow

## Requirements

- .NET 9.0 or later
- **Windows 10/11** (due to WMI dependencies and NVIDIA driver architecture)
- Administrator privileges (for driver installation)
- Internet connection (for driver downloads)

### Platform Support

This application is **Windows-only** by design, as NVIDIA driver management requires:
- Windows Management Instrumentation (WMI) for device detection
- Windows Registry access for driver version checking
- Windows-specific NVIDIA driver installers
- Administrator privilege checking via Windows APIs

The application gracefully detects unsupported platforms and provides clear error messages rather than crashing.

## Installation

### From Source

1. Clone the repository:
   ```bash
   git clone <repository-url>
   cd NvidiaGet
   ```

2. Build the solution:
   ```bash
   dotnet build
   ```

3. Run tests:
   ```bash
   dotnet test
   ```

## Usage

### Quick Start

```bash
# Check current driver status
NvidiaGet current-version

# Install latest drivers  
NvidiaGet install-latest

# Set maximum performance for gaming
NvidiaGet set-power-mode maximum
NvidiaGet set-opengl-gpu high-performance --global
```

### All Commands (14 Total)

#### Driver Management Commands
```bash
# Get information
NvidiaGet current-version                    # Show current driver versions
NvidiaGet list-available                     # Show available driver versions
NvidiaGet list-installed                     # Show installed driver versions

# Install drivers  
NvidiaGet install-latest                     # Install latest driver
NvidiaGet install-version 537.13             # Install specific version

# Uninstall drivers
NvidiaGet uninstall-current                  # Remove current driver
NvidiaGet uninstall-version 537.13           # Remove specific version
```

#### 3D Settings Commands (Registry-Based - Working!)
```bash
# Power management
NvidiaGet get-power-mode                     # Check current power mode
NvidiaGet set-power-mode maximum             # Set to max performance

# OpenGL GPU selection  
NvidiaGet get-opengl-gpu                     # Check GPU preferences
NvidiaGet set-opengl-gpu nvidia --global     # Use NVIDIA GPU globally
```

#### Future Settings Commands (Placeholders)
```bash
# General NVIDIA Control Panel settings (planned)
NvidiaGet get-settings                       # Get all settings
NvidiaGet set-settings "Antialiasing" "4x"   # Set specific setting  
NvidiaGet reset-settings --all               # Reset to defaults
```

#### Download Latest Drivers
```bash
# Download to default location (Downloads folder)
nvidiaget download

# Download to specific directory
nvidiaget download --output "C:\Drivers"

# Download only GeForce drivers
nvidiaget download --device-type GeForce
```

#### Install Driver from File
```bash
# Silent installation (default)
nvidiaget install "C:\path\to\driver.exe"

# Interactive installation
nvidiaget install "C:\path\to\driver.exe" --silent false
```

#### Update All Drivers
```bash
# Download and install latest drivers
nvidiaget update

# Dry run (show what would be updated)
nvidiaget update --dry-run

# Update only specific device type
nvidiaget update --device-type Quadro

# Force update (even if current version is newer)
nvidiaget update --force
```

### Global Options

- `--verbose, -v`: Enable verbose output
- `--quiet, -q`: Suppress non-essential output
- `--help, -h`: Show help information

### Examples

#### Check for Available Updates
```bash
nvidiaget detect
```

#### Download GeForce Drivers Only
```bash
nvidiaget download --device-type GeForce --output "C:\Drivers\GeForce"
```

#### Silent Update All Drivers
```bash
nvidiaget update --quiet
```

#### Automation with JSON Output
```bash
nvidiaget detect --json | your-automation-script.ps1
```

## Configuration

The application uses central package management through `Directory.Packages.props`. Key dependencies include:

- **System.CommandLine**: Command-line interface
- **System.Management**: WMI access for device detection
- **Microsoft.Extensions.DependencyInjection**: Dependency injection
- **Microsoft.Extensions.Http**: HTTP client configuration
- **System.Text.Json**: JSON serialization

## Development

### Project Structure

```
NvidiaGet/
├── NvidiaGet.Core/              # Core business logic
│   ├── Interfaces/              # Service interfaces
│   ├── Models/                  # Domain models
│   ├── Services/                # Service implementations
│   └── Configuration/           # DI configuration
├── NvidiaGet.Console/           # Console application
├── NvidiaGet.Core.Tests/        # Unit tests
└── Directory.Packages.props     # Central package management
```

### Building

```bash
# Build entire solution
dotnet build

# Build specific project
dotnet build NvidiaGet.Console

# Build for release
dotnet build --configuration Release
```

### Testing

```bash
# Run all tests
dotnet test

# Run tests with coverage
dotnet test --collect:"XPlat Code Coverage"

# Run specific test class
dotnet test --filter "DeviceDetectionServiceTests"
```

### Publishing

```bash
# Publish self-contained executable
dotnet publish NvidiaGet.Console --configuration Release --self-contained true --runtime win-x64

# Publish framework-dependent
dotnet publish NvidiaGet.Console --configuration Release --runtime win-x64
```

## Security Considerations

- **Administrator Privileges**: Required for driver installation
- **File Verification**: Downloaded drivers are verified before installation
- **Temporary Files**: Cleaned up automatically after installation
- **HTTPS Downloads**: All driver downloads use secure connections

## Supported Devices

### GeForce Series
- RTX 40 series (RTX 4090, 4080, 4070, 4060, etc.)
- RTX 30 series (RTX 3090, 3080, 3070, 3060, etc.)
- RTX 20 series (RTX 2080, 2070, 2060, etc.)
- GTX 16 series (GTX 1660, 1650, etc.)
- Older GTX series (support varies)

### Professional Series
- RTX Ada Generation (RTX 6000, A6000, etc.)
- Quadro RTX series
- Legacy Quadro series

### Data Center
- Tesla V100, P100, K80
- A100, H100 (newer architectures)

## Troubleshooting

### Common Issues

#### "This application is only supported on Windows"
- This error appears when running on non-Windows platforms
- NVIDIA driver management requires Windows-specific APIs
- Use a Windows 10/11 or Windows Server 2019/2022 system

#### "No NVIDIA devices found"
- Ensure NVIDIA GPU is properly installed
- Check Device Manager for hardware issues
- Verify NVIDIA drivers are installed

#### "Administrator privileges required"
- Run command prompt as Administrator
- Use "Run as administrator" option

#### "Download failed"
- Check internet connection
- Verify firewall settings
- Try again with `--verbose` flag for more details

#### "Installation failed"
- Ensure no other driver installers are running
- Disable antivirus temporarily
- Check available disk space

### Logging

Use the `--verbose` flag to enable detailed logging:

```bash
nvidiaget update --verbose
```

## Contributing

1. Fork the repository
2. Create a feature branch
3. Write tests for new functionality
4. Ensure all tests pass
5. Follow SOLID principles and existing code style
6. Submit a pull request

## License

This project is licensed under the MIT License - see the LICENSE file for details.

## Disclaimer

This tool is not affiliated with NVIDIA Corporation. It uses publicly available APIs and follows NVIDIA's driver distribution guidelines. Users are responsible for complying with NVIDIA's license terms and conditions.
