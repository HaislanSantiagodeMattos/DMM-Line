using System.Diagnostics;
using DMM_Line.Common.Workspace;

namespace DMM_Line.Services
{
    internal sealed class ShellLauncherService : IShellLauncherService
    {
        public void OpenFile(string filePath)
        {
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
        }
    }
}
