using System.IO;
using System.Linq;
using DMM_Line.Common.Workspace;

namespace DMM_Line.Services
{
    internal sealed class WorkspaceFileService : IWorkspaceFileService
    {
        public string GetTestsDirectory()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "DMM-Line",
                "Test");
        }

        public string GetReportsDirectory()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "DMM-Line",
                "Report");
        }

        public void EnsureDirectoryExists(string path)
        {
            Directory.CreateDirectory(path);
        }

        public int CountFiles(string directory, string pattern)
        {
            return Directory.Exists(directory)
                ? Directory.EnumerateFiles(directory, pattern, SearchOption.TopDirectoryOnly).Count()
                : 0;
        }

        public WorkspaceFileInfo? GetLatestFile(string directory, string pattern)
        {
            if (!Directory.Exists(directory))
            {
                return null;
            }

            FileInfo? latestFile = new DirectoryInfo(directory)
                .EnumerateFiles(pattern, SearchOption.TopDirectoryOnly)
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .FirstOrDefault();

            return latestFile is null
                ? null
                : new WorkspaceFileInfo(latestFile.Name, latestFile.FullName, latestFile.LastWriteTime);
        }
    }
}
