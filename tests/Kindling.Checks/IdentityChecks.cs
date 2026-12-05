using SCSKiller.Core.App;

namespace Kindling.Checks;

/// <summary>This build's own names beside an official build's: the driver-update task (<see cref="ScheduledTask.IsOwn"/>,
/// whether the official build's task runs this copy's CLI) and the sign-in entry (<see cref="WindowsStartup.MoveOwnOfficial"/>,
/// the official build's value this build wrote before it had its own), with fakes for the registry.</summary>
static class IdentityChecks
{
    const string Mine = @"C:\Users\u\AppData\Local\Kindling\current\cli\scskillerw.exe";
    const string Theirs = @"C:\Users\u\AppData\Local\SCSKiller\current\cli\scskillerw.exe";
    const string App = @"C:\Users\u\AppData\Local\Kindling\current\SCSKiller.exe";
    const string OfficialApp = @"C:\Users\u\AppData\Local\SCSKiller\current\SCSKiller.exe";

    static string Task(string command) =>
        $"<?xml version=\"1.0\" encoding=\"UTF-16\"?><Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><Actions Context=\"Author\"><Exec><Command>{command}</Command><Arguments>rewarm-stale --if-driver-changed</Arguments></Exec></Actions></Task>";

    // the official value and this build's, after MoveOwnOfficial from the given ones
    static (bool Moved, string? Official, string? Own) Move(string? official, string? own)
    {
        var (o, m) = (official, own);
        var moved = WindowsStartup.MoveOwnOfficial(App, () => o, v => o = v, () => m, v => m = v);
        return (moved, o, m);
    }

    public static void Run(Checker c)
    {
        c.Check("identity: this build's task and sign-in entry have its own names", () =>
            ScheduledTask.Name == @"Kindling\RewarmStale" && WindowsStartup.ValueName == "Kindling");
        c.Check("identity: the official task that runs this copy's CLI is this build's", () => ScheduledTask.IsOwn(Task(Mine), Mine));
        c.Check("identity: also quoted and in another case", () => ScheduledTask.IsOwn(Task($"\"{Mine.ToUpperInvariant()}\""), Mine));
        c.Check("identity: the official task that runs the official CLI isn't", () => !ScheduledTask.IsOwn(Task(Theirs), Mine));
        c.Check("identity: no task, or one that doesn't read, isn't", () =>
            !ScheduledTask.IsOwn(null, Mine) && !ScheduledTask.IsOwn("<Task", Mine) && !ScheduledTask.IsOwn(Task("scskillerw.exe"), Mine));

        c.Check("identity: the official sign-in value that starts this exe moves to this build's", () =>
            Move(WindowsStartup.Command(App), null) is (true, null, var own) && own == WindowsStartup.Command(App));
        c.Check("identity: a sign-in value of this build's own is kept as it is", () =>
            Move(WindowsStartup.Command(App), "kept") is (true, null, "kept"));
        c.Check("identity: the official build's own sign-in value is never touched", () =>
            Move(WindowsStartup.Command(OfficialApp), null) is (false, var official, null) && official == WindowsStartup.Command(OfficialApp));
        c.Check("identity: no official sign-in value: nothing changes", () => Move(null, null) is (false, null, null));

        c.Check("identity: the sign-in file is this build's own", () => ForkBuild.AuthFile == "auth-fork.dat");
        c.Check("identity: this build's start at sign-in is unset until chosen here or adopted from its own Run value", () =>
            new ForkSettings().StartWithWindows == null && new ForkSettings(StartWithWindows: false) is { StartWithWindows: false });
    }
}
