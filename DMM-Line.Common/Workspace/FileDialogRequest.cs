namespace DMM_Line.Common.Workspace
{
    public sealed record FileDialogRequest(
        string Title,
        string Filter,
        string DefaultExtension,
        string InitialDirectory,
        string? FileName = null,
        bool CheckFileExists = false,
        bool AddExtension = true,
        bool OverwritePrompt = true);
}
