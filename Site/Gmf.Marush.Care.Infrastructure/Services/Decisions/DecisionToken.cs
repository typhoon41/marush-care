using System.Buffers.Binary;
using System.Buffers.Text;
using System.Security.Cryptography;

namespace Gmf.Marush.Care.Infrastructure.Services.Decisions;

/// <summary>
/// The owner's answer to one online request, signed so only the emailed link can carry it. It expires when the
/// appointment starts: there is nothing left to decide after that.
/// </summary>
public sealed record DecisionToken(Guid AppointmentId, bool Accepted, DateTimeOffset ExpiresAt)
{
    private const int GuidLength = 16;
    private const int PayloadLength = GuidLength + 1 + sizeof(long);
    private const char Separator = '.';

    public bool IsValidAt(DateTimeOffset now) => now < ExpiresAt;

    public string Sign(byte[] key)
    {
        var payload = Payload();
        return $"{Base64Url.EncodeToString(payload)}{Separator}{Base64Url.EncodeToString(HMACSHA256.HashData(key, payload))}";
    }

    /// <summary>The token the text carries, or null when it is malformed or not signed with the key.</summary>
    public static DecisionToken? Read(string text, byte[] key)
    {
        ArgumentNullException.ThrowIfNull(text);
        var parts = text.Split(Separator);
        if (parts.Length != 2 || !Base64Url.IsValid(parts[0]) || !Base64Url.IsValid(parts[1]))
        {
            return null;
        }

        var payload = Base64Url.DecodeFromChars(parts[0]);
        var signature = Base64Url.DecodeFromChars(parts[1]);
        if (payload.Length != PayloadLength || !CryptographicOperations.FixedTimeEquals(signature, HMACSHA256.HashData(key, payload)))
        {
            return null;
        }

        return new DecisionToken(new Guid(payload.AsSpan(0, GuidLength)), payload[GuidLength] == 1,
            DateTimeOffset.FromUnixTimeSeconds(BinaryPrimitives.ReadInt64BigEndian(payload.AsSpan(GuidLength + 1))));
    }

    private byte[] Payload()
    {
        var payload = new byte[PayloadLength];
        _ = AppointmentId.TryWriteBytes(payload.AsSpan(0, GuidLength));
        payload[GuidLength] = Accepted ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteInt64BigEndian(payload.AsSpan(GuidLength + 1), ExpiresAt.ToUnixTimeSeconds());
        return payload;
    }
}
