# Deployment Guide

This guide covers various deployment options for the Unused Code & File Reporter tool.

## Overview

The Unused Code & File Reporter can be deployed in multiple ways:

- **.NET Tool Distribution** - Installable via NuGet
- **Self-Contained Binaries** - Platform-specific executables
- **Docker Containers** - Containerized deployment
- **CI/CD Integration** - Automated deployment pipelines

## .NET Tool Distribution

### Global Installation
```bash
# Install from NuGet Gallery
dotnet tool install --global UnusedCodeAnalyzer

# Verify installation
unused-code --version
```

### Local Installation
```bash
# Create tool manifest
dotnet new tool-manifest

# Install locally
dotnet tool install UnusedCodeAnalyzer --local

# Run locally
dotnet unused-code analyze
```

### Custom Feed Installation
```bash
# Install from custom feed
dotnet tool install --global --add-source https://my-feed.example.com/v3/index.json UnusedCodeAnalyzer

# Install from local package
dotnet tool install --global --add-source ./artifacts/nuget UnusedCodeAnalyzer
```

## Self-Contained Binaries

### Building Binaries
```bash
# Build for current platform
./deployment/build/build.sh

# Build for specific platform
./deployment/build/build.sh --runtime win-x64 --tool

# Build for all platforms
./deployment/build/build.sh --all --package --tool
```

### Available Platforms
- **Windows**: `win-x64`
- **Linux**: `linux-x64`
- **macOS**: `osx-x64`, `osx-arm64`

### Binary Distribution Structure
```
artifacts/
├── win_x64/
│   ├── UnusedCodeAnalyzer.CLI.exe
│   ├── *.dll
│   └── ...
├── linux_x64/
│   ├── UnusedCodeAnalyzer.CLI
│   ├── *.dll
│   └── ...
└── osx_x64/
    ├── UnusedCodeAnalyzer.CLI
    ├── *.dll
    └── ...
```

## Docker Deployment

### Using Docker Hub Image
```bash
# Pull the latest image
docker pull unusedcodeanalyzer/unused-code-analyzer:latest

# Run analysis
docker run --rm \
  -v $(pwd):/workspace \
  -v $(pwd)/output:/output \
  unusedcodeanalyzer/unused-code-analyzer:latest \
  analyze /workspace/MySolution.sln --output json --output-dir /output
```

### Building Custom Docker Image
```bash
# Build the image
docker build -f deployment/docker/Dockerfile -t unused-code-analyzer:local .

# Run local image
docker run --rm -v $(pwd):/workspace unused-code-analyzer:local analyze /workspace
```

### Docker Compose
```bash
# Development environment
docker-compose --profile dev up

# Production environment
docker-compose --profile prod up

# Build environment
docker-compose --profile build up

# Example analysis
docker-compose --profile example up
```

### Docker Volumes
```bash
# Create persistent volumes
docker volume create unused-code-data
docker volume create unused-code-cache

# Run with persistent volumes
docker run --rm \
  -v unused-code-data:/data \
  -v unused-code-cache:/cache \
  -v $(pwd):/workspace \
  unusedcodeanalyzer/unused-code-analyzer:latest \
  analyze /workspace
```

## CI/CD Integration

### GitHub Actions
See [deployment/scripts/github-actions.yml](scripts/github-actions.yml) for a complete workflow.

### Azure DevOps Pipeline
```yaml
trigger:
- main

pool:
  vmImage: 'ubuntu-latest'

steps:
- task: UseDotNet@2
  inputs:
    packageType: 'sdk'
    version: '8.x'

- script: |
    ./deployment/build/build.sh --all --package --tool
  displayName: 'Build and Package'

- task: PublishBuildArtifacts@1
  inputs:
    pathToPublish: 'artifacts'
    artifactName: 'unused-code-analyzer'
```

### GitLab CI/CD
```yaml
stages:
  - build
  - test
  - deploy

build:
  stage: build
  image: mcr.microsoft.com/dotnet/sdk:8.0
  script:
    - ./deployment/build/build.sh --package --tool
  artifacts:
    paths:
      - artifacts/
    expire_in: 1 week

test:
  stage: test
  image: mcr.microsoft.com/dotnet/sdk:8.0
  script:
    - dotnet test --configuration Release --logger "trx;LogFileName=test_results.trx"
  artifacts:
    reports:
      junit: '**/TestResults/**/*.trx'

deploy:
  stage: deploy
  image: mcr.microsoft.com/dotnet/sdk:8.0
  script:
    - dotnet nuget push artifacts/nuget/*.nupkg --api-key $NUGET_API_KEY --source https://api.nuget.org/v3/index.json
  only:
    - tags
```

## NuGet Package Publishing

### Prerequisites
1. NuGet API key with push permissions
2. Valid package versioning
3. Package symbols (optional)

### Publishing Commands
```bash
# Pack the tool
dotnet pack src/UnusedCodeAnalyzer.CLI/UnusedCodeAnalyzer.CLI.csproj \
  --configuration Release \
  --output ./artifacts/nuget \
  -p:PackAsTool=true

# Publish to NuGet Gallery
dotnet nuget push artifacts/nuget/*.nupkg \
  --api-key YOUR_NUGET_API_KEY \
  --source https://api.nuget.org/v3/index.json

# Publish to custom feed
dotnet nuget push artifacts/nuget/*.nupkg \
  --api-key YOUR_FEED_API_KEY \
  --source https://my-feed.example.com/v3/index.json
```

### Version Management
```bash
# Set version in project file
dotnet build src/UnusedCodeAnalyzer.CLI/UnusedCodeAnalyzer.CLI.csproj \
  -p:Version=1.0.0

# Use Git version
VERSION=$(git describe --tags --abbrev=0)
dotnet pack -p:PackageVersion=$VERSION
```

## Configuration Management

### Environment Variables
```bash
# Configuration file location
export UNDODEFAULT_CONFIG_PATH="/path/to/.unusedignore"

# Output directory
export UNDODEFAULT_OUTPUT_DIR="/path/to/output"

# Cache directory
export UNDODEFAULT_CACHE_DIR="/path/to/cache"

# Memory limit (MB)
export UNDODEFAULT_MAX_MEMORY=2048

# Parallelism
export UNDODEFAULT_PARALLELISM=4
```

### Docker Environment
```yaml
version: '3.8'
services:
  unused-code-analyzer:
    image: unusedcodeanalyzer/unused-code-analyzer:latest
    environment:
      - UNDODEFAULT_CONFIG_PATH=/config/.unusedignore
      - UNDODEFAULT_OUTPUT_DIR=/output
      - UNDODEFAULT_CACHE_DIR=/cache
      - UNDODEFAULT_MAX_MEMORY=4096
    volumes:
      - ./config:/config:ro
      - ./output:/output:rw
      - cache-volume:/cache
```

### Kubernetes Deployment
```yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: unused-code-analyzer-config
data:
  .unusedignore: |
    # Custom ignore patterns
    **/*.generated.cs
    **/tests/**/*
---
apiVersion: batch/v1
kind: Job
metadata:
  name: unused-code-analysis
spec:
  template:
    spec:
      containers:
      - name: analyzer
        image: unusedcodeanalyzer/unused-code-analyzer:latest
        command:
        - "./UnusedCodeAnalyzer.CLI"
        - "analyze"
        - "/workspace"
        - "--output"
        - "json"
        env:
        - name: UNDODEFAULT_CONFIG_PATH
          value: "/config/.unusedignore"
        volumeMounts:
        - name: workspace
          mountPath: /workspace
        - name: config
          mountPath: /config
      volumes:
      - name: workspace
        persistentVolumeClaim:
          claimName: workspace-pvc
      - name: config
        configMap:
          name: unused-code-analyzer-config
      restartPolicy: Never
```

## Security Considerations

### Docker Security
```dockerfile
# Use non-root user
RUN addgroup -g 1001 -S appuser && \
    adduser -S appuser -u 1001 -G appuser
USER appuser

# Read-only filesystem where possible
RUN chown -R appuser:appuser /app
USER appuser

# Minimal Alpine base
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine
```

### CI/CD Security
```yaml
# Use protected secrets
- name: Publish to NuGet
  run: dotnet nuget push *.nupkg --api-key ${{ secrets.NUGET_API_KEY }}
  env:
    NUGET_API_KEY: ${{ secrets.NUGET_API_KEY }}

# Security scanning
- name: Run Trivy
  uses: aquasecurity/trivy-action@master
  with:
    scan-type: 'fs'
    scan-ref: '.'
```

### Container Scanning
```bash
# Scan with Trivy
trivy image unusedcodeanalyzer/unused-code-analyzer:latest

# Scan with Clair
clair-scanner unusedcodeanalyzer/unused-code-analyzer:latest
```

## Monitoring and Logging

### Application Logging
```bash
# Enable verbose logging
unused-code analyze --verbose

# Log to file
unused-code analyze --log-file /var/log/unused-code-analyzer.log
```

### Docker Logging
```bash
# JSON logging
docker run --log-driver json-file unusedcodeanalyzer/unused-code-analyzer:latest

# Fluentd integration
docker run --log-driver fluentd unusedcodeanalyzer/unused-code-analyzer:latest
```

### Prometheus Metrics (Future)
```yaml
# Add metrics endpoint
EXPOSE 9090
ENV PROMETHEUS_ENABLED=true
ENV PROMETHEUS_PORT=9090
```

## Troubleshooting

### Common Issues

#### Permission Errors
```bash
# Fix Docker permissions
sudo chown -R $USER:$USER ./artifacts

# Fix file permissions
chmod +x ./deployment/build/build.sh
```

#### Build Failures
```bash
# Clean build
./deployment/build/build.sh --clean

# Increase memory
./deployment/build/build.sh --verbose --configuration Debug

# Check .NET version
dotnet --version
```

#### Docker Issues
```bash
# Clear Docker cache
docker system prune -a

# Rebuild without cache
docker build --no-cache -f deployment/docker/Dockerfile .

# Check logs
docker logs unused-code-analyzer
```

### Support Channels
- 📖 [Documentation](../docs/)
- 🐛 [Issue Tracker](https://github.com/your-repo/unused-cs/issues)
- 💬 [Discussions](https://github.com/your-repo/unused-cs/discussions)
- 📧 [Email Support](mailto:support@example.com)

## Best Practices

### Version Management
- Use semantic versioning (SemVer)
- Tag releases in Git
- Maintain CHANGELOG.md
- Use Git version for pre-releases

### Release Process
1. Update version numbers
2. Run full test suite
3. Create release notes
4. Tag the release
5. Build and publish packages
6. Update documentation

### Infrastructure
- Use container orchestration for scale
- Implement health checks
- Monitor performance and usage
- Use automated backups
- Practice blue-green deployment

### Security
- Regular security scans
- Keep dependencies updated
- Use least privilege principle
- Implement rate limiting
- Monitor for suspicious activity