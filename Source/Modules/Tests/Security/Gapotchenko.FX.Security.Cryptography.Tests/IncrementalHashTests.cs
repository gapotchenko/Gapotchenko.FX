// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using System.Security.Cryptography;

#pragma warning disable CA1850 // Prefer static 'HashData' method over 'ComputeHash'

namespace Gapotchenko.FX.Security.Cryptography.Tests;

[TestClass]
public sealed class IncrementalHashTests
{
    [TestMethod]
    public void CreateHMAC_Span()
    {
        byte[] key = new byte[37];
        for (int i = 0; i < key.Length; i++)
            key[i] = (byte)(i + 1);

        byte[] data = new byte[257];
        for (int i = 0; i < data.Length; i++)
            data[i] = (byte)i;

        byte[] expected;
        using (var hmac = new HMACSHA256(key))
            expected = hmac.ComputeHash(data);

        byte[] actual;
        using (var hmac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, key.AsSpan()))
        {
            hmac.AppendData(data);
            actual = hmac.GetHashAndReset();
        }

        Assert.AreSequenceEqual(expected, actual);
    }

    [TestMethod]
    public void AppendData_Span()
    {
        byte[] data = new byte[8193];
        for (int i = 0; i < data.Length; i++)
            data[i] = (byte)i;

        byte[] expected;
        using (var algorithm = SHA256.Create())
            expected = algorithm.ComputeHash(data);

        byte[] actual;
        using (var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
        {
            hash.AppendData(data.AsSpan());
            actual = hash.GetHashAndReset();
        }

        Assert.AreSequenceEqual(expected, actual);
    }
}
