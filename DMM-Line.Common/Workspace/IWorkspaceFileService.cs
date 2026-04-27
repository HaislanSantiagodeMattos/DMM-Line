namespace DMM_Line.Common.Workspace
{
    public interface IWorkspaceFileService
    {
        string GetTestsDirectory();

        string GetReportsDirectory();

        void EnsureDirectoryExists(string path);

        int CountFiles(string directory, string pattern);

        WorkspaceFileInfo? GetLatestFile(string directory, string pattern);
    }
}
