using System.Security.Cryptography;
using System.Text;

namespace VemedERP.Api.Security;

public sealed class BankDataProtector
{
    private readonly byte[]? key;

    public BankDataProtector(IConfiguration configuration)
    {
        var configured = configuration["BankData:EncryptionKey"];
        if (string.IsNullOrWhiteSpace(configured)) return;
        try
        {
            var decoded = Convert.FromBase64String(configured);
            if (decoded.Length == 32) key = decoded;
        }
        catch (FormatException) { }
    }

    public bool IsConfigured => key is { Length: 32 };

    public ProtectedBankData Protect(string plaintext)
    {
        if (key is null) throw new InvalidOperationException("Bank data encryption key is not configured.");
        var nonce = RandomNumberGenerator.GetBytes(12);
        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var cipher = new byte[plainBytes.Length];
        var tag = new byte[16];
        using var aes = new AesGcm(key, 16);
        aes.Encrypt(nonce, plainBytes, cipher, tag);
        return new ProtectedBankData(Convert.ToBase64String(cipher),
            Convert.ToBase64String(nonce), Convert.ToBase64String(tag));
    }

    public string Unprotect(string cipherText, string nonceText, string tagText)
    {
        if (key is null) throw new InvalidOperationException("Bank data encryption key is not configured.");
        var cipher = Convert.FromBase64String(cipherText);
        var nonce = Convert.FromBase64String(nonceText);
        var tag = Convert.FromBase64String(tagText);
        var plain = new byte[cipher.Length];
        using var aes = new AesGcm(key, 16);
        aes.Decrypt(nonce, cipher, tag, plain);
        return Encoding.UTF8.GetString(plain);
    }
}

public sealed record ProtectedBankData(string CipherText, string Nonce, string AuthTag);
