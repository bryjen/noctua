using Microsoft.AspNetCore.DataProtection;

namespace SmartFinances.Web.Services.Auth;

/// <summary>
/// No-op data protector that performs NO encryption/decryption.
/// Used for testing to isolate authentication issues from encryption problems.
/// </summary>
public sealed class NoOpDataProtector : IDataProtector
{
    public IDataProtector CreateProtector(string purpose)
    {
        return this;
    }

    public byte[] Protect(byte[] plaintext)
    {
        // No encryption - return plaintext as-is
        return plaintext;
    }

    public byte[] Unprotect(byte[] protectedData)
    {
        // No decryption - return as-is
        return protectedData;
    }
}
