using SCSKiller.Core.App;
using SCSKiller.Ui.Models;

namespace SCSKiller.Ui;

/// <summary>Start with Windows: the HKCU Run value (<see cref="WindowsStartup"/>), real data only.</summary>
public partial class App
{
#if DEBUG
    const bool ReleaseBuild = false;
#else
    const bool ReleaseBuild = true;
#endif

    /// <summary><paramref name="byUser"/>: Settings' toggle changed, otherwise the start's reconcile. Debug builds leave the
    /// registry as it is.</summary>
    static Task ApplyStartWithWindows(bool byUser)
    {
        if (AppStore.Moved != null) return byUser ? Task.FromException(new InvalidOperationException(AppStore.MovedRefusal)) : Task.CompletedTask;
        if (Environment.ProcessPath is not { } exe || Host.Core is not ScsKiller k) return Task.CompletedTask;
        if (!byUser && ReleaseBuild)
            try { WindowsStartup.MoveOwnOfficial(exe, WindowsStartup.ReadOfficialRegistry, WindowsStartup.WriteOfficialRegistry, WindowsStartup.ReadRegistry, WindowsStartup.WriteRegistry); }
            catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException) { }   // as Apply: a locked key stays as it is
        if (!byUser && ReleaseBuild && k.ForkSettings.StartWithWindows == null)   // not chosen here yet: this build's own Run value (an earlier build's choice) decides
            try { k.ForkSettings = k.ForkSettings with { StartWithWindows = WindowsStartup.PointsAt(WindowsStartup.ReadRegistry(), exe) }; }
            catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException) { }
        // a portable copy's start never writes the value, so its setting follows the value (this build's own: settings.json is the official build's too)
        if (!byUser && StartsAtSignIn() is { } on && on != k.StartsWithWindows)
            k.ForkSettings = k.ForkSettings with { StartWithWindows = on };
        WindowsStartup.Apply(byUser, ReleaseBuild, k.StartsWithWindows, exe, ReleaseBuild && Updater.Installed && !AppStore.IsPortable,
            WindowsStartup.ReadRegistry, WindowsStartup.WriteRegistry, File.Exists);
        return Task.CompletedTask;
    }

    /// <summary>A portable Release copy shows whether the value starts this exe, any other copy shows the setting.</summary>
    static bool? StartsAtSignIn()
    {
        if (!ReleaseBuild || !AppStore.IsPortable || Environment.ProcessPath is not { } exe) return null;
        try { return WindowsStartup.PointsAt(WindowsStartup.ReadRegistry(), exe); }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException) { return null; }
    }

    /// <summary>None on Windows: the task runs the CLI itself.</summary>
    public static int? RunCli(string[] args) => null;
}
