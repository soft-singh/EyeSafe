using System.Security;
using Microsoft.Win32;

namespace EyeSafe.Core;

/// <summary>Per-user "run at sign-in" entry. Needs no administrator rights.</summary>
public static class AutoStart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "EyeSafe";

    /// <summary>Also refreshes the path, so moving the exe and running it once repairs the entry.</summary>
    public static void Apply(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled)
            {
                key.SetValue(ValueName, $"\"{Environment.ProcessPath}\" {App.SilentArgument}");
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException or System.IO.IOException)
        {
            // Blocked by policy; the app still works when started by hand.
        }
    }
}
