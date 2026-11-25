using System.Security.Cryptography;
using System.Text;

namespace Fluxo.Api.Security;

public static class SecretComparer
{
    /// <summary>
    /// Constant-time comparison. Both values are hashed first so length differences do not leak through timing.
    /// </summary>
    public static bool FixedTimeEquals(string? provided, string? expected)
    {
        if (expected is null) return false;
        Span<byte> a = stackalloc byte[32];
        Span<byte> b = stackalloc byte[32];
        SHA256.HashData(Encoding.UTF8.GetBytes(provided ?? string.Empty), a);
        SHA256.HashData(Encoding.UTF8.GetBytes(expected), b);
        var equal = CryptographicOperations.FixedTimeEquals(a, b);
        return equal & provided is not null;
    }
}
