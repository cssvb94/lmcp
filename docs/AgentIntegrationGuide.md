# Agent Integration Guide

This guide describes how to integrate external agents with the LMCP Server using the AI Handshake Protocol.

## Protocol Overview

The AI Handshake Protocol allows agents to:
1. **Discover** the LMCP server.
2. **Authenticate** using a secure token exchange.
3. **Register** their capabilities.
4. **Negotiate** communication protocols (MCP, A2A).
5. **Maintain** a session via heartbeats.

## Handshake Flow

### 1. Initiate Handshake via HTTP

Agents must initiate a handshake by sending a POST request to the server.

**Endpoint**: `POST /api/agent/handshake/initiate`
**Content-Type**: `application/json`

**Request Body**:
```json
{
  "identity": {
    "id": "my-agent-123",
    "name": "My Capability Agent",
    "version": "1.0.0",
    "provider": "MyCompany",
    "description": "An agent that provides specialized coding capabilities."
  },
  "capabilities": {
    "supportedProtocols": ["mcp", "http"],
    "tools": ["code_review", "refactor"],
    "models": ["gpt-4"]
  },
  "desiredProtocols": ["mcp"],
  "nonce": "random-string-123"
}
```

**Response**:
```json
{
  "sessionId": "session-xyz-789",
  "token": "eyJhbGciOiJIUzI1Ni...",
  "serverPublicKey": "...",
  "negotiatedProtocol": "mcp",
  "expiration": "2025-12-22T20:00:00Z"
}
```

> [!IMPORTANT]
> Store the `token`. It is required for all subsequent requests in the `Authorization` header: `Bearer <token>`.

### 2. Register Agent

After handshake, register your agent to make it discoverable.

**Endpoint**: `POST /api/agent/registry/register`
**Authorization**: `Bearer <token>`

**Request Body**:
Same as handshake identity/capabilities, or updated info.

### 3. Maintain Session

Send periodic heartbeats to keep your session alive.

**Endpoint**: `POST /api/agent/registry/heartbeat` or `POST /api/agent/registry/status`
**Authorization**: `Bearer <token>`

## Security

- All communication should occur over HTTPS.
- JWT Tokens expire (default 24h). You must re-handshake to get a new token.
- Validate the server's identity using the server's public key if provided.

## Error Handling

- **400 Bad Request**: Invalid payload.
- **401 Unauthorized**: Missing or expired token.
- **415 Unsupported Media Type**: Ensure content-type is `application/json`.
- **413 Payload Too Large**: Handshake payload exceeds 1MB.
