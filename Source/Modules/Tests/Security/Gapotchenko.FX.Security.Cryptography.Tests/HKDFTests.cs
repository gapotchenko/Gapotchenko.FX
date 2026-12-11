// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Data.Encoding;
using System.Security.Cryptography;

namespace Gapotchenko.FX.Security.Cryptography.Tests;

[TestClass]
public sealed class HKDFTests
{
    [TestMethod]
    [DataRow(IkmHex, SaltHex, PrkHex)]
    public void Extract(string ikmHex, string saltHex, string prkHex)
    {
        byte[] ikm = Base16.GetBytes(ikmHex);
        byte[] salt = Base16.GetBytes(saltHex);
        byte[] expected = Base16.GetBytes(prkHex);

        Assert.AreSequenceEqual(
            expected,
            HKDF.Extract(HashAlgorithmName.SHA256, ikm, salt));

        byte[] destination = new byte[expected.Length + 1];
        destination[^1] = 42;

        int bytesWritten = HKDF.Extract(HashAlgorithmName.SHA256, ikm, salt, destination);
        Assert.AreEqual(expected.Length, bytesWritten);
        Assert.AreSequenceEqual(expected, destination.AsSpan(0, bytesWritten).ToArray());
        Assert.AreEqual(42, destination[^1]);
    }

    [TestMethod]
    [DataRow(PrkHex, InfoHex, OkmHex)]
    public void Expand(string prkHex, string infoHex, string okmHex)
    {
        byte[] prk = Base16.GetBytes(prkHex);
        byte[] info = Base16.GetBytes(infoHex);
        byte[] expected = Base16.GetBytes(okmHex);

        Assert.AreSequenceEqual(
            expected,
            HKDF.Expand(HashAlgorithmName.SHA256, prk, expected.Length, info));

        byte[] destination = new byte[expected.Length];
        HKDF.Expand(HashAlgorithmName.SHA256, prk, destination, info);
        Assert.AreSequenceEqual(expected, destination);
    }

    [TestMethod]
    [DataRow(IkmHex, SaltHex, InfoHex, OkmHex)]
    public void DeriveKey(string ikmHex, string saltHex, string infoHex, string okmHex)
    {
        byte[] ikm = Base16.GetBytes(ikmHex);
        byte[] salt = Base16.GetBytes(saltHex);
        byte[] info = Base16.GetBytes(infoHex);
        byte[] expected = Base16.GetBytes(okmHex);

        Assert.AreSequenceEqual(
            expected,
            HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, expected.Length, salt, info));

        byte[] destination = new byte[expected.Length];
        HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, destination, salt, info);
        Assert.AreSequenceEqual(expected, destination);
    }

    // RFC 5869, Appendix A.1.
    const string IkmHex = "0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b";
    const string SaltHex = "000102030405060708090a0b0c";
    const string InfoHex = "f0f1f2f3f4f5f6f7f8f9";
    const string PrkHex = "077709362c2e32df0ddc3f0dc47bba6390b6c73bb50f9c3122ec844ad7c2b3e5";
    const string OkmHex = "3cb25f25faacd57a90434f64d0362f2a2d2d0a90cf1a5a4c5db02d56ecc4c5bf34007208d5b887185865";
}
