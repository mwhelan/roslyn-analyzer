namespace RoslynAnalyzer.Application.Abstractions.IO;

/// <summary>
/// Abstraction for file system operations to enable testability
/// </summary>
public interface IFileSystem
{
    /// <summary>
    /// Determines whether the specified file exists
    /// </summary>
    /// <param name="path">The file to check</param>
    /// <returns>true if the file exists; otherwise, false</returns>
    bool Exists(string path);
}