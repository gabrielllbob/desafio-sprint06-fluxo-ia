using Fluxo.Api.Configuration;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace Fluxo.Api.Data;

public sealed record ProtocolRecord(string Id, string Status, string Team, string NextStep);

public interface IProtocolRepository
{
    Task<ProtocolRecord?> FindByIdAsync(string id, CancellationToken ct);
}

/// <summary>
/// Owns the SQLite database. Default: private in-memory database kept alive for the process lifetime.
/// Optional file mode only inside a '.local' directory. Seeds synthetic rows only.
/// </summary>
public sealed class ProtocolDatabase : IDisposable
{
    private static readonly ProtocolRecord[] SyntheticSeed =
    [
        new("HZ-1042", "Em análise", "Operações", "Retorno em 2 dias úteis"),
        new("HZ-2087", "Concluído", "TI", "Nenhuma ação pendente; protocolo encerrado"),
    ];

    private readonly SqliteConnection? _keepAlive;

    public string ConnectionString { get; }

    public ProtocolDatabase(IOptions<FluxoOptions> options)
    {
        var path = options.Value.ProtocolsDbPath;
        if (path is null)
        {
            ConnectionString = new SqliteConnectionStringBuilder
            {
                DataSource = $"fluxo-protocols-{Guid.NewGuid():N}",
                Mode = SqliteOpenMode.Memory,
                Cache = SqliteCacheMode.Shared,
            }.ToString();
            _keepAlive = new SqliteConnection(ConnectionString);
            _keepAlive.Open();
        }
        else
        {
            if (!FluxoOptions.IsUnderLocalDir(path)) throw new InvalidOperationException("Protocol DB must live under .local.");
            var full = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            ConnectionString = new SqliteConnectionStringBuilder { DataSource = full, Mode = SqliteOpenMode.ReadWriteCreate }.ToString();
        }
        Initialize();
    }

    private void Initialize()
    {
        using var conn = new SqliteConnection(ConnectionString);
        conn.Open();
        using (var create = conn.CreateCommand())
        {
            create.CommandText = """
                CREATE TABLE IF NOT EXISTS protocols (
                    id TEXT PRIMARY KEY NOT NULL CHECK (length(id) = 7),
                    status TEXT NOT NULL,
                    team TEXT NOT NULL,
                    next_step TEXT NOT NULL
                );
                """;
            create.ExecuteNonQuery();
        }
        using var tx = conn.BeginTransaction();
        foreach (var row in SyntheticSeed)
        {
            using var insert = conn.CreateCommand();
            insert.Transaction = tx;
            insert.CommandText = "INSERT OR IGNORE INTO protocols (id, status, team, next_step) VALUES ($id, $status, $team, $next)";
            insert.Parameters.AddWithValue("$id", row.Id);
            insert.Parameters.AddWithValue("$status", row.Status);
            insert.Parameters.AddWithValue("$team", row.Team);
            insert.Parameters.AddWithValue("$next", row.NextStep);
            insert.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public void Dispose() => _keepAlive?.Dispose();
}

public sealed class SqliteProtocolRepository(ProtocolDatabase database) : IProtocolRepository
{
    public async Task<ProtocolRecord?> FindByIdAsync(string id, CancellationToken ct)
    {
        await using var conn = new SqliteConnection(database.ConnectionString);
        await conn.OpenAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, status, team, next_step FROM protocols WHERE id = $id LIMIT 1";
        cmd.Parameters.AddWithValue("$id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return new ProtocolRecord(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3));
    }
}
