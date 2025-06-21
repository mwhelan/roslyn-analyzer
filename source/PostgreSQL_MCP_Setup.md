# PostgreSQL MCP Server Setup for Integration Test Debugging

## Connection Details

The integration tests now create a persistent PostgreSQL container with these details:

- **Host**: `localhost`
- **Port**: `15432` (external port mapping)
- **Database**: `testdb`
- **Username**: `testuser`
- **Password**: `testpass`
- **Connection String**: `postgresql://testuser:testpass@localhost:15432/testdb`

## MCP Server Configuration

Add this to your Claude Desktop configuration file:

### For Windows:
`%APPDATA%/Claude/claude_desktop_config.json`

### For macOS:
`~/Library/Application Support/Claude/claude_desktop_config.json`

```json
{
  "mcpServers": {
    "postgres": {
      "command": "docker",
      "args": [
        "run", "--rm", "-i", 
        "--network", "host",
        "mcp-server-postgres"
      ],
      "env": {
        "POSTGRES_CONNECTION_STRING": "postgresql://testuser:testpass@localhost:15432/testdb"
      }
    }
  }
}
```

## Usage Instructions

1. **Run integration tests** to start the persistent PostgreSQL container
2. **Container will remain running** after tests complete (due to `WithCleanUp(false)`)
3. **Connect via MCP server** to inspect database state during/after test execution
4. **Database schema includes** all Roslyn entities: SymbolIndexes, SymbolReferences, MethodCallRelations, TypeHierarchies, etc.

## Debugging Workflow

1. Run failing test to reproduce the "batch insert" error
2. Use MCP server to query database and see what entities exist/don't exist
3. Identify foreign key constraint failures or missing data
4. Fix entity relationship issues in the Roslyn indexing code

## Container Management

- **Container name**: `roslyn-analyzer-test-db`
- **To stop container**: `docker stop roslyn-analyzer-test-db`
- **To restart**: Just run integration tests again
- **To view logs**: `docker logs roslyn-analyzer-test-db`