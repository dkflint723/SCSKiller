using System.Diagnostics;
using System.Text;
using System.Xml.Linq;

namespace SCSKiller.Core.App;

/// <summary>The "re-warm after a driver update" task: at logon and when the PC goes idle it runs
/// <c>scskiller rewarm-stale --if-driver-changed</c> as the current user (no elevation).</summary>
public static class ScheduledTask
{
    public const string Name = ForkBuild.Name + @"\RewarmStale";
    /// <summary>The official build's task, which this build registered under before it had its own: dropped once it runs this copy's CLI.</summary>
    const string OfficialName = @"SCSKiller\RewarmStale";

    public static string Xml(string cliExe, string user)
    {
        XNamespace ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";
        var doc = new XDocument(new XDeclaration("1.0", "UTF-16", null), new XElement(ns + "Task", new XAttribute("version", "1.2"),
            new XElement(ns + "RegistrationInfo", new XElement(ns + "Description", $"{ForkBuild.Name}: re-warm game shader caches after a GPU driver update")),
            new XElement(ns + "Triggers",
                new XElement(ns + "LogonTrigger", new XElement(ns + "Enabled", "true"), new XElement(ns + "UserId", user), new XElement(ns + "Delay", "PT2M")),
                new XElement(ns + "IdleTrigger", new XElement(ns + "Enabled", "true"))),
            new XElement(ns + "Principals", new XElement(ns + "Principal", new XAttribute("id", "Author"),
                new XElement(ns + "UserId", user), new XElement(ns + "LogonType", "InteractiveToken"), new XElement(ns + "RunLevel", "LeastPrivilege"))),
            new XElement(ns + "Settings",
                new XElement(ns + "MultipleInstancesPolicy", "IgnoreNew"),
                new XElement(ns + "DisallowStartIfOnBatteries", "true"),
                new XElement(ns + "StopIfGoingOnBatteries", "true"),
                new XElement(ns + "IdleSettings", new XElement(ns + "Duration", "PT10M"), new XElement(ns + "WaitTimeout", "PT1H"),
                    new XElement(ns + "StopOnIdleEnd", "false"), new XElement(ns + "RestartOnIdle", "false")),   // the app pauses itself while a game runs
                new XElement(ns + "ExecutionTimeLimit", "PT0S"),
                new XElement(ns + "Priority", "7")),
            new XElement(ns + "Actions", new XAttribute("Context", "Author"),
                new XElement(ns + "Exec", new XElement(ns + "Command", cliExe), new XElement(ns + "Arguments", "rewarm-stale --if-driver-changed")))));
        return doc.Declaration + Environment.NewLine + doc;
    }

    public static void Register(string cliExe)
    {
        var file = Path.Combine(Path.GetTempPath(), "scskiller_task.xml");
        File.WriteAllText(file, Xml(cliExe, $"{Environment.UserDomainName}\\{Environment.UserName}"), Encoding.Unicode);
        try { Schtasks(true, "/Create", "/TN", Name, "/XML", file, "/F"); }
        finally { File.Delete(file); }
        DropOwnOfficial(throwOnError: false);   // its own task already stands
    }

    /// <summary>This build's task, or the official build's name still running this copy's CLI (registered before the rename).</summary>
    public static bool Registered => Schtasks(false, "/Query", "/TN", Name) || OfficialRunsThis();

    public static void Unregister()
    {
        if (Schtasks(false, "/Query", "/TN", Name)) Schtasks(true, "/Delete", "/TN", Name, "/F");
        DropOwnOfficial(throwOnError: true);
    }

    // the official build's task is left alone unless it runs this copy's CLI
    static void DropOwnOfficial(bool throwOnError)
    {
        if (OfficialRunsThis()) Schtasks(throwOnError, "/Delete", "/TN", OfficialName, "/F");
    }

    // either CLI of this copy: an older install may have registered scskiller.exe before scskillerw.exe was published
    static bool OfficialRunsThis() => TaskExe() is { } mine && Schtasks(false, out var xml, "/Query", "/TN", OfficialName, "/XML")
        && new[] { "scskillerw.exe", "scskiller.exe" }.Any(n => IsOwn(xml, Path.Combine(Path.GetDirectoryName(mine)!, n)));

    /// <summary>Whether a task's XML (schtasks /Query /XML; null = no such task) runs <paramref name="exe"/>, by full path, case ignored.</summary>
    internal static bool IsOwn(string? xml, string exe)
    {
        if (string.IsNullOrWhiteSpace(xml)) return false;
        try
        {
            var command = XDocument.Parse(xml).Descendants().FirstOrDefault(e => e.Name.LocalName == "Command")?.Value.Trim().Trim('"');
            return command is { Length: > 0 } && Path.IsPathFullyQualified(command)
                && string.Equals(Path.GetFullPath(command), Path.GetFullPath(exe), StringComparison.OrdinalIgnoreCase);
        }
        catch (System.Xml.XmlException) { return false; }
    }

    static bool Schtasks(bool throwOnError, params string[] args) => Schtasks(throwOnError, out _, args);

    static bool Schtasks(bool throwOnError, out string output, params string[] args)
    {
        var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe")) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        var stdout = p.StandardOutput.ReadToEndAsync();
        var err = p.StandardError.ReadToEnd();
        p.WaitForExit();
        output = stdout.Result;
        if (p.ExitCode != 0 && throwOnError) throw new InvalidOperationException($"schtasks failed ({p.ExitCode}): {err.Trim()}");
        return p.ExitCode == 0;
    }

    /// <summary>The app argument the task's CLI launches SCSKiller.exe with in Ask mode: the app shows the driver-update
    /// notification (if <see cref="ScsKiller.ShouldNotifyStale"/>) and exits unless the user acts on it.</summary>
    public const string DriverUpdatedArg = "--driver-updated";

    /// <summary>What the task runs: the windowless copy of the CLI (scskillerw.exe, no console popping up at logon)
    /// if published, else scskiller.exe. Looks in cli\ (called from the app) and next to <paramref name="baseDir"/> (the CLI itself).</summary>
    public static string? TaskExe(string? baseDir = null)
    {
        baseDir ??= AppContext.BaseDirectory;
        return new[] { @"cli\scskillerw.exe", @"cli\scskiller.exe", "scskillerw.exe", "scskiller.exe" }
            .Select(f => Path.Combine(baseDir, f)).FirstOrDefault(File.Exists);
    }

    /// <summary>The published app, one folder above the CLI (dist\SCSKiller\SCSKiller.exe next to cli\). Null in dev builds.</summary>
    public static string? AppExe(string? baseDir = null)
    {
        baseDir ??= AppContext.BaseDirectory;
        if (!AppStore.InCliFolder(baseDir)) return null;
        var app = Path.GetFullPath(Path.Combine(baseDir, "..", "SCSKiller.exe"));
        return File.Exists(app) ? app : null;
    }
}
