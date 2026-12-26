// Kindling's checks. Run all:   dotnet run -c Release --project tests/Kindling.Checks
// Run those whose name holds some text:   dotnet run -c Release --project tests/Kindling.Checks -- "first launch"
// Prints PASS/FAIL per check, then the number run and failing and the exit code. Exit 0 only when at least one check ran
// and none failed; a run of no checks (a filter that matched nothing) fails.
using Kindling.Checks;

var checker = new Checker(args.Length > 0 ? args[0] : null);
FirstLaunchChecks.Run(checker);
RebuildOrderChecks.Run(checker);
FailedKeysChecks.Run(checker);
RebuildNoticeChecks.Run(checker);
PerGameSkipChecks.Run(checker);
NeedsRebuildingChecks.Run(checker);
InstallerChecks.Run(checker);
KeyLookupChecks.Run(checker);
SharingGateChecks.Run(checker);
IdentityChecks.Run(checker);
CacheDeleteChecks.Run(checker);
ContentTrustChecks.Run(checker);
WarmPauseChecks.Run(checker);
DamagedFilesChecks.Run(checker);
CompiledItemsChecks.Run(checker);
RunningChecks.Run(checker);
CoverageChecks.Run(checker);

var code = checker.Run == 0 || checker.Failed > 0 ? 1 : 0;
Console.WriteLine($"checks run: {checker.Run}, failing: {checker.Failed}, exit code: {code}");
return code;

namespace Kindling.Checks
{
    /// <summary>Runs each check whose name holds the filter (all without one) and counts what ran and failed.</summary>
    sealed class Checker(string? filter)
    {
        public int Run { get; private set; }
        public int Failed { get; private set; }

        /// <summary>A check passes when <paramref name="passes"/> returns true; false or an exception fails it.</summary>
        public void Check(string name, Func<bool> passes)
        {
            if (filter != null && !name.Contains(filter, StringComparison.OrdinalIgnoreCase)) return;
            Run++;
            string? why = null;
            bool ok;
            try { ok = passes(); }
            catch (Exception e) { ok = false; why = $"{e.GetType().Name}: {e.Message}"; }
            if (!ok) Failed++;
            Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}{(why != null ? $" ({why})" : "")}");
        }
    }
}
