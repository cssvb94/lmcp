# LMCP - Language Model Code Processing MCP Server

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![.NET](https://img.shields.io/badge/.NET-10.0-blue.svg)](https://dotnet.microsoft.com/)

A production-ready MCP server providing project-agnostic development tools with semantic memory, code analysis, security scanning, and AI agent integration.

## Table of Contents

- [Quick Start](#quick-start)
- [Project Purpose & Features](#project-purpose--features)
- [Architecture Overview](#architecture-overview)
- [Prerequisites](#prerequisites)
- [Installation & Setup](#installation--setup)
- [Usage](#usage)
- [API Reference Summary](#api-reference-summary)
- [Development](#development)
- [Configuration](#configuration)
- [License](#license)

## Quick Start

1. **Install .NET 10.0 SDK**
2. **Clone and build:**
   ```bash
   git clone https://github.com/username/lmcp.git
   cd lmcp
   dotnet build
   ```
3. **Run the server:**
   ```bash
   dotnet run --project src/LMCP.Server
   ```
4. **Test with CLI:**
   ```bash
   dotnet run --project src/LMCP.Client.CLI memo add --content "Hello World"
   ```

## Project Purpose & Features

LMCP (Language Model Code Processing) is a comprehensive MCP server designed to enhance language model capabilities for software development tasks. It provides a standardized interface for various development tools while maintaining complete project isolation and semantic memory management.

### Key Features

- **19+ MCP Tools**: Comprehensive set of development tools including code analysis, security scanning, text manipulation, and project management
- **Project-Agnostic Architecture**: Complete isolation between projects with per-project memory storage
- **Semantic Memory System**: AI-powered memory management with embeddings and relevance scoring
- **Code Analysis Integration**: Built-in Roslynator and JetBrains tools support
- **Security Scanning**: OWASP, secrets detection, NuGet security analysis
- **AI Agent Integration**: Handshake protocol for external agent registration
- **Multi-Language Support**: Detection and support for .NET, Node.js, Python, Go, Rust, Java, PHP, Ruby, Swift projects

### Use Cases

- Development assistance and code review
- Automated code analysis and refactoring
- Project documentation and knowledge management
- Security vulnerability scanning
- Performance profiling and optimization
- Architecture compliance checking

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────┐
│                    LMCP Architecture                        │
│                                                            │
│  ┌─────────────┐    ┌─────────────┐    ┌─────────────┐     │
│  │   LMCP.Core │◄──►│ LMCP.Server │◄──►│ LMCP.Client │     │
│  │   (Models,  │    │   (MCP API, │    │     (CLI    │     │
│  │  Utilities) │    │   Tools)    │    │   Tools)    │     │
│  └─────────────┘    └─────────────┘    └─────────────┘     │
│                                                            │
│  Memory System:                                           │
│  ┌─────────────────────────────────────────────────────┐   │
│  │ Project A (/path/to/projectA/memos/)              │   │
│  │ ├── index.json                                     │   │
│  │ └── entries/                                        │   │
│  │                                                     │   │
│  │ Project B (/path/to/projectB/memos/)              │   │
│  │ ├── index.json                                     │   │
│  │ └── entries/                                        │   │
│  └─────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────┘
```

### Components

- **LMCP.Core**: Shared models, utilities, and base classes including `ToolResult` for standardized responses
- **LMCP.Server**: ASP.NET Core web server implementing MCP protocol with 19+ tools
- **LMCP.Client.CLI**: Command-line interface for testing and interacting with MCP tools

### MCP Tool Flow

```
Client Request → MCP Server → Tool Execution → ToolResult Response
                       │
                       ▼
               Project Detection
                       │
                       ▼
             Per-Project Context
```

### Technologies

- **Protocol**: MCP v2025-06-18 with official C# SDK
- **Framework**: ASP.NET Core Web API
- **Language**: C# 10.0 with .NET 10.0
- **Memory**: JSON-based storage with Ollama embeddings
- **Analysis**: Roslynator CLI integration
- **Security**: JWT authentication for agent integration

## Prerequisites

### Required
- **.NET 10.0 SDK** - Download from [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/10.0)

### Optional Tools
- **Ollama** - For semantic embeddings (default: nomic-embed-text model)
- **Roslynator CLI** - For advanced code analysis (`dotnet tool install -g roslynator.dotnet.cli`)
- **JetBrains Tools** - For additional code analysis (`dotnet tool install -g JetBrains.ReSharper.GlobalTools`)

### Supported Operating Systems
- Windows 10+ (x64)
- macOS 11+ (Intel/Apple Silicon)
- Linux (Ubuntu 18.04+, CentOS 7+, Debian 9+)

## Installation & Setup

### 1. Clone Repository
```bash
git clone https://github.com/username/lmcp.git
cd lmcp
```

### 2. Build Solution
```bash
dotnet build
```

### 3. Configure (Optional)

The server runs with sensible defaults. For custom configuration, edit `src/LMCP.Server/appsettings.json`:

```json
{
  "McpServer": {
    "Name": "LMCP Server",
    "Version": "1.0.0"
  },
  "Memory": {
    "Ollama": {
      "Endpoint": "http://localhost:11434",
      "EmbeddingModel": "nomic-embed-text"
    }
  }
}
```

### 4. Optional Tool Setup

#### Ollama Setup
```bash
# Install Ollama
curl -fsSL https://ollama.com/install.sh | sh

# Pull embedding model
ollama pull nomic-embed-text
```

#### Roslynator Setup
```bash
dotnet tool install -g roslynator.dotnet.cli
```

## Usage

### Starting the Server

```bash
cd lmcp
dotnet run --project src/LMCP.Server
```

The server will start on `http://localhost:5000` with MCP SSE endpoint at `/sse`.

### CLI Client Usage

The CLI client provides commands for all MCP tools:

```bash
# List available tools
dotnet run --project src/LMCP.Client.CLI list

# Add a memo
dotnet run --project src/LMCP.Client.CLI memo add --content "Important note" --tags "project.architecture"

# Search memos
dotnet run --project src/LMCP.Client.CLI memo search --query "architecture"

# Run code analysis
dotnet run --project src/LMCP.Client.CLI roslynator analyze --path /path/to/project

# Security scanning
dotnet run --project src/LMCP.Client.CLI owasp-security scan --path /path/to/project
```

### MCP Integration

LMCP implements the Model Context Protocol (MCP) v2025-06-18. Connect any MCP-compatible client to the SSE endpoint at `http://localhost:5000/sse`.

### Agent Integration

External agents can integrate using the AI Handshake Protocol:

```bash
# Initiate handshake
curl -X POST http://localhost:5000/api/agent/handshake/initiate \
  -H "Content-Type: application/json" \
  -d '{"identity": {"name": "MyAgent"}, "capabilities": {"tools": ["code_review"]}}'
```

## API Reference Summary

### Health Endpoint
- **GET /health** - Server status and Roslynator workspace information

### Agent API
- **POST /api/agent/handshake/initiate** - Start agent handshake
- **POST /api/agent/registry/register** - Register agent
- **GET /api/agent/registry/list** - List registered agents
- **POST /api/agent/registry/status** - Update agent status

### MCP Endpoints
- **GET /sse** - Server-Sent Events for MCP protocol
- **POST /mcp** - MCP tool execution (handled by SDK)

## Development

### Project Structure
```
lmcp/
├── src/
│   ├── LMCP.Core/           # Shared models and utilities
│   ├── LMCP.Server/         # MCP server implementation
│   └── LMCP.Client.CLI/     # Command-line interface
├── tests/                   # Unit and integration tests
├── docs/                    # Documentation
└── lmcp.sln               # Solution file
```

### Building and Testing

```bash
# Build all projects
dotnet build

# Run tests
dotnet test

# Run specific test project
dotnet test tests/LMCP.Server.Tests
```

### Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests for new functionality
5. Ensure all tests pass
6. Submit a pull request

## Configuration

### Key Configuration Options

| Setting | Description | Default |
|---------|-------------|---------|
| `McpServer.ProtocolVersion` | MCP protocol version | `2025-06-18` |
| `Memory.Ollama.Endpoint` | Ollama service URL | `http://localhost:11434` |
| `Memory.Search.DefaultLimit` | Default search results | `10` |
| `Roslynator.Timeout` | Analysis timeout | `00:05:00` |

### Environment Variables

- `ASPNETCORE_ENVIRONMENT` - Set to `Development` for debug logging
- `OLLAMA_ENDPOINT` - Override Ollama endpoint URL
- `LMCP_PROJECT_ROOT` - Default project root for CLI operations

## License

MIT License

Copyright (c) 2025 Noen Dex

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.

---

For detailed API documentation, see [API_Reference.md](docs/API_Reference.md) and [AgentIntegrationGuide.md](docs/AgentIntegrationGuide.md).