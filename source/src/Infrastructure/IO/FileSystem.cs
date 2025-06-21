using RoslynAnalyzer.Application.Abstractions.IO;

namespace RoslynAnalyzer.Infrastructure.IO;

/// <summary>
/// Production implementation of IFileSystem using System.IO
/// </summary>
internal sealed class FileSystem : IFileSystem
{
    public bool Exists(string path) => File.Exists(path);
}