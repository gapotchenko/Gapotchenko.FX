// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
// Portions © .NET Foundation
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

#if NET9_0_OR_GREATER
#define TFF_CRYPTOGRAPHICOPERATIONS_HASHDATA
#define TFF_CRYPTOGRAPHICOPERATIONS_HMACDATA
#endif

#if NET11_0_OR_GREATER
#define TFF_CRYPTOGRAPHICOPERATIONS_VERIFYHMAC
#endif

using Gapotchenko.FX.Security.Cryptography.Properties;
using System.Runtime.CompilerServices;

namespace Gapotchenko.FX.Security.Cryptography;

/// <summary>
/// Provides polyfill extensions for <see cref="CryptographicOperations"/> class.
/// </summary>
public static class CryptographicOperationsPolyfills
{
    extension(CryptographicOperations)
    {
        /// <summary>
        /// Fills the provided buffer with default <typeparamref name="T"/> values.
        /// </summary>
        /// <remarks>
        /// This method exists to future-proof against potential optimizations in the .NET runtime that could eliminate memory writes that are not followed by memory reads. 
        /// </remarks>
        /// <param name="buffer">The buffer to fill with default <typeparamref name="T"/> values.</param>
        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        public static void ZeroMemory<T>(Span<T> buffer)
        {
            // NoOptimize to prevent the optimizer from deciding this call is unnecessary
            // NoInlining to prevent the inliner from forgetting that the method was no-optimize
            buffer.Clear();
        }

        #region HashData

        /// <summary>
        /// Computes the hash of data.
        /// </summary>
        /// <param name="hashAlgorithm">The algorithm used to compute the hash.</param>
        /// <param name="source">The data to hash.</param>
        /// <returns>The hash of the data.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
        public static byte[] HashData(HashAlgorithmName hashAlgorithm, byte[] source)
        {
#if TFF_CRYPTOGRAPHICOPERATIONS_HASHDATA
            return CryptographicOperations.HashData(hashAlgorithm, source);
#else
            ArgumentNullException.ThrowIfNull(source);

            return HashDataCore(hashAlgorithm, source);
#endif
        }

        /// <summary>
        /// Computes the hash of data.
        /// </summary>
        /// <param name="hashAlgorithm">The algorithm used to compute the hash.</param>
        /// <param name="source">The data to hash.</param>
        /// <returns>The hash of the data.</returns>
        public static byte[] HashData(HashAlgorithmName hashAlgorithm, ReadOnlySpan<byte> source)
        {
#if TFF_CRYPTOGRAPHICOPERATIONS_HASHDATA
            return CryptographicOperations.HashData(hashAlgorithm, source);
#else
            return HashDataCore(hashAlgorithm, source);
#endif
        }

        /// <summary>
        /// Computes the hash of data into a destination buffer.
        /// </summary>
        /// <param name="hashAlgorithm">The algorithm used to compute the hash.</param>
        /// <param name="source">The data to hash.</param>
        /// <param name="destination">The buffer to receive the hash value.</param>
        /// <returns>The total number of bytes written to <paramref name="destination"/>.</returns>
        public static int HashData(HashAlgorithmName hashAlgorithm, ReadOnlySpan<byte> source, Span<byte> destination)
        {
#if TFF_CRYPTOGRAPHICOPERATIONS_HASHDATA
            return CryptographicOperations.HashData(hashAlgorithm, source, destination);
#else
            if (!TryHashDataCore(hashAlgorithm, source, destination, out int bytesWritten))
                throw new ArgumentException(Properties.Resources.DestinationIsTooShort, nameof(destination));

            return bytesWritten;
#endif
        }

        /// <summary>
        /// Attempts to compute the hash of data into a destination buffer.
        /// </summary>
        /// <param name="hashAlgorithm">The algorithm used to compute the hash.</param>
        /// <param name="source">The data to hash.</param>
        /// <param name="destination">The buffer to receive the hash value.</param>
        /// <param name="bytesWritten">When this method returns, contains the number of bytes written to <paramref name="destination"/>.</param>
        /// <returns><see langword="false"/> if <paramref name="destination"/> is too small; otherwise, <see langword="true"/>.</returns>
        public static bool TryHashData(
            HashAlgorithmName hashAlgorithm,
            ReadOnlySpan<byte> source,
            Span<byte> destination,
            out int bytesWritten)
        {
#if TFF_CRYPTOGRAPHICOPERATIONS_HASHDATA
            return CryptographicOperations.TryHashData(hashAlgorithm, source, destination, out bytesWritten);
#else
            return TryHashDataCore(hashAlgorithm, source, destination, out bytesWritten);
#endif
        }

        #endregion

        #region HmacData

        /// <summary>
        /// Computes the HMAC of data.
        /// </summary>
        /// <param name="hashAlgorithm">The algorithm used to compute the HMAC.</param>
        /// <param name="key">The secret key for the HMAC.</param>
        /// <param name="source">The data to compute the HMAC over.</param>
        /// <returns>The HMAC of the data.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
        public static byte[] HmacData(HashAlgorithmName hashAlgorithm, byte[] key, byte[] source)
        {
#if TFF_CRYPTOGRAPHICOPERATIONS_HMACDATA
            return CryptographicOperations.HmacData(hashAlgorithm, key, source);
#else
            ArgumentNullException.ThrowIfNull(key);
            ArgumentNullException.ThrowIfNull(source);

            return HmacDataCore(hashAlgorithm, key, source);
#endif
        }

        /// <summary>
        /// Computes the HMAC of data.
        /// </summary>
        /// <param name="hashAlgorithm">The algorithm used to compute the HMAC.</param>
        /// <param name="key">The secret key for the HMAC.</param>
        /// <param name="source">The data to compute the HMAC over.</param>
        /// <returns>The HMAC of the data.</returns>
        public static byte[] HmacData(HashAlgorithmName hashAlgorithm, ReadOnlySpan<byte> key, ReadOnlySpan<byte> source)
        {
#if TFF_CRYPTOGRAPHICOPERATIONS_HMACDATA
            return CryptographicOperations.HmacData(hashAlgorithm, key, source);
#else
            return HmacDataCore(hashAlgorithm, key, source);
#endif
        }

        /// <summary>
        /// Computes the HMAC of data into a destination buffer.
        /// </summary>
        /// <param name="hashAlgorithm">The algorithm used to compute the HMAC.</param>
        /// <param name="key">The secret key for the HMAC.</param>
        /// <param name="source">The data to compute the HMAC over.</param>
        /// <param name="destination">The buffer to receive the HMAC value.</param>
        /// <returns>The total number of bytes written to <paramref name="destination"/>.</returns>
        public static int HmacData(
            HashAlgorithmName hashAlgorithm,
            ReadOnlySpan<byte> key,
            ReadOnlySpan<byte> source,
            Span<byte> destination)
        {
#if TFF_CRYPTOGRAPHICOPERATIONS_HMACDATA
            return CryptographicOperations.HmacData(hashAlgorithm, key, source, destination);
#else
            if (!TryHmacDataCore(hashAlgorithm, key, source, destination, out int bytesWritten))
                throw new ArgumentException(Properties.Resources.DestinationIsTooShort, nameof(destination));

            return bytesWritten;
#endif
        }

        /// <summary>
        /// Attempts to compute the HMAC of data into a destination buffer.
        /// </summary>
        /// <param name="hashAlgorithm">The algorithm used to compute the HMAC.</param>
        /// <param name="key">The secret key for the HMAC.</param>
        /// <param name="source">The data to compute the HMAC over.</param>
        /// <param name="destination">The buffer to receive the HMAC value.</param>
        /// <param name="bytesWritten">When this method returns, contains the number of bytes written to <paramref name="destination"/>.</param>
        /// <returns><see langword="false"/> if <paramref name="destination"/> is too small; otherwise, <see langword="true"/>.</returns>
        public static bool TryHmacData(
            HashAlgorithmName hashAlgorithm,
            ReadOnlySpan<byte> key,
            ReadOnlySpan<byte> source,
            Span<byte> destination,
            out int bytesWritten)
        {
#if TFF_CRYPTOGRAPHICOPERATIONS_HMACDATA
            return CryptographicOperations.TryHmacData(hashAlgorithm, key, source, destination, out bytesWritten);
#else
            return TryHmacDataCore(hashAlgorithm, key, source, destination, out bytesWritten);
#endif
        }

        #endregion

        #region VerifyHmac

        /// <summary>
        /// Verifies the HMAC of data.
        /// </summary>
        /// <param name="hashAlgorithm">The algorithm used to compute the HMAC.</param>
        /// <param name="key">The secret key for the HMAC.</param>
        /// <param name="source">The data to compute the HMAC over.</param>
        /// <param name="hash">The HMAC to compare against.</param>
        /// <returns><see langword="true"/> if the computed HMAC equals <paramref name="hash"/>; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="key"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="hash"/> is <see langword="null"/>.</exception>
        public static bool VerifyHmac(HashAlgorithmName hashAlgorithm, byte[] key, byte[] source, byte[] hash)
        {
#if TFF_CRYPTOGRAPHICOPERATIONS_VERIFYHMAC
            return CryptographicOperations.VerifyHmac(hashAlgorithm, key, source, hash);
#else
            ArgumentNullException.ThrowIfNull(key);
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(hash);

            return VerifyHmacCore(hashAlgorithm, key, source, hash);
#endif
        }

        /// <summary>
        /// Verifies the HMAC of data.
        /// </summary>
        /// <param name="hashAlgorithm">The algorithm used to compute the HMAC.</param>
        /// <param name="key">The secret key for the HMAC.</param>
        /// <param name="source">The data to compute the HMAC over.</param>
        /// <param name="hash">The HMAC to compare against.</param>
        /// <returns><see langword="true"/> if the computed HMAC equals <paramref name="hash"/>; otherwise, <see langword="false"/>.</returns>
        public static bool VerifyHmac(
            HashAlgorithmName hashAlgorithm,
            ReadOnlySpan<byte> key,
            ReadOnlySpan<byte> source,
            ReadOnlySpan<byte> hash)
        {
#if TFF_CRYPTOGRAPHICOPERATIONS_VERIFYHMAC
            return CryptographicOperations.VerifyHmac(hashAlgorithm, key, source, hash);
#else
            return VerifyHmacCore(hashAlgorithm, key, source, hash);
#endif
        }

        #endregion
    }

#if !TFF_CRYPTOGRAPHICOPERATIONS_HASHDATA

    static byte[] HashDataCore(HashAlgorithmName hashAlgorithm, ReadOnlySpan<byte> source)
    {
        ArgumentException.ThrowIfNullOrEmpty(hashAlgorithm.Name, nameof(hashAlgorithm));

        using var hash = IncrementalHash.CreateHash(hashAlgorithm);
        hash.AppendData(source);
        return hash.GetHashAndReset();
    }

    static bool TryHashDataCore(
        HashAlgorithmName hashAlgorithm,
        ReadOnlySpan<byte> source,
        Span<byte> destination,
        out int bytesWritten)
    {
        byte[] hash = HashDataCore(hashAlgorithm, source);
        try
        {
            if (destination.Length < hash.Length)
            {
                bytesWritten = 0;
                return false;
            }

            hash.AsSpan().CopyTo(destination);
            bytesWritten = hash.Length;
            return true;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(hash);
        }
    }

#endif

#if !TFF_CRYPTOGRAPHICOPERATIONS_HMACDATA

    static byte[] HmacDataCore(HashAlgorithmName hashAlgorithm, ReadOnlySpan<byte> key, ReadOnlySpan<byte> source)
    {
        ArgumentException.ThrowIfNullOrEmpty(hashAlgorithm.Name, nameof(hashAlgorithm));

        using var hmac = IncrementalHash.CreateHMAC(hashAlgorithm, key);
        hmac.AppendData(source);
        return hmac.GetHashAndReset();
    }

    static bool TryHmacDataCore(
        HashAlgorithmName hashAlgorithm,
        ReadOnlySpan<byte> key,
        ReadOnlySpan<byte> source,
        Span<byte> destination,
        out int bytesWritten)
    {
        byte[] hmac = HmacDataCore(hashAlgorithm, key, source);
        try
        {
            if (destination.Length < hmac.Length)
            {
                bytesWritten = 0;
                return false;
            }

            hmac.AsSpan().CopyTo(destination);
            bytesWritten = hmac.Length;
            return true;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(hmac);
        }
    }

#endif

#if !TFF_CRYPTOGRAPHICOPERATIONS_VERIFYHMAC

    static bool VerifyHmacCore(
        HashAlgorithmName hashAlgorithm,
        ReadOnlySpan<byte> key,
        ReadOnlySpan<byte> source,
        ReadOnlySpan<byte> hash)
    {
        byte[] computedHash =
#if TFF_CRYPTOGRAPHICOPERATIONS_HMACDATA
            CryptographicOperations.HmacData(hashAlgorithm, key, source);
#else
            HmacDataCore(hashAlgorithm, key, source);
#endif
        try
        {
            if (hash.Length != computedHash.Length)
                throw new ArgumentException(string.Format(Resources.HashMustBeXBytes, computedHash.Length), nameof(hash));

            return CryptographicOperations.FixedTimeEquals(computedHash, hash);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(computedHash);
        }
    }

#endif
}
