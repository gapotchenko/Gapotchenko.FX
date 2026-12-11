// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
// Portions © .NET Foundation
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

#if NET5_0_OR_GREATER
#define TFF_HKDF
#endif

#if !TFF_HKDF

using Gapotchenko.FX;
using Gapotchenko.FX.Security.Cryptography;
using System.Buffers;
using System.Diagnostics;

#pragma warning disable IDE0130 // Namespace does not match folder structure

namespace System.Security.Cryptography;

using Resources = Gapotchenko.FX.Security.Cryptography.Properties.Resources;

/// <summary>
/// RFC5869 HMAC-based Extract-and-Expand Key Derivation (HKDF).
/// </summary>
/// <remarks>
/// In situations where the input key material is already a uniformly random bitstring,
/// the HKDF standard allows the Extract phase to be skipped,
/// and the master key to be used directly as the pseudorandom key.
/// See <see href="https://tools.ietf.org/html/rfc5869">RFC5869</see> for more information.
/// </remarks>
public static class HKDF
{
    /// <summary>
    /// Performs the HKDF-Extract function.
    /// See section 2.2 of <see href="https://tools.ietf.org/html/rfc5869#section-2.2">RFC5869</see>.
    /// </summary>
    /// <param name="hashAlgorithmName">The hash algorithm used for HMAC operations.</param>
    /// <param name="ikm">The input keying material.</param>
    /// <param name="salt">
    /// The optional salt value (a non-secret random value).
    /// If not provided it defaults to a byte array of the same length as the output of the specified hash algorithm.
    /// </param>
    /// <returns>The pseudo random key (prk).</returns>
    public static byte[] Extract(HashAlgorithmName hashAlgorithmName, byte[] ikm, byte[]? salt = null)
    {
        ArgumentNullException.ThrowIfNull(ikm);

        int hashLength = HashLength(hashAlgorithmName);
        byte[] prk = new byte[hashLength];

        ExtractCore(hashAlgorithmName, hashLength, ikm, salt, prk);
        return prk;
    }

    /// <summary>
    /// Performs the HKDF-Extract function.
    /// See section 2.2 of <see href="https://tools.ietf.org/html/rfc5869#section-2.2">RFC5869</see>.
    /// </summary>
    /// <param name="hashAlgorithmName">The hash algorithm used for HMAC operations.</param>
    /// <param name="ikm">The input keying material.</param>
    /// <param name="salt">The salt value (a non-secret random value).</param>
    /// <param name="prk">The destination buffer to receive the pseudo-random key (prk).</param>
    /// <returns>The number of bytes written to the <paramref name="prk"/> buffer.</returns>
    public static int Extract(HashAlgorithmName hashAlgorithmName, ReadOnlySpan<byte> ikm, ReadOnlySpan<byte> salt, Span<byte> prk)
    {
        int hashLength = HashLength(hashAlgorithmName);

        if (prk.Length < hashLength)
            throw new ArgumentException(string.Format(Resources.PrkMustBeAtLeastXBytes, hashLength), nameof(prk));

        if (prk.Length > hashLength)
            prk = prk[..hashLength];

        ExtractCore(hashAlgorithmName, hashLength, ikm, salt, prk);
        return hashLength;
    }

    static void ExtractCore(HashAlgorithmName hashAlgorithmName, int hashLength, ReadOnlySpan<byte> ikm, ReadOnlySpan<byte> salt, Span<byte> prk)
    {
        Debug.Assert(HashLength(hashAlgorithmName) == hashLength);
        int written = CryptographicOperations.HmacData(hashAlgorithmName, salt, ikm, prk);
        Debug.Assert(written == prk.Length, $"Bytes written is {written} bytes which does not match output length ({prk.Length} bytes)");
    }

    /// <summary>
    /// Performs the HKDF-Expand function.
    /// See section 2.3 of <see href="https://tools.ietf.org/html/rfc5869#section-2.3">RFC5869</see>.
    /// </summary>
    /// <param name="hashAlgorithmName">The hash algorithm used for HMAC operations.</param>
    /// <param name="prk">The pseudorandom key of at least <see cref="HashLength"/> bytes (usually the output from Expand step).</param>
    /// <param name="outputLength">The length of the output keying material.</param>
    /// <param name="info">The optional context and application specific information.</param>
    /// <returns>The output keying material.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="prk"/>is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="outputLength"/> is less than 1.</exception>
    public static byte[] Expand(HashAlgorithmName hashAlgorithmName, byte[] prk, int outputLength, byte[]? info = null)
    {
        ArgumentNullException.ThrowIfNull(prk);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(outputLength);

        int hashLength = HashLength(hashAlgorithmName);

        // Constant comes from section 2.3 (the constraint on L in the Inputs section)
        int maxOkmLength = 255 * hashLength;
        if (outputLength <= 0 || outputLength > maxOkmLength)
            throw new ArgumentOutOfRangeException(nameof(outputLength), string.Format(Resources.OkmCanBeAtMostXBytes, maxOkmLength));

        byte[] result = new byte[outputLength];
        ExpandCore(hashAlgorithmName, hashLength, prk, result, info);

        return result;
    }

    /// <summary>
    /// Performs the HKDF-Expand function.
    /// See section 2.3 of <see href="https://tools.ietf.org/html/rfc5869#section-2.3">RFC5869</see>.
    /// </summary>
    /// <param name="hashAlgorithmName">The hash algorithm used for HMAC operations.</param>
    /// <param name="prk">The pseudorandom key of at least <see cref="HashLength"/> bytes (usually the output from Expand step).</param>
    /// <param name="output">The destination buffer to receive the output keying material.</param>
    /// <param name="info">The context and application specific information (can be an empty span).</param>
    /// <exception cref="ArgumentException"><paramref name="output"/> is empty, or is larger than the maximum allowed length.</exception>
    public static void Expand(HashAlgorithmName hashAlgorithmName, ReadOnlySpan<byte> prk, Span<byte> output, ReadOnlySpan<byte> info)
    {
        int hashLength = HashLength(hashAlgorithmName);

        if (output.Length == 0)
            throw new ArgumentException(Resources.DestinationIsTooShort, nameof(output));

        // Constant comes from section 2.3 (the constraint on L in the Inputs section)
        int maxOkmLength = 255 * hashLength;
        if (output.Length > maxOkmLength)
            throw new ArgumentException(string.Format(Resources.OkmCanBeAtMostXBytes, maxOkmLength), nameof(output));

        ExpandCore(hashAlgorithmName, hashLength, prk, output, info);
    }

    static void ExpandCore(HashAlgorithmName hashAlgorithmName, int hashLength, ReadOnlySpan<byte> prk, Span<byte> output, ReadOnlySpan<byte> info)
    {
        Debug.Assert(HashLength(hashAlgorithmName) == hashLength);

        if (prk.Length < hashLength)
            throw new ArgumentException(string.Format(Resources.PrkMustBeAtLeastXBytes, hashLength), nameof(prk));

        Span<byte> counterSpan = stackalloc byte[1];
        counterSpan[0] = 0;

        var t = Span<byte>.Empty;
        var remainingOutput = output;

        const int MaxStackInfoBuffer = 64;
        Span<byte> tempInfoBuffer = stackalloc byte[MaxStackInfoBuffer];
        scoped ReadOnlySpan<byte> infoBuffer;
        byte[]? rentedTempInfoBuffer = null;

        var arrayPool = ArrayPool<byte>.Shared;
        try
        {
            if (output.Overlaps(info))
            {
                if (info.Length > MaxStackInfoBuffer)
                {
                    rentedTempInfoBuffer = arrayPool.Rent(info.Length);
                    tempInfoBuffer = rentedTempInfoBuffer;
                }

                tempInfoBuffer = tempInfoBuffer[..info.Length];
                info.CopyTo(tempInfoBuffer);
                infoBuffer = tempInfoBuffer;
            }
            else
            {
                infoBuffer = info;
            }

            using var hmac = IncrementalHash.CreateHMAC(hashAlgorithmName, prk);
            for (int i = 1; ; i++)
            {
                hmac.AppendData(t);
                hmac.AppendData(infoBuffer);
                counterSpan[0] = (byte)i;
                hmac.AppendData(counterSpan);

                if (remainingOutput.Length >= hashLength)
                {
                    t = remainingOutput[..hashLength];
                    remainingOutput = remainingOutput[hashLength..];
                    GetHashAndReset(hmac, t);
                }
                else
                {
                    if (remainingOutput.Length > 0)
                    {
                        Debug.Assert(hashLength <= 512 / 8, "hashLength is larger than expected, consider increasing this value or using regular allocation");
                        Span<byte> lastChunk = stackalloc byte[hashLength];
                        GetHashAndReset(hmac, lastChunk);
                        lastChunk[..remainingOutput.Length].CopyTo(remainingOutput);
                    }

                    break;
                }
            }
        }
        finally
        {
            if (rentedTempInfoBuffer is not null)
            {
                CryptographicOperations.ZeroMemory(rentedTempInfoBuffer.AsSpan(0, info.Length));
                arrayPool.Return(rentedTempInfoBuffer);
            }
        }
    }

    /// <summary>
    /// Performs the key derivation HKDF Expand and Extract functions
    /// </summary>
    /// <param name="hashAlgorithmName">The hash algorithm used for HMAC operations.</param>
    /// <param name="ikm">The input keying material.</param>
    /// <param name="outputLength">The length of the output keying material.</param>
    /// <param name="salt">The optional salt value (a non-secret random value). If not provided it defaults to a byte array of <see cref="HashLength"/> zeros.</param>
    /// <param name="info">The optional context and application specific information.</param>
    /// <returns>The output keying material.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ikm"/>is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="outputLength"/> is less than 1.</exception>
    public static byte[] DeriveKey(HashAlgorithmName hashAlgorithmName, byte[] ikm, int outputLength, byte[]? salt = null, byte[]? info = null)
    {
        ArgumentNullException.ThrowIfNull(ikm);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(outputLength);

        int hashLength = HashLength(hashAlgorithmName);
        Debug.Assert(hashLength <= 512 / 8, "hashLength is larger than expected, consider increasing this value or using regular allocation");

        // Constant comes from section 2.3 (the constraint on L in the Inputs section)
        int maxOkmLength = 255 * hashLength;
        if (outputLength > maxOkmLength)
            throw new ArgumentOutOfRangeException(nameof(outputLength), string.Format(Resources.OkmCanBeAtMostXBytes, maxOkmLength));

        Span<byte> prk = stackalloc byte[hashLength];

        ExtractCore(hashAlgorithmName, hashLength, ikm, salt, prk);

        byte[] result = new byte[outputLength];
        ExpandCore(hashAlgorithmName, hashLength, prk, result, info);

        return result;
    }

    /// <summary>
    /// Performs the key derivation HKDF Expand and Extract functions
    /// </summary>
    /// <param name="hashAlgorithmName">The hash algorithm used for HMAC operations.</param>
    /// <param name="ikm">The input keying material.</param>
    /// <param name="output">The output buffer representing output keying material.</param>
    /// <param name="salt">The salt value (a non-secret random value).</param>
    /// <param name="info">The context and application specific information (can be an empty span).</param>
    /// <exception cref="ArgumentException"><paramref name="ikm"/> is empty, or is larger than the maximum allowed length.</exception>
    public static void DeriveKey(HashAlgorithmName hashAlgorithmName, ReadOnlySpan<byte> ikm, Span<byte> output, ReadOnlySpan<byte> salt, ReadOnlySpan<byte> info)
    {
        int hashLength = HashLength(hashAlgorithmName);

        if (output.Length == 0)
            throw new ArgumentException(Resources.DestinationIsTooShort, nameof(output));

        // Constant comes from section 2.3 (the constraint on L in the Inputs section)
        int maxOkmLength = 255 * hashLength;
        if (output.Length > maxOkmLength)
            throw new ArgumentException(string.Format(Resources.OkmCanBeAtMostXBytes, maxOkmLength), nameof(output));

        Debug.Assert(hashLength <= 512 / 8, "hashLength is larger than expected, consider increasing this value or using regular allocation");
        Span<byte> prk = stackalloc byte[hashLength];

        ExtractCore(hashAlgorithmName, hashLength, ikm, salt, prk);
        ExpandCore(hashAlgorithmName, hashLength, prk, output, info);
    }

    static void GetHashAndReset(IncrementalHash hmac, Span<byte> output)
    {
        byte[] hash = hmac.GetHashAndReset();
        try
        {
            if (hash.Length != output.Length)
            {
                Debug.Fail("HMAC operation failed unexpectedly");
                throw new CryptographicException(Resources.CryptographicOperationError);
            }

            hash.AsSpan().CopyTo(output);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(hash);
        }
    }

    static int HashLength(HashAlgorithmName hashAlgorithmName)
    {
        if (hashAlgorithmName == HashAlgorithmName.SHA1)
            return 20;
        else if (hashAlgorithmName == HashAlgorithmName.SHA256)
            return 32;
        else if (hashAlgorithmName == HashAlgorithmName.SHA384)
            return 48;
        else if (hashAlgorithmName == HashAlgorithmName.SHA512)
            return 64;
        else if (hashAlgorithmName == HashAlgorithmName.MD5)
            return 16;
        else
            throw new ArgumentOutOfRangeException(nameof(hashAlgorithmName));
    }
}

#else

using System.Runtime.CompilerServices;

[assembly: TypeForwardedTo(typeof(HKDF))]

#endif
