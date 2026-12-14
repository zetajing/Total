using System;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Exceptions;
using PlcArea = S7.Net.DataType;

namespace InduLink.Protocols.S7
{
    public sealed partial class SiemensS7Client
    {
        public Task<T> ReadDbClassAsync<T>(int dbNumber, int startByteAddress = 0,
            CancellationToken cancellationToken = default(CancellationToken)) where T : class, new()
        {
            ValidateDbBlockArguments(dbNumber, startByteAddress);
            return ExecuteDbOperationAsync(token => ExecuteWithReconnectAsync(async inner =>
            {
                var value = await _plc.ReadClassAsync<T>(dbNumber, startByteAddress, inner).ConfigureAwait(false);
                if (value == null) throw new InduLinkProtocolException("S7 DB class read returned no data.");
                return value;
            }, token), cancellationToken);
        }

        /// <summary>
        /// Reads a native Siemens S7 STRING[n] value from a data block.
        /// The PLC stores two header bytes before the characters: reserved length and current length.
        /// </summary>
        /// <param name="dbNumber">The data block number.</param>
        /// <param name="startByteAddress">The byte offset of the STRING[n] header.</param>
        /// <param name="reservedLength">The STRING[n] maximum length, excluding the two header bytes.</param>
        /// <param name="cancellationToken">Cancels the read operation.</param>
        /// <returns>The characters currently stored in the PLC string.</returns>
        public Task<string> ReadDbStringAsync(
            int dbNumber,
            int startByteAddress,
            int reservedLength,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            ValidateDbBlockArguments(dbNumber, startByteAddress);
            S7StringCodec.ValidateReservedLength(reservedLength);
            return ExecuteDbOperationAsync(token => ExecuteWithReconnectAsync(async inner =>
            {
                var bytes = await _plc.ReadBytesAsync(
                    PlcArea.DataBlock,
                    dbNumber,
                    startByteAddress,
                    S7StringCodec.GetByteLength(reservedLength),
                    inner).ConfigureAwait(false);
                return S7StringCodec.Decode(bytes, reservedLength);
            }, token), cancellationToken);
        }

        /// <summary>
        /// Reads a native Siemens S7 STRING[n] value using a TIA Portal absolute DB address.
        /// Both DB2000.DBX6.0 and DB2000.DBB6 identify a string beginning at byte 6.
        /// </summary>
        /// <param name="address">A byte-aligned DB address such as DB2000.DBX6.0 or DB2000.DBB6.</param>
        /// <param name="reservedLength">The STRING[n] maximum length, excluding the two header bytes.</param>
        /// <param name="cancellationToken">Cancels the read operation.</param>
        /// <returns>The characters currently stored in the PLC string.</returns>
        public Task<string> ReadDbStringAsync(
            string address,
            int reservedLength,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            if (string.IsNullOrWhiteSpace(address))
                throw new ArgumentException("S7 string address is required.", nameof(address));

            var parsed = _parser.ParseTyped(address);
            if (parsed.Area != S7Area.Db)
                throw new InduLinkAddressParseException("S7 string address must point to a data block: " + address);
            if (parsed.IsBitAddress && parsed.BitOffset != 0)
                throw new InduLinkAddressParseException(
                    "S7 STRING must start at bit 0 of its byte address: " + address);

            return ReadDbStringAsync(parsed.DbNumber, parsed.ByteOffset, reservedLength, cancellationToken);
        }

        public Task<T> ReadDbClassAsync<T>(Func<T> factory, int dbNumber, int startByteAddress = 0,
            CancellationToken cancellationToken = default(CancellationToken)) where T : class
        {
            if (factory == null) throw new ArgumentNullException(nameof(factory));
            ValidateDbBlockArguments(dbNumber, startByteAddress);
            return ExecuteDbOperationAsync(token => ExecuteWithReconnectAsync(async inner =>
            {
                var value = await _plc.ReadClassAsync(factory, dbNumber, startByteAddress, inner).ConfigureAwait(false);
                if (value == null) throw new InduLinkProtocolException("S7 DB class read returned no data.");
                return value;
            }, token), cancellationToken);
        }

        public Task<int> ReadDbClassAsync(object instance, int dbNumber, int startByteAddress = 0,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            if (instance == null) throw new ArgumentNullException(nameof(instance));
            ValidateDbBlockArguments(dbNumber, startByteAddress);
            return ExecuteDbOperationAsync(token => ExecuteWithReconnectAsync(async inner =>
            {
                var result = await _plc.ReadClassAsync(instance, dbNumber, startByteAddress, inner).ConfigureAwait(false);
                return result.Item1;
            }, token), cancellationToken);
        }

        public Task WriteDbClassAsync(object value, int dbNumber, int startByteAddress = 0,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            ValidateDbBlockArguments(dbNumber, startByteAddress);
            return ExecuteDbOperationAsync(token => ExecuteWithReconnectAsync(async inner =>
            {
                await _plc.WriteClassAsync(value, dbNumber, startByteAddress, inner).ConfigureAwait(false);
                return true;
            }, token, _options.AutoReconnectWrites, true), cancellationToken);
        }

        private Task<T> ExecuteDbOperationAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
        {
            return ExecuteExclusiveAsync(async callerToken =>
            {
                using var timeout = new CancellationTokenSource(_options.OperationTimeoutMilliseconds);
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(callerToken, timeout.Token);
                try { return await operation(linked.Token).ConfigureAwait(false); }
                catch (OperationCanceledException) when (!callerToken.IsCancellationRequested && timeout.IsCancellationRequested)
                {
                    ClosePlc();
                    throw new InduLinkTimeoutException("S7 DB operation timed out.");
                }
            }, cancellationToken);
        }

        private static void ValidateDbBlockArguments(int dbNumber, int startByteAddress)
        {
            if (dbNumber <= 0) throw new ArgumentOutOfRangeException(nameof(dbNumber));
            if (startByteAddress < 0) throw new ArgumentOutOfRangeException(nameof(startByteAddress));
        }
    }
}
