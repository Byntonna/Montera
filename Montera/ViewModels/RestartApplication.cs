using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Montera.ViewModels;

public static class RestartApplication
{
    public static void Restart()
    {
        var executable = Environment.ProcessPath;
        if (executable is null) return;

        var startInfo = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            WorkingDirectory = Environment.CurrentDirectory
        };

        var arguments = Environment.GetCommandLineArgs();
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
            startInfo.ArgumentList.Add(arguments[0]);

        foreach (var argument in arguments.Skip(1))
            startInfo.ArgumentList.Add(argument);

        try
        {
            using var process = Process.Start(startInfo);
            if (process is not null)
                Environment.Exit(0);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error when restarting application: {ex.Message}");
        }
    }
}
