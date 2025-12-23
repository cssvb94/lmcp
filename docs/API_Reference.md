# API Reference

## Agent API

### Handshake

#### Initiate Handshake
`POST /api/agent/handshake/initiate`

Initiates the handshake process. No authentication required.

| Parameter | Type | Description |
|-----------|------|-------------|
| identity | AgentIdentity | Identity of the requesting agent. |
| capabilities | AgentCapabilities | Capabilities offered by the agent. |
| desiredProtocols | List<string> | Preferred protocols (e.g., "mcp"). |

**Returns**: `AgentHandshakeResponse` containing session ID and JWT token.

#### Validate Capabilities
`POST /api/agent/handshake/validate-capabilities`

Checks if the server accepts the provided capabilities.

### Registry

#### Register Agent
`POST /api/agent/registry/register`

Registers the agent with the server. Requires Authentication.

#### Get Agents
`GET /api/agent/registry/list`

Lists all registered agents.

#### Get Agent
`GET /api/agent/registry/{agentId}`

Gets details of a specific agent.

#### Update Status
`POST /api/agent/registry/status`

Updates the agent's status (Online, Busy, Offline).

| Status | Description |
|--------|-------------|
| Offline | Agent is not connected. |
| Online | Agent is ready for tasks. |
| Busy | Agent is currently executing a task. |
| Error | Agent is in an error state. |

#### Update Health
`POST /api/agent/registry/health`

Updates health metrics for the agent.

#### Unregister
`DELETE /api/agent/registry/{agentId}`

Removes the agent from the registry.

## Models

### AgentIdentity
- `Id`: string
- `Name`: string
- `Version`: string
- `Provider`: string
- `AuthType`: string (e.g., "None", "Token", "ApiKey")

### AgentCapabilities
- `SupportedProtocols`: List<string>
- `Tools`: List<string> (Tool names)
- `Resources`: List<string>
- `Prompts`: List<string>
