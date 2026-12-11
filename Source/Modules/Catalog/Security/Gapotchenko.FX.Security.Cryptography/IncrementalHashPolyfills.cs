// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
// Portions © .NET Foundation and its Licensors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

#if NETCOREAPP2_1_OR_GREATER || NETSTANDARD2_1_OR_GREATER
#define TFF_INCREMENTALHASH_APPENDDATA_SPAN
#endif

#if NET5_0_OR_GREATER
#define TFF_INCREMENTALHASH_CREATEHMAC_SPAN
#endif

using System.Buffers;

namespace Gapotchenko.FX.Security.Cryptography;

/// <summary>
/// Provides polyfill extensions for <see cref="IncrementalHash"/> class.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class IncrementalHashPolyfills
{
    extension(IncrementalHash)
    {
        /// <summary>
        /// Create an <see cref="IncrementalHash"/> for the Hash-based Message Authentication Code (HMAC) algorithm
        /// utilizing the hash algorithm specified by hashAlgorithm, and a key specified by key.
        /// </summary>
        /// <param name="hashAlgorithm">The name of the hash algorithm to perform within the HMAC.</param>
        /// <param name="key">The secret key for the HMAC.</param>
        /// <returns>A hash instance to compute the hash algorithm specified by <paramref name="hashAlgorithm"/>.</returns>
        /// <exception cref="ArgumentException"><paramref name="hashAlgorithm"/>.<see cref="HashAlgorithmName.Name"/> is <see langword="null"/> or empty.</exception>
        /// <exception cref="CryptographicException"><paramref name="hashAlgorithm"/> is not a known hash algorithm.</exception>
        public static IncrementalHash CreateHMAC(HashAlgorithmName hashAlgorithm, ReadOnlySpan<byte> key)
        {
#if TFF_INCREMENTALHASH_CREATEHMAC_SPAN
            return IncrementalHash.CreateHMAC(hashAlgorithm, key);
#else
            byte[] keyArray = key.ToArray();
            try
            {
                return IncrementalHash.CreateHMAC(hashAlgorithm, keyArray);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(keyArray);
            }
#endif
        }
    }

    /// <summary>
    /// Appends the specified data to the hash.
    /// </summary>
    /// <param name="hash">The incremental hash instance.</param>
    /// <param name="data">The data to append.</param>
#if TFF_INCREMENTALHASH_APPENDDATA_SPAN
    [EditorBrowsable(EditorBrowsableState.Never)]
#endif
    public static void AppendData(
#if !TFF_INCREMENTALHASH_APPENDDATA_SPAN
        this
#endif
        IncrementalHash hash,
        ReadOnlySpan<byte> data)
    {
        ArgumentNullException.ThrowIfNull(hash);

#if TFF_INCREMENTALHASH_APPENDDATA_SPAN
        hash.AppendData(data);
#else
        var pool = ArrayPool<byte>.Shared;
        int bufferSize = Math.Min(data.Length, BufferSize);
        byte[] buffer = pool.Rent(bufferSize);
        try
        {
            do
            {
                int n = Math.Min(data.Length, bufferSize);
                data[..n].CopyTo(buffer);
                hash.AppendData(buffer, 0, n);
                data = data[n..];
            }
            while (!data.IsEmpty);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(buffer.AsSpan(0, bufferSize));
            pool.Return(buffer);
        }
#endif
    }

    const int BufferSize = 4096;
}
