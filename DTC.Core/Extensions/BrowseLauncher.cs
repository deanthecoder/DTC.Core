// Code authored by Dean Edis (DeanTheCoder).
// Anyone is free to copy, modify, use, compile, or distribute this software,
// either in source code form or as a compiled binary, for any
// purpose.
//
// If you modify the code, please retain this copyright header,
// and consider contributing back to the repository or letting us know
// about your modifications. Your contributions are valued!
//
// THE SOFTWARE IS PROVIDED AS IS, WITHOUT WARRANTY OF ANY KIND.

using System;
using System.Diagnostics;
using System.IO;

namespace DTC.Core.Extensions;

/// <summary>
/// Opens paths in Browse when it is installed on Windows.
/// </summary>
internal static class BrowseLauncher
{
    private const string BrowseExecutableName = "Browse.exe";

    public static bool TryLaunch(string path)
    {
        if (!OperatingSystem.IsWindows())
            return false;

        var executablePath = GetExecutablePath(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
        if (executablePath == null)
            return false;

        try
        {
            var startInfo = new ProcessStartInfo(executablePath)
            {
                UseShellExecute = true
            };
            startInfo.ArgumentList.Add(path);
            Process.Start(startInfo);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string GetExecutablePath(string programFilesPath)
    {
        if (string.IsNullOrWhiteSpace(programFilesPath))
            return null;

        var executablePath = Path.Combine(programFilesPath, "Browse", BrowseExecutableName);
        return File.Exists(executablePath) ? executablePath : null;
    }
}
