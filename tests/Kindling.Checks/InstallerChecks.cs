using SCSKiller.Core.App;

namespace Kindling.Checks;

/// <summary>Kindling's own installer: an installed copy stays installed (sign-in, notifications) but never checks for updates
/// (<see cref="Installation.ChecksForUpdates"/>), says where updates come from, and its notifications carry its own package
/// name (<see cref="ToastActivator.VelopackAumid"/>).</summary>
static class InstallerChecks
{
    public static void Run(Checker c)
    {
        var installed = new Installation(InstallKind.Velopack);
        c.Check("installer: an installed copy is still installed", () => installed.UpdatesItself);
        c.Check("installer: an installed copy doesn't check for updates", () => !installed.ChecksForUpdates);
        c.Check("installer: an installed copy says a newer installer updates it", () => installed.UpdatesFrom == "Updates come from a newer Kindling installer.");
        c.Check("installer: a Linux AppImage doesn't check for updates either", () => !new Installation(InstallKind.AppImage).ChecksForUpdates);
        c.Check("installer: a copy nobody installed says nothing", () => new Installation(InstallKind.NotInstalled) is { ChecksForUpdates: false, UpdatesFrom: null });
        c.Check("installer: a Flatpak's line is unchanged", () => new Installation(InstallKind.Flatpak).UpdatesFrom == "Updates come from your software store.");
        c.Check("installer: a package's line is unchanged", () => new Installation(InstallKind.Package).UpdatesFrom == "Updates come from your package manager.");
        c.Check("installer: notifications carry Kindling's own package name", () => ToastActivator.VelopackAumid == "velopack.Kindling");
    }
}
