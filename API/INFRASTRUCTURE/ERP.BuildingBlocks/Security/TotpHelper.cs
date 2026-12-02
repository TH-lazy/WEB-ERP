using System.Security.Cryptography;
using System.Text;

namespace ERP.BuildingBlocks.Security;

/// <summary>
/// RFC 6238 TOTP (Google Authenticator / Microsoft Authenticator) & Recovery Codes thuần .NET 8 (Zero external package).
/// </summary>
public static class TotpHelper
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string GenerateBase32Secret(int byteLength = 20)
    {
        var bytes = RandomNumberGenerator.GetBytes(byteLength);
        return Base32Encode(bytes);
    }

    public static string BuildOtpAuthUri(string issuer, string accountName, string secretBase32)
    {
        var escIssuer = Uri.EscapeDataString(issuer);
        var escAcc = Uri.EscapeDataString(accountName);
        return $"otpauth://totp/{escIssuer}:{escAcc}?secret={secretBase32}&issuer={escIssuer}&digits=6&period=30";
    }

    public static string ComputeTotp(string secretBase32, DateTimeOffset? utcNow = null, int timeStepSeconds = 30)
    {
        var secretBytes = Base32Decode(secretBase32);
        var unixSeconds = (utcNow ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
        var counter = unixSeconds / timeStepSeconds;

        var counterBytes = BitConverter.GetBytes(counter);
        if (BitConverter.IsLittleEndian) Array.Reverse(counterBytes);

        using var hmac = new HMACSHA1(secretBytes);
        var hash = hmac.ComputeHash(counterBytes);
        int offset = hash[^1] & 0x0F;
        int binaryCode =
            ((hash[offset] & 0x7F) << 24)
            | ((hash[offset + 1] & 0xFF) << 16)
            | ((hash[offset + 2] & 0xFF) << 8)
            | (hash[offset + 3] & 0xFF);

        int otp = binaryCode % 1_000_000;
        return otp.ToString("D6");
    }

    public static bool VerifyTotp(string secretBase32, string? code, DateTimeOffset? utcNow = null, int allowedDriftSteps = 1)
    {
        if (string.IsNullOrWhiteSpace(secretBase32) || string.IsNullOrWhiteSpace(code))
            return false;

        var clean = code.Trim().Replace(" ", "");
        if (clean.Length != 6 || !clean.All(char.IsDigit))
            return false;

        var now = utcNow ?? DateTimeOffset.UtcNow;
        for (int step = -allowedDriftSteps; step <= allowedDriftSteps; step++)
        {
            var expected = ComputeTotp(secretBase32, now.AddSeconds(step * 30));
            if (CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(clean), Encoding.UTF8.GetBytes(expected)))
                return true;
        }
        return false;
    }

    public static List<string> GenerateRecoveryCodes(int count = 8)
    {
        var list = new List<string>(count);
        for (int i = 0; i < count; i++)
        {
            var raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(4));
            list.Add($"{raw[..4]}-{raw[4..]}");
        }
        return list;
    }

    public static string Base32Encode(byte[] data)
    {
        var sb = new StringBuilder((data.Length * 8 + 4) / 5);
        int buffer = 0, bitsLeft = 0;
        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bitsLeft += 8;
            while (bitsLeft >= 5)
            {
                sb.Append(Base32Alphabet[(buffer >> (bitsLeft - 5)) & 0x1F]);
                bitsLeft -= 5;
            }
        }
        if (bitsLeft > 0)
            sb.Append(Base32Alphabet[(buffer << (5 - bitsLeft)) & 0x1F]);
        return sb.ToString();
    }

    public static byte[] Base32Decode(string base32)
    {
        var clean = base32.Trim().TrimEnd('=').ToUpperInvariant();
        var bytes = new List<byte>(clean.Length * 5 / 8);
        int buffer = 0, bitsLeft = 0;
        foreach (var c in clean)
        {
            var idx = Base32Alphabet.IndexOf(c);
            if (idx < 0) continue;
            buffer = (buffer << 5) | idx;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                bytes.Add((byte)((buffer >> (bitsLeft - 8)) & 0xFF));
                bitsLeft -= 8;
            }
        }
        return bytes.ToArray();
    }
}
