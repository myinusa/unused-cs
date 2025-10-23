# Multi-stage Dockerfile for Unused Code & File Reporter
# Supports both runtime images and build images

# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build
WORKDIR /src

# Install build dependencies
RUN apk add --no-cache git

# Copy csproj and restore dependencies
COPY ["src/UnusedCodeAnalyzer.Common/UnusedCodeAnalyzer.Common.csproj", "src/UnusedCodeAnalyzer.Common/"]
COPY ["src/UnusedCodeAnalyzer.Core/UnusedCodeAnalyzer.Core.csproj", "src/UnusedCodeAnalyzer.Core/"]
COPY ["src/UnusedCodeAnalyzer.CLI/UnusedCodeAnalyzer.CLI.csproj", "src/UnusedCodeAnalyzer.CLI/"]

RUN dotnet restore "src/UnusedCodeAnalyzer.CLI/UnusedCodeAnalyzer.CLI.csproj"

# Copy the rest of the source files
COPY . .

# Build and publish the app
WORKDIR "/src/src/UnusedCodeAnalyzer.CLI"
RUN dotnet publish "UnusedCodeAnalyzer.CLI.csproj" \
    --configuration Release \
    --runtime linux-x64 \
    --self-contained true \
    --output /app/publish \
    -p:PublishTrimmed=true \
    -p:PublishSingleFile=true \
    --property:IncludeNativeLibrariesForSelfExtract=true

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS runtime

# Install runtime dependencies
RUN apk add --no-cache \
    icu-libs \
    curl \
    && rm -rf /var/cache/apk/*

# Create non-root user
RUN addgroup -g 1001 -S appuser && \
    adduser -S appuser -u 1001 -G appuser

WORKDIR /app

# Copy the published app
COPY --from=build /app/publish .

# Create volume for data
VOLUME ["/data"]

# Environment variables
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=true \
    UNDODEFAULT_CONFIG_PATH="/data/.unusedignore" \
    UNDODEFAULT_OUTPUT_DIR="/data/reports" \
    UNDODEFAULT_CACHE_DIR="/data/cache"

# Expose port for potential web interface
EXPOSE 8080

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

# Set permissions
RUN chown -R appuser:appuser /app
USER appuser

# Entrypoint
ENTRYPOINT ["./UnusedCodeAnalyzer.CLI"]

# Default command shows help
CMD ["--help"]

# Labels
LABEL maintainer="Unused Code Analyzer Team" \
      version="1.0.0" \
      description="A comprehensive .NET CLI tool that analyzes entire solutions to identify unused code and files" \
      org.opencontainers.image.title="Unused Code Analyzer" \
      org.opencontainers.image.description="A comprehensive .NET CLI tool that analyzes entire solutions to identify unused code and files" \
      org.opencontainers.image.version="1.0.0" \
      org.opencontainers.image.vendor="Unused Code Analyzer Team" \
      org.opencontainers.image.licenses="MIT" \
      org.opencontainers.image.source="https://github.com/your-repo/unused-cs" \
      org.opencontainers.image.documentation="https://github.com/your-repo/unused-cs/docs"