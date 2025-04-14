using System;
using System.Diagnostics;
using System.Threading;

namespace Montera.ViewModels;

public static class RestartApplication
{
    public static void Restart()
    {
        var exePath = Process.GetCurrentProcess().MainModule?.FileName;
        if (exePath == null) return;
        try
        {
            if (OperatingSystem.IsWindows())
            {
                Process.Start(exePath);
            }
            else if (OperatingSystem.IsLinux())
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = exePath,
                    UseShellExecute = true
                };
                Process.Start(startInfo);
            }
            else if (OperatingSystem.IsMacOS())
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "open",
                    Arguments = $"-n \"{exePath}\"",
                    UseShellExecute = true
                };
                Process.Start(startInfo);
            }

            Thread.Sleep(500);
            Environment.Exit(0);
        }
        catch (Exception ex)
        {
            Console.WriteLine($@"Error when restarting application: {ex.Message}");
        }
    }
}