# Build script for Unused Code & File Reporter (PowerShell)
# Supports multiple platforms and configurations

param(
    [Parameter(Mandatory=$false)]
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",

    [Parameter(Mandatory=$false)]
    [string]$Framework = "net8.0",

    [Parameter(Mandatory=$false)]
    [ValidateSet("win-x64", "linux-x64", "osx-x64", "osx-arm64")]
    [string]$Runtime = "",

    [Parameter(Mandatory=$false)]
    [string]$OutputDirectory = "./artifacts",

    [Parameter(Mandatory=$false)]
    [switch]$Package,

    [Parameter(Mandatory=$false)]
    [switch]$Tool,

    [Parameter(Mandatory=$false)]
    [switch]$All,

    [Parameter(Mandatory=$false)]
    [switch]$Clean,

    [Parameter(Mandatory=$false)]
    [switch]$Verbose,

    [Parameter(Mandatory=$false)]
    [switch]$Help
)

# Configuration
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$ProjectRoot = Split-Path -Parent $ScriptDir
$SolutionFile = Join-Path $ProjectRoot "UnusedCodeAnalyzer.sln"
$ToolProject = Join-Path $ProjectRoot "src\UnusedCodeAnalyzer.CLI\UnusedCodeAnalyzer.CLI.csproj"

# Color output functions
function Write-Info {
    param([string]$Message)
    Write-Host "[INFO] $Message" -ForegroundColor Blue
}

function Write-Success {
    param([string]$Message)
    Write-Host "[SUCCESS] $Message" -ForegroundColor Green
}

function Write-Warning {
    param([string]$Message)
    Write-Host "[WARNING] $Message" -ForegroundColor Yellow
}

function Write-Error {
    param([string]$Message)
    Write-Host "[ERROR] $Message" -ForegroundColor Red
}

# Usage information
function Show-Usage {
    @"
Build script for Unused Code & File Reporter

PARAMETERS:
    -Configuration CONFIG    Build configuration (Debug|Release) [default: Release]
    -Framework FRAMEWORK   Target framework (net8.0) [default: net8.0]
    -Runtime RUNTIME        Target runtime (win-x64|linux-x64|osx-x64|osx-arm64)
    -OutputDirectory DIR    Output directory [default: ./artifacts]
    -Package                Create NuGet package
    -Tool                   Create .NET tool package
    -All                    Build for all supported runtimes
    -Clean                  Clean build artifacts first
    -Verbose                Verbose output
    -Help                   Show this help message

EXAMPLES:
    .\build.ps1                                    # Basic build for current platform
    .\build.ps1 -Configuration Release -Package     # Release build with NuGet package
    .\build.ps1 -Runtime win-x64 -Tool             # Build Windows tool package
    .\build.ps1 -All -Package -Tool                 # Build for all platforms with all packages
    .\build.ps1 -Configuration Debug -Verbose       # Debug build with verbose output

SUPPORTED RUNTIMES:
    win-x64      Windows x64
    linux-x64    Linux x64
    osx-x64      macOS x64
    osx-arm64    macOS ARM64

"@
}

# Parse parameters
if ($Help) {
    Show-Usage
    exit 0
}

# Set runtime if not specified (current platform)
if (-not $Runtime -and -not $All) {
    $Runtime = "win-x64"
}

# Build verbosity flag
$VerbosityFlag = if ($Verbose) { "--verbosity normal" } else { "--verbosity minimal" }

# Create output directory
if (-not (Test-Path $OutputDirectory)) {
    New-Item -ItemType Directory -Path $OutputDirectory | Out-Null
}

# Clean build if requested
if ($Clean) {
    Write-Info "Cleaning build artifacts..."
    dotnet clean $SolutionFile $VerbosityFlag
    if (Test-Path $OutputDirectory) {
        Remove-Item "$OutputDirectory\*" -Recurse -Force
    }
    Write-Success "Clean completed"
}

# Function to build for a specific runtime
function Build-Runtime {
    param([string]$TargetRuntime)

    $runtimeName = $TargetRuntime.Replace('-', '_')
    Write-Info "Building for $TargetRuntime..."

    $outputPath = Join-Path $OutputDirectory $runtimeName

    $buildArgs = @(
        "publish",
        $ToolProject,
        "--configuration", $Configuration,
        "--framework", $Framework,
        "--runtime", $TargetRuntime,
        "--self-contained", "true",
        "--output", $outputPath,
        $VerbosityFlag
    )

    if ($Verbose) {
        Write-Info "Build command: dotnet $($buildArgs -join ' ')"
    }

    try {
        & dotnet $buildArgs
        if ($LASTEXITCODE -eq 0) {
            Write-Success "Build completed for $TargetRuntime"

            # Create archive
            Push-Location $OutputDirectory
            $archiveName = "unused-code-analyzer-$runtimeName"

            if ($TargetRuntime -like "win-*") {
                if (Get-Command "zip" -ErrorAction SilentlyContinue) {
                    zip -r "$archiveName.zip" "$runtimeName\"
                    Write-Success "Created $archiveName.zip"
                }
            } else {
                if (Get-Command "tar" -ErrorAction SilentlyContinue) {
                    tar -czf "$archiveName.tar.gz" "$runtimeName/"
                    Write-Success "Created $archiveName.tar.gz"
                }
            }
            Pop-Location
        } else {
            Write-Error "Build failed for $TargetRuntime"
            return $false
        }
    } catch {
        Write-Error "Build failed for $TargetRuntime`: $_"
        return $false
    }

    return $true
}

# Function to create NuGet package
function Create-NuGetPackage {
    Write-Info "Creating NuGet package..."

    $packageArgs = @(
        "pack",
        $ToolProject,
        "--configuration", $Configuration,
        "--output", (Join-Path $OutputDirectory "nuget"),
        $VerbosityFlag,
        "--no-build"
    )

    $nugetDir = Join-Path $OutputDirectory "nuget"
    if (-not (Test-Path $nugetDir)) {
        New-Item -ItemType Directory -Path $nugetDir | Out-Null
    }

    try {
        & dotnet $packageArgs
        if ($LASTEXITCODE -eq 0) {
            Write-Success "NuGet package created in $nugetDir"
        } else {
            Write-Error "Failed to create NuGet package"
            return $false
        }
    } catch {
        Write-Error "Failed to create NuGet package`: $_"
        return $false
    }

    return $true
}

# Function to create .NET tool package
function Create-ToolPackage {
    Write-Info "Creating .NET tool package..."

    # Create a tool-specific csproj for packaging
    $toolCsproj = Join-Path $OutputDirectory "UnusedCodeAnalyzer.Tool.csproj"

    $version = & git describe --tags --abbrev=0 2>$null
    if (-not $version) { $version = "1.0.0" }

    $csprojContent = @"
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <PackAsTool>true</PackAsTool>
    <ToolCommandName>unused-code</ToolCommandName>
    <PackageId>UnusedCodeAnalyzer</PackageId>
    <PackageVersion>$version</PackageVersion>
    <Authors>Unused Code Analyzer Team</Authors>
    <Description>A comprehensive .NET CLI tool that analyzes entire solutions to identify unused code and files with accuracy and safety in mind.</Description>
    <PackageTags>dotnet;tool;static-analysis;unused-code;code-quality;refactoring</PackageTags>
    <PackageProjectUrl>https://github.com/your-repo/unused-cs</PackageProjectUrl>
    <RepositoryUrl>https://github.com/your-repo/unused-cs</RepositoryUrl>
    <RepositoryType>git</RepositoryType>
    <LicenseExpression>MIT</LicenseExpression>
    <Copyright>Copyright $(Get-Date -Format yyyy)</Copyright>
    <PackageReadmeFile>docs/README.md</PackageReadmeFile>
    <PackageIcon>icon.png</PackageIcon>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="../src/UnusedCodeAnalyzer.CLI/UnusedCodeAnalyzer.CLI.csproj" />
  </ItemGroup>

  <ItemGroup>
    <None Include="../docs/README.md" Pack="true" PackagePath="/" />
    <None Include="../docs/LICENSE" Pack="true" PackagePath="/" />
  </ItemGroup>

</Project>
"@

    Set-Content -Path $toolCsproj -Value $csprojContent

    $packArgs = @(
        "pack", $toolCsproj,
        "--configuration", $Configuration,
        "--output", (Join-Path $OutputDirectory "nuget"),
        $VerbosityFlag
    )

    try {
        & dotnet $packArgs
        if ($LASTEXITCODE -eq 0) {
            Write-Success ".NET tool package created in $nugetDir"
        } else {
            Write-Error "Failed to create .NET tool package"
            return $false
        }
    } catch {
        Write-Error "Failed to create .NET tool package`: $_"
        return $false
    } finally {
        # Clean up temporary csproj
        if (Test-Path $toolCsproj) {
            Remove-Item $toolCsproj -Force
        }
    }

    return $true
}

# Main build process
Write-Info "Starting build process..."
Write-Info "Configuration: $Configuration"
Write-Info "Framework: $Framework"
Write-Info "Output Directory: $OutputDirectory"

# Restore packages
Write-Info "Restoring NuGet packages..."
try {
    & dotnet restore $SolutionFile $VerbosityFlag
    if ($LASTEXITCODE -eq 0) {
        Write-Success "Package restore completed"
    } else {
        Write-Error "Package restore failed"
        exit 1
    }
} catch {
    Write-Error "Package restore failed`: $_"
    exit 1
}

# Build solution
Write-Info "Building solution..."
try {
    & dotnet build $SolutionFile --configuration $Configuration $VerbosityFlag --no-restore
    if ($LASTEXITCODE -eq 0) {
        Write-Success "Solution build completed"
    } else {
        Write-Error "Solution build failed"
        exit 1
    }
} catch {
    Write-Error "Solution build failed`: $_"
    exit 1
}

# Run tests
Write-Info "Running tests..."
try {
    & dotnet test $SolutionFile --configuration $Configuration $VerbosityFlag --no-build --logger "console;verbosity=normal"
    if ($LASTEXITCODE -eq 0) {
        Write-Success "All tests passed"
    } else {
        Write-Warning "Some tests failed or were skipped"
    }
} catch {
    Write-Warning "Test execution failed`: $_"
}

# Build for specific runtime or all runtimes
if ($All) {
    Write-Info "Building for all supported runtimes..."
    $runtimes = @("win-x64", "linux-x64", "osx-x64", "osx-arm64")

    foreach ($runtime in $runtimes) {
        if (-not (Build-Runtime $runtime)) {
            Write-Error "Build failed for runtime: $runtime"
            exit 1
        }
    }
} elseif ($Runtime) {
    if (-not (Build-Runtime $Runtime)) {
        Write-Error "Build failed for runtime: $Runtime"
        exit 1
    }
}

# Create packages if requested
if ($Package) {
    if (-not (Create-NuGetPackage)) {
        Write-Error "NuGet package creation failed"
        exit 1
    }
}

if ($Tool) {
    if (-not (Create-ToolPackage)) {
        Write-Error ".NET tool package creation failed"
        exit 1
    }
}

# Display build summary
Write-Success "Build process completed successfully!"

Write-Host ""
Write-Host "📦 Build Summary:"
Write-Host "Configuration: $Configuration"
Write-Host "Framework: $Framework"
Write-Host "Output Directory: $OutputDirectory"
Write-Host ""

if ($Runtime) {
    Write-Host "🎯 Runtime: $Runtime"
}

if ($All) {
    Write-Host "🌐 Built for all runtimes"
}

if ($Package) {
    Write-Host "📦 NuGet package created"
}

if ($Tool) {
    Write-Host "🔧 .NET tool package created"
}

Write-Host ""
Write-Host "📁 Output files:"
Get-ChildItem -Path $OutputDirectory -Filter "*.nupkg" -Recurse | ForEach-Object { Write-Host "  $($_.FullName)" }
Get-ChildItem -Path $OutputDirectory -Filter "*.zip" -Recurse | ForEach-Object { Write-Host "  $($_.FullName)" }
Get-ChildItem -Path $OutputDirectory -Filter "*.tar.gz" -Recurse | ForEach-Object { Write-Host "  $($_.FullName)" }

Write-Host ""
Write-Host "🚀 Next steps:"
if ($Tool) {
    Write-Host "• Install as global tool: dotnet tool install --global --add-source $OutputDirectory/nuget UnusedCodeAnalyzer"
    Write-Host "• Install as local tool: dotnet tool install --local --add-source $OutputDirectory/nuget UnusedCodeAnalyzer"
}

if ($Runtime -or $All) {
    Write-Host "• Self-contained binaries are available in: $OutputDirectory"
}

Write-Success "Build script completed successfully!"