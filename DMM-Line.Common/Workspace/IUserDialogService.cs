namespace DMM_Line.Common.Workspace
{
    public interface IUserDialogService
    {
        string? ShowOpenFileDialog(FileDialogRequest request);

        string? ShowSaveFileDialog(FileDialogRequest request);

        bool? ShowYesNoCancel(string message, string title);

        void ShowError(string message, string title);
    }
}
