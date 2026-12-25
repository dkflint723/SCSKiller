using SCSKiller.Core.App;
using SCSKiller.Core.Planning;

namespace Kindling.Checks;

/// <summary>The order <see cref="CompiledItems.Created"/> numbers a warm's items in, which must be the proxy's: a stopped or
/// resumed compile puts on record the items before or from a number the proxy gave.</summary>
static class CompiledItemsChecks
{
    public static void Run(Checker c)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string first = Path.Combine(dir, "scskiller.db"), gen = Path.Combine(dir, "scskiller_gen.db");
            var keys = new Dictionary<string, string>();
            void Write(string db, params (char Tag, string Name)[] records)
            {
                using var f = File.Create(db);
                foreach (var (tag, name) in records)
                {
                    byte[] payload = [.. name.Select(x => (byte)x)];
                    PsoDb.Write(f, tag, payload);
                    keys[new PsoDb.Rec(tag, payload).Key] = name;
                }
            }
            // no number: the note, the late "g1" the first db has, and the second "late"
            Write(first, ('G', "g1"), ('W', "note"), ('R', "object"), ('1', "d3d11"), ('G', "g2"));
            Write(gen, ('P', "plan"), (PsoDb.LateMark, ""), ('G', "g1"), ('G', "late"), ('G', "late"));
            string At(int from, int to) => string.Join(",", CompiledItems.Created([first, gen], [], from, to, d3d11: true).Select(k => keys[k]).Order());

            c.Check("compiled items: numbered as the proxy does, records, plan, late, then D3D11", () =>
                string.Join(" ", Enumerable.Range(0, 7).Select(i => $"{i}:{At(i, i + 1)}")) == "0:g1 1:object 2:g2 3:plan 4:late 5:d3d11 6:"
                && At(0, 7) == "d3d11,g1,g2,late,object,plan");
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
