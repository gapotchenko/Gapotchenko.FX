// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Data.Encoding;
using System.Security.Cryptography;
using System.Text;

namespace Gapotchenko.FX.Security.Cryptography.Tests;

[TestClass]
public sealed class CryptographicOperationTests
{
    [TestMethod]
    public void FixedTimeEquals()
    {
        Assert.IsTrue(CryptographicOperations.FixedTimeEquals([], []));
        Assert.IsTrue(CryptographicOperations.FixedTimeEquals([1, 2, 3], [1, 2, 3]));

        Assert.IsFalse(CryptographicOperations.FixedTimeEquals([0, 2, 3], [1, 2, 3]));
        Assert.IsFalse(CryptographicOperations.FixedTimeEquals([1, 0, 3], [1, 2, 3]));
        Assert.IsFalse(CryptographicOperations.FixedTimeEquals([1, 2, 0], [1, 2, 3]));

        Assert.IsFalse(CryptographicOperations.FixedTimeEquals([1, 2], [1, 2, 3]));
        Assert.IsFalse(CryptographicOperations.FixedTimeEquals([1, 2, 3], [1, 2]));
        Assert.IsFalse(CryptographicOperations.FixedTimeEquals([1, 2, 3], [3, 2, 1]));
    }

    [TestMethod]
    public void ZeroMemory()
    {
        byte[] bytes = [1, 2, 3];
        CryptographicOperations.ZeroMemory(bytes);
        Assert.AreSequenceEqual(new byte[bytes.Length], bytes);

        int[] integers = [1, 2, 3];
        CryptographicOperations.ZeroMemory(integers);
        Assert.AreSequenceEqual(new int[integers.Length], integers);
    }

    [TestMethod]
    public void HashData()
    {
        byte[] source = Encoding.ASCII.GetBytes("abc");
        byte[] expected = Base16.GetBytes("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");

        Assert.AreSequenceEqual(
            expected,
            CryptographicOperations.HashData(HashAlgorithmName.SHA256, source));

        Assert.AreSequenceEqual(
            expected,
            CryptographicOperations.HashData(HashAlgorithmName.SHA256, source.AsSpan()));

        byte[] destination = new byte[expected.Length + 1];
        destination[^1] = 42;

        int bytesWritten = CryptographicOperations.HashData(HashAlgorithmName.SHA256, source, destination);
        Assert.AreEqual(expected.Length, bytesWritten);
        Assert.AreSequenceEqual(expected, destination.AsSpan(0, bytesWritten).ToArray());
        Assert.AreEqual(42, destination[^1]);

        byte[] shortDestination = new byte[expected.Length - 1];
        Assert.ThrowsExactly<ArgumentException>(
            () => CryptographicOperations.HashData(HashAlgorithmName.SHA256, source, shortDestination));

        Assert.IsFalse(
            CryptographicOperations.TryHashData(
                HashAlgorithmName.SHA256,
                source,
                shortDestination,
                out bytesWritten));
        Assert.AreEqual(0, bytesWritten);

        destination.AsSpan().Clear();
        destination[^1] = 42;
        Assert.IsTrue(
            CryptographicOperations.TryHashData(
                HashAlgorithmName.SHA256,
                source,
                destination,
                out bytesWritten));
        Assert.AreEqual(expected.Length, bytesWritten);
        Assert.AreSequenceEqual(expected, destination.AsSpan(0, bytesWritten).ToArray());
        Assert.AreEqual(42, destination[^1]);
    }

    [TestMethod]
    public void HmacData()
    {
        byte[] key = new byte[20];
        key.AsSpan().Fill(0x0b);

        byte[] source = Encoding.ASCII.GetBytes("Hi There");
        byte[] expected = Base16.GetBytes("b0344c61d8db38535ca8afceaf0bf12b881dc200c9833da726e9376c2e32cff7");

        Assert.AreSequenceEqual(
            expected,
            CryptographicOperations.HmacData(HashAlgorithmName.SHA256, key, source));

        Assert.AreSequenceEqual(
            expected,
            CryptographicOperations.HmacData(HashAlgorithmName.SHA256, key.AsSpan(), source.AsSpan()));

        byte[] destination = new byte[expected.Length + 1];
        destination[^1] = 42;

        int bytesWritten = CryptographicOperations.HmacData(HashAlgorithmName.SHA256, key, source, destination);
        Assert.AreEqual(expected.Length, bytesWritten);
        Assert.AreSequenceEqual(expected, destination.AsSpan(0, bytesWritten).ToArray());
        Assert.AreEqual(42, destination[^1]);

        byte[] shortDestination = new byte[expected.Length - 1];
        Assert.ThrowsExactly<ArgumentException>(
            () => CryptographicOperations.HmacData(HashAlgorithmName.SHA256, key, source, shortDestination));

        Assert.IsFalse(
            CryptographicOperations.TryHmacData(
                HashAlgorithmName.SHA256,
                key,
                source,
                shortDestination,
                out bytesWritten));
        Assert.AreEqual(0, bytesWritten);

        destination.AsSpan().Clear();
        destination[^1] = 42;
        Assert.IsTrue(
            CryptographicOperations.TryHmacData(
                HashAlgorithmName.SHA256,
                key,
                source,
                destination,
                out bytesWritten));
        Assert.AreEqual(expected.Length, bytesWritten);
        Assert.AreSequenceEqual(expected, destination.AsSpan(0, bytesWritten).ToArray());
        Assert.AreEqual(42, destination[^1]);
    }

    [TestMethod]
    public void VerifyHmac_Array()
    {
        byte[] key = new byte[20];
        key.AsSpan().Fill(0x0b);

        byte[] source = Encoding.ASCII.GetBytes("Hi There");
        byte[] hash = Base16.GetBytes("b0344c61d8db38535ca8afceaf0bf12b881dc200c9833da726e9376c2e32cff7");

        Assert.IsTrue(CryptographicOperations.VerifyHmac(HashAlgorithmName.SHA256, key, source, hash));

        byte[] mismatchingHash = (byte[])hash.Clone();
        mismatchingHash[0] ^= 1;
        Assert.IsFalse(CryptographicOperations.VerifyHmac(HashAlgorithmName.SHA256, key, source, mismatchingHash));

        byte[] shortHash = new byte[hash.Length - 1];
        Assert.ThrowsExactly<ArgumentException>(
            () => CryptographicOperations.VerifyHmac(HashAlgorithmName.SHA256, key, source, shortHash));
    }

    [TestMethod]
    public void VerifyHmac_Span()
    {
        byte[] key = new byte[20];
        key.AsSpan().Fill(0x0b);

        byte[] source = Encoding.ASCII.GetBytes("Hi There");
        byte[] hash = Base16.GetBytes("b0344c61d8db38535ca8afceaf0bf12b881dc200c9833da726e9376c2e32cff7");

        Assert.IsTrue(
            CryptographicOperations.VerifyHmac(
                HashAlgorithmName.SHA256,
                key.AsSpan(),
                source.AsSpan(),
                hash.AsSpan()));

        byte[] mismatchingHash = (byte[])hash.Clone();
        mismatchingHash[^1] ^= 1;
        Assert.IsFalse(
            CryptographicOperations.VerifyHmac(
                HashAlgorithmName.SHA256,
                key.AsSpan(),
                source.AsSpan(),
                mismatchingHash.AsSpan()));

        byte[] shortHash = new byte[hash.Length - 1];
        Assert.ThrowsExactly<ArgumentException>(
            () => CryptographicOperations.VerifyHmac(
                HashAlgorithmName.SHA256,
                key.AsSpan(),
                source.AsSpan(),
                shortHash.AsSpan()));
    }
}
