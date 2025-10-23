#!/bin/bash

# Build script for Unused Code & File Reporter
# Supports multiple platforms and configurations

set -e

# Configuration
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(dirname "$SCRIPT_DIR")"
SOLUTION_FILE="$PROJECT_ROOT/UnusedCodeAnalyzer.sln"
TOOL_PROJECT="$PROJECT_ROOT/src/UnusedCodeAnalyzer.CLI/UnusedCodeAnalyzer.CLI.csproj"

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Logging functions
log_info() {
    echo -e "${BLUE}[INFO]${NC} $1"
}

log_success() {
    echo -e "${GREEN}[SUCCESS]${NC} $1"
}

log_warning() {
    echo -e "${YELLOW}[WARNING]${NC} $1"
}

log_error() {
    echo -e "${RED}[ERROR]${NC} $1"
}

# Usage information
usage() {
    cat << EOF
Usage: $0 [OPTIONS]

Build script for Unused Code & File Reporter

OPTIONS:
    -c, --configuration CONFIG    Build configuration (Debug|Release) [default: Release]
    -f, --framework FRAMEWORK   Target framework (net8.0) [default: net8.0]
    -r, --runtime RUNTIME        Target runtime (win-x64|linux-x64|osx-x64|osx-arm64)
    -o, --output DIRECTORY      Output directory [default: ./artifacts]
    -p, --package                Create NuGet package
    -t, --tool                   Create .NET tool package
    -a, --all                    Build for all supported runtimes
    -c, --clean                  Clean build artifacts first
    -v, --verbose                Verbose output
    -h, --help                   Show this help message

EXAMPLES:
    $0                                    # Basic build for current platform
    $0 -c Release -p                      # Release build with NuGet package
    $0 -r win-x64 -t                     # Build Windows tool package
    $0 -a -p -t                         # Build for all platforms with all packages
    $0 -c Debug -v                        # Debug build with verbose output

SUPPORTED RUNTIMES:
    win-x64      Windows x64
    linux-x64    Linux x64
    osx-x64      macOS x64
    osx-arm64    macOS ARM64

EOF
}

# Parse command line arguments
CONFIGURATION="Release"
FRAMEWORK="net8.0"
RUNTIME=""
OUTPUT_DIR="./artifacts"
CREATE_PACKAGE=false
CREATE_TOOL=false
BUILD_ALL=false
CLEAN_BUILD=false
VERBOSE=false

while [[ $# -gt 0 ]]; do
    case $1 in
        -c|--configuration)
            CONFIGURATION="$2"
            shift 2
            ;;
        -f|--framework)
            FRAMEWORK="$2"
            shift 2
            ;;
        -r|--runtime)
            RUNTIME="$2"
            shift 2
            ;;
        -o|--output)
            OUTPUT_DIR="$2"
            shift 2
            ;;
        -p|--package)
            CREATE_PACKAGE=true
            shift
            ;;
        -t|--tool)
            CREATE_TOOL=true
            shift
            ;;
        -a|--all)
            BUILD_ALL=true
            shift
            ;;
        --clean)
            CLEAN_BUILD=true
            shift
            ;;
        -v|--verbose)
            VERBOSE=true
            shift
            ;;
        -h|--help)
            usage
            exit 0
            ;;
        *)
            log_error "Unknown option: $1"
            usage
            exit 1
            ;;
    esac
done

# Validate configuration
if [[ "$CONFIGURATION" != "Debug" && "$CONFIGURATION" != "Release" ]]; then
    log_error "Invalid configuration: $CONFIGURATION. Must be Debug or Release."
    exit 1
fi

# Set runtime if not specified (current platform)
if [[ -z "$RUNTIME" && -z "$BUILD_ALL" ]]; then
    case "$(uname -s)" in
        Linux*)     RUNTIME="linux-x64" ;;
        Darwin*)    RUNTIME="osx-x64" ;;
        CYGWIN*|MINGW*|MSYS*) RUNTIME="win-x64" ;;
        *)          log_error "Unsupported platform. Specify runtime with -r option."; exit 1 ;;
    esac
fi

# Build verbosity flag
VERBOSITY_FLAG=""
if [[ "$VERBOSE" == "true" ]]; then
    VERBOSITY_FLAG="--verbosity normal"
else
    VERBOSITY_FLAG="--verbosity minimal"
fi

# Create output directory
mkdir -p "$OUTPUT_DIR"

# Clean build if requested
if [[ "$CLEAN_BUILD" == "true" ]]; then
    log_info "Cleaning build artifacts..."
    dotnet clean "$SOLUTION_FILE" $VERBOSITY_FLAG
    if [[ -d "$OUTPUT_DIR" ]]; then
        rm -rf "$OUTPUT_DIR"/*
    fi
    log_success "Clean completed"
fi

# Function to build for a specific runtime
build_runtime() {
    local target_runtime="$1"
    local runtime_name=$(echo "$target_runtime" | tr '-' '_')

    log_info "Building for $target_runtime..."

    local build_args=(
        "publish"
        "$TOOL_PROJECT"
        "--configuration" "$CONFIGURATION"
        "--framework" "$FRAMEWORK"
        "--runtime" "$target_runtime"
        "--self-contained" "true"
        "--output" "$OUTPUT_DIR/$runtime_name"
        $VERBOSITY_FLAG
    )

    if [[ "$VERBOSE" == "true" ]]; then
        log_info "Build command: dotnet ${build_args[*]}"
    fi

    if dotnet "${build_args[@]}"; then
        log_success "Build completed for $target_runtime"

        # Create archive
        cd "$OUTPUT_DIR"
        local archive_name="unused-code-analyzer-$runtime_name"

        case "$target_runtime" in
            win-*)
                if command -v zip >/dev/null 2>&1; then
                    zip -r "$archive_name.zip" "$runtime_name/"
                    log_success "Created $archive_name.zip"
                fi
                ;;
            *)
                if command -v tar >/dev/null 2>&1; then
                    tar -czf "$archive_name.tar.gz" "$runtime_name/"
                    log_success "Created $archive_name.tar.gz"
                fi
                ;;
        esac

        cd "$PROJECT_ROOT"
    else
        log_error "Build failed for $target_runtime"
        return 1
    fi
}

# Function to create NuGet package
create_nuget_package() {
    log_info "Creating NuGet package..."

    local package_args=(
        "pack"
        "$TOOL_PROJECT"
        "--configuration" "$CONFIGURATION"
        "--output" "$OUTPUT_DIR/nuget"
        $VERBOSITY_FLAG
        "--no-build"
    )

    mkdir -p "$OUTPUT_DIR/nuget"

    if dotnet "${package_args[@]}"; then
        log_success "NuGet package created in $OUTPUT_DIR/nuget"
    else
        log_error "Failed to create NuGet package"
        return 1
    fi
}

# Function to create .NET tool package
create_tool_package() {
    log_info "Creating .NET tool package..."

    # Create a tool-specific csproj for packaging
    local tool_csproj="$OUTPUT_DIR/UnusedCodeAnalyzer.Tool.csproj"

    cat > "$tool_csproj" << EOF
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <PackAsTool>true</PackAsTool>
    <ToolCommandName>unused-code</ToolCommandName>
    <PackageId>UnusedCodeAnalyzer</PackageId>
    <PackageVersion>$(git describe --tags --abbrev=0 2>/dev/null || echo "1.0.0")</PackageVersion>
    <Authors>Unused Code Analyzer Team</Authors>
    <Description>A comprehensive .NET CLI tool that analyzes entire solutions to identify unused code and files with accuracy and safety in mind.</Description>
    <PackageTags>dotnet;tool;static-analysis;unused-code;code-quality;refactoring</PackageTags>
    <PackageProjectUrl>https://github.com/your-repo/unused-cs</PackageProjectUrl>
    <RepositoryUrl>https://github.com/your-repo/unused-cs</RepositoryUrl>
    <RepositoryType>git</RepositoryType>
    <LicenseExpression>MIT</LicenseExpression>
    <Copyright>Copyright $(date +%Y)</Copyright>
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
EOF

    local pack_args=(
        "pack" "$tool_csproj"
        "--configuration" "$CONFIGURATION"
        "--output" "$OUTPUT_DIR/nuget"
        $VERBOSITY_FLAG
    )

    if dotnet "${pack_args[@]}"; then
        log_success ".NET tool package created in $OUTPUT_DIR/nuget"

        # Clean up temporary csproj
        rm -f "$tool_csproj"
    else
        log_error "Failed to create .NET tool package"
        return 1
    fi
}

# Main build process
log_info "Starting build process..."
log_info "Configuration: $CONFIGURATION"
log_info "Framework: $FRAMEWORK"
log_info "Output Directory: $OUTPUT_DIR"

# Restore packages
log_info "Restoring NuGet packages..."
if dotnet restore "$SOLUTION_FILE" $VERBOSITY_FLAG; then
    log_success "Package restore completed"
else
    log_error "Package restore failed"
    exit 1
fi

# Build solution
log_info "Building solution..."
if dotnet build "$SOLUTION_FILE" --configuration "$CONFIGURATION" $VERBOSITY_FLAG --no-restore; then
    log_success "Solution build completed"
else
    log_error "Solution build failed"
    exit 1
fi

# Run tests
log_info "Running tests..."
if dotnet test "$SOLUTION_FILE" --configuration "$CONFIGURATION" $VERBOSITY_FLAG --no-build --logger "console;verbosity=normal"; then
    log_success "All tests passed"
else
    log_warning "Some tests failed or were skipped"
fi

# Build for specific runtime or all runtimes
if [[ "$BUILD_ALL" == "true" ]]; then
    log_info "Building for all supported runtimes..."
    runtimes=("win-x64" "linux-x64" "osx-x64" "osx-arm64")

    for runtime in "${runtimes[@]}"; do
        if ! build_runtime "$runtime"; then
            log_error "Build failed for runtime: $runtime"
            exit 1
        fi
    done
elif [[ -n "$RUNTIME" ]]; then
    if ! build_runtime "$RUNTIME"; then
        log_error "Build failed for runtime: $RUNTIME"
        exit 1
    fi
fi

# Create packages if requested
if [[ "$CREATE_PACKAGE" == "true" ]]; then
    if ! create_nuget_package; then
        log_error "NuGet package creation failed"
        exit 1
    fi
fi

if [[ "$CREATE_TOOL" == "true" ]]; then
    if ! create_tool_package; then
        log_error ".NET tool package creation failed"
        exit 1
    fi
fi

# Display build summary
log_success "Build process completed successfully!"

echo
echo "📦 Build Summary:"
echo "Configuration: $CONFIGURATION"
echo "Framework: $FRAMEWORK"
echo "Output Directory: $OUTPUT_DIR"
echo

if [[ -n "$RUNTIME" ]]; then
    echo "🎯 Runtime: $RUNTIME"
fi

if [[ "$BUILD_ALL" == "true" ]]; then
    echo "🌐 Built for all runtimes"
fi

if [[ "$CREATE_PACKAGE" == "true" ]]; then
    echo "📦 NuGet package created"
fi

if [[ "$CREATE_TOOL" == "true" ]]; then
    echo "🔧 .NET tool package created"
fi

echo
echo "📁 Output files:"
find "$OUTPUT_DIR" -type f -name "*.nupkg" -o -name "*.zip" -o -name "*.tar.gz" | sort

echo
echo "🚀 Next steps:"
if [[ "$CREATE_TOOL" == "true" ]]; then
    echo "• Install as global tool: dotnet tool install --global --add-source $OUTPUT_DIR/nuget UnusedCodeAnalyzer"
    echo "• Install as local tool: dotnet tool install --local --add-source $OUTPUT_DIR/nuget UnusedCodeAnalyzer"
fi

if [[ -n "$RUNTIME" || "$BUILD_ALL" == "true" ]]; then
    echo "• Self-contained binaries are available in: $OUTPUT_DIR"
fi

log_success "Build script completed successfully!"