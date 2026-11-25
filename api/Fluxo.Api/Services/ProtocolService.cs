using System.Text.RegularExpressions;
using Fluxo.Api.Contracts;
using Fluxo.Api.Data;

namespace Fluxo.Api.Services;

public interface IProtocolService
{
    bool IsValidId(string? id);
    Task<ProtocolResponse?> FindAsync(string id, CancellationToken ct);
}

public sealed partial class ProtocolService(IProtocolRepository repository) : IProtocolService
{
    [GeneratedRegex("^HZ-[0-9]{4}$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex ProtocolIdRegex();

    public bool IsValidId(string? id) => id is { Length: 7 } && ProtocolIdRegex().IsMatch(id);

    public async Task<ProtocolResponse?> FindAsync(string id, CancellationToken ct)
    {
        if (!IsValidId(id)) throw new ArgumentException("Invalid protocol id.", nameof(id));
        var row = await repository.FindByIdAsync(id, ct);
        return row is null ? null : new ProtocolResponse(row.Id, row.Status, row.Team, row.NextStep);
    }
}
