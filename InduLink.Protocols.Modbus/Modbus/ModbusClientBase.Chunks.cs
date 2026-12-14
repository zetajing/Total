using System;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Exceptions;

namespace InduLink.Protocols.Modbus
{
    public abstract partial class ModbusClientBase
    {
        private const int MAX_BITS = 2000;
        private const int MAX_REGISTERS = 125;

        private Task<bool[]> ReadBitsInChunksAsync(
            ModbusArea area, ushort start, int length, CancellationToken token)
        {
            var master = Master;
            Func<byte, ushort, ushort, Task<bool[]>> read = area == ModbusArea.Coil
                ? master.ReadCoilsAsync : master.ReadInputsAsync;
            return ReadChunksAsync(start, length, MAX_BITS, read, token);
        }

        private Task<ushort[]> ReadRegistersInChunksAsync(
            ModbusArea area, ushort start, int length, CancellationToken token)
        {
            var master = Master;
            Func<byte, ushort, ushort, Task<ushort[]>> read = area == ModbusArea.InputRegister
                ? master.ReadInputRegistersAsync : master.ReadHoldingRegistersAsync;
            return ReadChunksAsync(start, length, MAX_REGISTERS, read, token);
        }

        private async Task<TValue[]> ReadChunksAsync<TValue>(
            ushort start, int length, int limit,
            Func<byte, ushort, ushort, Task<TValue[]>> read, CancellationToken token)
        {
            // 整段预检防止后续块地址在转换为 ushort 时回绕。
            ValidateAddressRange(start, length);
            var result = new TValue[length];
            int offset = 0;
            while (offset < length)
            {
                token.ThrowIfCancellationRequested();
                var count = (ushort)Math.Min(limit, length - offset);
                var address = (ushort)(start + offset);
                var chunk = await read(SlaveId, address, count).ConfigureAwait(false);
                if (chunk == null || chunk.Length < count)
                    throw new InduLinkProtocolException("Modbus 分块响应长度不足。");
                Array.Copy(chunk, 0, result, offset, count);
                offset += count;
            }
            return result;
        }

        /// <summary>校验读取范围是否超出 16 位地址空间。</summary>
        private static void ValidateAddressRange(ushort startAddress, int totalLength)
        {
            if (totalLength <= 0 || (long)startAddress + totalLength > ushort.MaxValue + 1L)
            {
                throw new InduLinkProtocolException("Modbus read range exceeds the 16-bit address space.");
            }
        }
    }
}
