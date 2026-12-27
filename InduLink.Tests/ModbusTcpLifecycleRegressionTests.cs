using System;
using System.IO;
using System.Buffers.Binary;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Exceptions;
using InduLink.Protocols.Modbus;
using NUnit.Framework;

namespace InduLink.Tests
{
    [TestFixture]
    public sealed class ModbusTcpLifecycleRegressionTests
    {
        private const int REGISTER_LIMIT = 125;
        private const int REQUEST_SIZE = 12;
        private const int RESPONSE_HEADER = 9;
        private const int ADDRESS_OFFSET = 8;
        private const int COUNT_OFFSET = 10;
        private const int LENGTH_OFFSET = 4;
        private const int BYTE_COUNT_OFFSET = 8;
        private const int PDU_OVERHEAD = 3;
        private const int ECHO_SIZE = 8;
        private const int TEST_SECONDS = 5;

        [Test]
        public async Task CheckSplitRegisterReadPreservesOriginalOrder()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TEST_SECONDS));
            var token = timeout.Token;
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var endpoint = (IPEndPoint)listener.LocalEndpoint;
            using var client = new ModbusTcpClient(new ModbusTcpClientOptions
            {
                DeviceId = "split", Host = endpoint.Address.ToString(), Port = endpoint.Port,
                DeviceProfile = ModbusDeviceProfiles.Generic
            });
            await client.ConnectAsync(token);
            using var peer = await listener.AcceptTcpClientAsync(token);
            var stream = peer.GetStream();

            // 逆序输入跨越一次报文上限，能同时发现分块偏移和结果排序错误。
            var indices = Enumerable.Range(0, REGISTER_LIMIT + 1).Reverse();
            var requests = indices.Select(index =>
                new ReadRequest(client.DeviceId, $"HR{index}", DataType.UInt16)).ToArray();
            var pending = client.ReadManyAsync(requests, token);
            await ReplyWithAddressesAsync(stream, 0, REGISTER_LIMIT, token);
            await ReplyWithAddressesAsync(stream, REGISTER_LIMIT, 1, token);

            var result = await pending.WaitAsync(token);
            Assert.AreEqual(requests.Length, result.Values.Count);
            for (int i = 0; i < requests.Length; i++)
                Assert.AreEqual((ushort)(REGISTER_LIMIT - i), result.Values[i].Value);
        }

        private static async Task ReplyWithAddressesAsync(
            NetworkStream stream, ushort start, ushort count, CancellationToken token)
        {
            var request = new byte[REQUEST_SIZE];
            await stream.ReadExactlyAsync(request, token);
            var address = BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(ADDRESS_OFFSET));
            var length = BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(COUNT_OFFSET));
            Assert.AreEqual(start, address);
            Assert.AreEqual(count, length);
            var size = count * sizeof(ushort);
            var response = new byte[RESPONSE_HEADER + size];
            Array.Copy(request, response, ECHO_SIZE);
            BinaryPrimitives.WriteUInt16BigEndian(
                response.AsSpan(LENGTH_OFFSET), (ushort)(size + PDU_OVERHEAD));
            response[BYTE_COUNT_OFFSET] = (byte)size;
            for (int i = 0; i < count; i++)
            {
                var offset = RESPONSE_HEADER + i * sizeof(ushort);
                BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(offset), (ushort)(start + i));
            }
            await stream.WriteAsync(response, token);
        }

        [TestCase("read")]
        [TestCase("batch")]
        [TestCase("write")]
        [TestCase("batch-write")]
        public async Task CancelledTransaction_AllowsDisconnectAndFreshRead(string operation)
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            using var client = new ModbusTcpClient(new ModbusTcpClientOptions
            {
                DeviceId = "modbus-cancel", Host = "127.0.0.1",
                Port = ((IPEndPoint)listener.LocalEndpoint).Port,
                DeviceProfile = ModbusDeviceProfiles.Generic, OperationTimeoutMilliseconds = 10000
            });
            await client.ConnectAsync(CancellationToken.None);
            using var peer = await listener.AcceptTcpClientAsync();
            using var cancellation = new CancellationTokenSource();
            var request = new ReadRequest(client.DeviceId, "HR0", DataType.UInt16);
            Task pending = operation == "batch-write"
                ? client.WriteManyAsync(new[] { new WriteRequest(client.DeviceId, "HR0", DataType.UInt16, (ushort)7) }, cancellation.Token)
                : operation == "write"
                ? client.WriteAsync(new WriteRequest(client.DeviceId, "HR0", DataType.UInt16, (ushort)7), cancellation.Token)
                : operation == "batch"
                    ? client.ReadManyAsync(new[] { request }, cancellation.Token)
                    : client.ReadAsync(request, cancellation.Token);
            try
            {
                var bytes = new byte[12];
                await peer.GetStream().ReadExactlyAsync(bytes).AsTask().WaitAsync(TimeSpan.FromSeconds(2));
                cancellation.Cancel();
                if (operation == "write" || operation == "batch-write")
                    Assert.ThrowsAsync<InduLinkWriteUncertainException>(async () => await pending.WaitAsync(TimeSpan.FromSeconds(2)));
                else
                    Assert.CatchAsync<OperationCanceledException>(async () => await pending.WaitAsync(TimeSpan.FromSeconds(2)));

                await client.DisconnectAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2));
                Assert.IsFalse(client.IsConnected);
                await client.ConnectAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2));
                using var replacement = await listener.AcceptTcpClientAsync();
                var next = client.ReadAsync(request, CancellationToken.None);
                await replacement.GetStream().ReadExactlyAsync(bytes).AsTask().WaitAsync(TimeSpan.FromSeconds(2));
                var response = new byte[] { bytes[0], bytes[1], 0, 0, 0, 5, bytes[6], 3, 2, 0, 42 };
                await replacement.GetStream().WriteAsync(response);
                var result = await next.WaitAsync(TimeSpan.FromSeconds(2));
                Assert.AreEqual(QualityStatus.Good, result.Quality);
                Assert.AreEqual((ushort)42, result.Value);
            }
            finally
            {
                cancellation.Cancel();
                peer.Dispose();
                try { await pending; } catch { }
            }
        }
    }
}
