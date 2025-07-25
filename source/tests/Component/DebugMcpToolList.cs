using Tests.Component.RoslynAnalyzer.TestFramework;
using Tests.Component.RoslynAnalyzer.TestFramework.Mcp;
using ModelContextProtocol.Client;

namespace Tests.Component.RoslynAnalyzer;

/// <summary>
/// Quick diagnostic test to list available MCP tools
/// </summary>
public sealed class DebugMcpToolList : ComponentTestsFor<IMcpClient>
{
    public DebugMcpToolList(AssemblyFixture assemblyFixture) : base(assemblyFixture)
    {
    }

    [Fact]
    public async Task ListAvailableMcpTools()
    {
        // When - list all tools
        var tools = await SUT.ListTools();

        // Then - output for debugging
        foreach (var tool in tools)
        {
            Console.WriteLine($"Tool: {tool.Name}");
            Console.WriteLine($"Description: {tool.Description}");
            Console.WriteLine();
        }

        tools.Should().NotBeEmpty();
    }
}