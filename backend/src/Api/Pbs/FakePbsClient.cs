using System.Globalization;
using System.Text;

namespace PbsBrowser.Api.Pbs;

/// <summary>
/// Sample in-memory <see cref="IPbsClient"/> for local development on machines without the
/// <c>proxmox-backup-client</c> binary (e.g. Windows — the static binary is Linux/amd64 only).
/// Enabled via <c>PBS_FAKE=1</c>, or automatically in Development when the binary is absent. It is
/// never selected in Production. Lets you iterate on the UI/API without a binary or a live PBS.
/// </summary>
public sealed class FakePbsClient : IPbsClient
{
    // Served on stderr with an empty stdout, as proxmox-backup-client 4.2.8 does, so the fake and
    // the e2e suite exercise the same stream handling as production. Two archives, each its own
    // top-level ./<archive>.didx, as in a real multi-archive dump.
    private const string SampleCatalogDump =
        """
        d "./config.pxar.didx"
        f "./config.pxar.didx/adminlist.txt" 57 2026-06-27T16:54:16Z
        f "./config.pxar.didx/prefs" 332 2026-07-01T03:00:08Z
        d "./config.pxar.didx/worlds_local"
        f "./config.pxar.didx/worlds_local/Geirangerheim.db" 8439727 2026-07-01T04:00:22Z
        f "./config.pxar.didx/worlds_local/Geirangerheim.fwl" 2410 2026-07-01T04:00:22Z
        d "./data.pxar.didx"
        d "./data.pxar.didx/plugins"
        f "./data.pxar.didx/grafana.db" 1048576 2026-07-01T04:29:51Z
        """;

    public Task<IReadOnlyList<SnapshotInfo>> ListSnapshotsAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<SnapshotInfo>>(
        [
            new SnapshotInfo("host/grafana/2026-07-01T04:30:00Z", "host", "grafana",
                DateTimeOffset.Parse("2026-07-01T04:30:00Z", CultureInfo.InvariantCulture, DateTimeStyles.None), 1_200_000, "daily"),
            new SnapshotInfo("host/node-red/2026-06-30T04:00:00Z", "host", "node-red",
                DateTimeOffset.Parse("2026-06-30T04:00:00Z", CultureInfo.InvariantCulture, DateTimeStyles.None), 800_000, null),
            new SnapshotInfo("vm/100/2026-06-29T02:15:00Z", "vm", "100",
                DateTimeOffset.Parse("2026-06-29T02:15:00Z", CultureInfo.InvariantCulture, DateTimeStyles.None), 42_000_000_000, null),
        ]);

    public Task<IReadOnlyList<ArchiveInfo>> ListArchivesAsync(string snapshot, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ArchiveInfo>>(
        [
            new ArchiveInfo("catalog.pcat1.didx", 718, "encrypt"),
            new ArchiveInfo("config.pxar.didx", 50_588_152, "encrypt"),
            new ArchiveInfo("data.pxar.didx", 1_052_000, "encrypt"),
            new ArchiveInfo("index.json.blob", 495, "sign-only"),
        ]);

    public Task<SnapshotCatalog> GetCatalogAsync(string snapshot, CancellationToken ct) =>
        Task.FromResult(CatalogParser.ParseCommandOutput(SampleCatalogDumpRun));

    public Task<RestoreResult?> RestoreFileAsync(string snapshot, string archive, string innerPath, CancellationToken ct)
    {
        var body = $"[fake pbs-browser] restored {innerPath}\nfrom {archive} in {snapshot}\n";
        var bytes = Encoding.UTF8.GetBytes(body);
        var fileName = Path.GetFileName(innerPath.TrimEnd('/'));
        return Task.FromResult<RestoreResult?>(new RestoreResult(new MemoryStream(bytes), bytes.Length, fileName));
    }

    public Task<CommandResult> DumpCatalogRawAsync(string snapshot, CancellationToken ct) =>
        Task.FromResult(SampleCatalogDumpRun);

    private static readonly CommandResult SampleCatalogDumpRun = new(0, string.Empty, SampleCatalogDump);
}
