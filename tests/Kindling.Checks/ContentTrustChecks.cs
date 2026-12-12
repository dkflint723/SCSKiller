using NSec.Cryptography;
using SCSKiller.Core.App;

namespace Kindling.Checks;

/// <summary>A downloaded rules file is used only when signed by a pinned key and not older than the last one
/// (<see cref="ContentTrust.Accept"/>). Signed here with keys made for the run.</summary>
static class ContentTrustChecks
{
    static (byte[] Seed, string Public) NewKey()
    {
        using var key = Key.Create(SignatureAlgorithm.Ed25519, new KeyCreationParameters { ExportPolicy = KeyExportPolicies.AllowPlaintextExport });
        return (key.Export(KeyBlobFormat.RawPrivateKey), Convert.ToBase64String(key.PublicKey.Export(KeyBlobFormat.RawPublicKey)));
    }

    public static void Run(Checker c)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var (ours, stranger) = (NewKey(), NewKey());
            var trust = new ContentTrust(new AppStore(dir), new Dictionary<string, string> { ["ours"] = ours.Public });
            var day = new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero);
            string Signed(string body, DateTimeOffset at, byte[]? seed = null) => ContentTrust.Sign(seed ?? ours.Seed, "ours", "rules", body, at);
            string? Accept(string json) => trust.Accept("rules", json, b => b);

            c.Check("signed file: one signed with a pinned key is used", () => Accept(Signed("good", day)) == "good" && trust.Rejected == null);
            c.Check("signed file: one whose content was changed is refused", () =>
                Accept(Signed("good", day).Replace("\"good\"", "\"evil\"")) == null && trust.Rejected == "the body doesn't match its signature");
            c.Check("signed file: one signed with another key is refused", () => Accept(Signed("good", day, stranger.Seed)) == null && trust.Rejected == "bad signature");
            c.Check("signed file: an older one is refused after a newer one", () =>
                Accept(Signed("old", day.AddDays(-1))) == null && trust.Rejected?.StartsWith("older than one already seen") == true);
            c.Check("signed file: a newer one is still used", () => Accept(Signed("newer", day.AddDays(1))) == "newer");
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
