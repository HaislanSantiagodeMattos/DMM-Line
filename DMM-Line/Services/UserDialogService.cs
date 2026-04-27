using System.Windows;
using DMM_Line.Common.Workspace;
using Microsoft.Win32;

namespace DMM_Line.Services
{
    internal sealed class UserDialogService : IUserDialogService
    {
        public string? ShowOpenFileDialog(FileDialogRequest request)
        {
            OpenFileDialog dialog = new()
            {
                Title = request.Title,
                Filter = request.Filter,
                DefaultExt = request.DefaultExtension,
                InitialDirectory = request.InitialDirectory,
                CheckFileExists = request.CheckFileExists
            };

            return dialog.ShowDialog() == true
                ? dialog.FileName
                : null;
        }

        public string? ShowSaveFileDialog(FileDialogRequest request)
        {
            SaveFileDialog dialog = new()
            {
                Title = request.Title,
                Filter = request.Filter,
                DefaultExt = request.DefaultExtension,
                InitialDirectory = request.InitialDirectory,
                FileName = request.FileName,
                AddExtension = request.AddExtension,
                OverwritePrompt = request.OverwritePrompt
            };

            return dialog.ShowDialog() == true
                ? dialog.FileName
                : null;
        }

        public bool? ShowYesNoCancel(string message, string title)
        {
            MessageBoxResult result = MessageBox.Show(
                message,
                title,
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);

            return result switch
            {
                MessageBoxResult.Yes => true,
                MessageBoxResult.No => false,
                _ => null
            };
        }

        public void ShowError(string message, string title)
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
