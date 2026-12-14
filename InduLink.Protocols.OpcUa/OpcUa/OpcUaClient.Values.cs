using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InduLink.Abstractions;
using InduLink.Exceptions;
using Opc.Ua;
using DataValue = InduLink.Abstractions.DataValue;
using ReadRequest = InduLink.Abstractions.ReadRequest;
using System.Globalization;
using UaDataValue = Opc.Ua.DataValue;
using WriteRequest = InduLink.Abstractions.WriteRequest;

namespace InduLink.Protocols.OpcUa
{
    // 读写共用类型转换，避免订阅和主动读取对同一节点给出不同结果。
    public sealed partial class OpcUaClient
    {
        protected override async Task<DataValue> ReadCoreAsync(ReadRequest request, CancellationToken cancellationToken)
        {
            var result = await ReadManyCoreAsync(new[] { request }, cancellationToken).ConfigureAwait(false);
            return result.Values[0];
        }

        protected override async Task<BatchReadResult> ReadManyCoreAsync(
            IReadOnlyCollection<ReadRequest> requests,
            CancellationToken cancellationToken)
        {
            var session = GetConnectedSession();
            var list = requests.ToList();
            var nodes = new ReadValueIdCollection(list.Select(x => new ReadValueId
            {
                NodeId = ParseNodeId(x.Address), AttributeId = Attributes.Value
            }));
            var response = await session.ReadAsync(
                null,
                0,
                TimestampsToReturn.Both,
                nodes,
                cancellationToken).ConfigureAwait(false);
            var values = response.Results;
            var diagnostics = response.DiagnosticInfos;
            ClientBase.ValidateResponse(values, nodes);
            ClientBase.ValidateDiagnosticInfos(diagnostics, nodes);
            var result = new List<DataValue>(list.Count);
            for (var i = 0; i < list.Count; i++) result.Add(ConvertValue(list[i], values[i]));
            return new BatchReadResult(result);
        }

        protected override Task WriteCoreAsync(WriteRequest request, CancellationToken cancellationToken)
        {
            return WriteManyCoreAsync(new[] { request }, cancellationToken);
        }

        protected override async Task WriteManyCoreAsync(
            IReadOnlyCollection<WriteRequest> requests,
            CancellationToken cancellationToken)
        {
            var session = GetConnectedSession();
            var writes = new WriteValueCollection(requests.Select(x => new WriteValue
            {
                NodeId = ParseNodeId(x.Address), AttributeId = Attributes.Value,
                Value = new UaDataValue(new Variant(ConvertForWrite(x)))
            }));
            var response = await session.WriteAsync(null, writes, cancellationToken).ConfigureAwait(false);
            var results = response.Results;
            var diagnostics = response.DiagnosticInfos;
            ClientBase.ValidateResponse(results, writes);
            ClientBase.ValidateDiagnosticInfos(diagnostics, writes);
            for (var i = 0; i < results.Count; i++)
                if (StatusCode.IsBad(results[i])) throw new InduLinkProtocolException("OPC UA write failed: " + results[i]);
        }

        public static NodeId ParseNodeId(string address)
        {
            try { return NodeId.Parse(address); }
            catch (Exception ex) { throw new InduLinkAddressParseException("Invalid OPC UA NodeId: " + address, ex); }
        }

        internal static object ConvertForWrite(WriteRequest request)
        {
            try
            {
                switch (request.DataType)
                {
                    case DataType.Bool: return Convert.ToBoolean(request.Value, CultureInfo.InvariantCulture);
                    case DataType.Byte: return Convert.ToByte(request.Value, CultureInfo.InvariantCulture);
                    case DataType.SByte: return Convert.ToSByte(request.Value, CultureInfo.InvariantCulture);
                    case DataType.Char: return Convert.ToChar(request.Value, CultureInfo.InvariantCulture).ToString();
                    case DataType.Int16: return Convert.ToInt16(request.Value, CultureInfo.InvariantCulture);
                    case DataType.UInt16: return Convert.ToUInt16(request.Value, CultureInfo.InvariantCulture);
                    case DataType.Int32: return Convert.ToInt32(request.Value, CultureInfo.InvariantCulture);
                    case DataType.UInt32: return Convert.ToUInt32(request.Value, CultureInfo.InvariantCulture);
                    case DataType.Int64: return Convert.ToInt64(request.Value, CultureInfo.InvariantCulture);
                    case DataType.UInt64: return Convert.ToUInt64(request.Value, CultureInfo.InvariantCulture);
                    case DataType.Float: return Convert.ToSingle(request.Value, CultureInfo.InvariantCulture);
                    case DataType.Double: return Convert.ToDouble(request.Value, CultureInfo.InvariantCulture);
                    case DataType.String: return Convert.ToString(request.Value, CultureInfo.InvariantCulture);
                    case DataType.ByteArray:
                        var bytes = request.Value as byte[];
                        if (bytes == null) throw new InvalidCastException("ByteArray requires byte[].");
                        return bytes;
                    default: throw new NotSupportedException("Unsupported OPC UA data type: " + request.DataType);
                }
            }
            catch (Exception ex) when (!(ex is InduLinkDataConversionException))
            { throw new InduLinkDataConversionException("Cannot convert OPC UA write value to " + request.DataType + ".", ex); }
        }

        private static DataValue ConvertValue(ReadRequest request, UaDataValue source)
        {
            var timestamp = source.SourceTimestamp == DateTime.MinValue ? DateTimeOffset.UtcNow : new DateTimeOffset(source.SourceTimestamp);
            if (StatusCode.IsBad(source.StatusCode))
                return new DataValue(request.Address, request.DataType, null, null, QualityStatus.Bad, timestamp, source.StatusCode.ToString());
            try
            {
                object value;
                var raw = source.Value as byte[];
                switch (request.DataType)
                {
                    case DataType.Bool: value = Convert.ToBoolean(source.Value, CultureInfo.InvariantCulture); break;
                    case DataType.Byte: value = Convert.ToByte(source.Value, CultureInfo.InvariantCulture); break;
                    case DataType.SByte: value = Convert.ToSByte(source.Value, CultureInfo.InvariantCulture); break;
                    case DataType.Char: value = Convert.ToChar(source.Value, CultureInfo.InvariantCulture); break;
                    case DataType.Int16: value = Convert.ToInt16(source.Value, CultureInfo.InvariantCulture); break;
                    case DataType.UInt16: value = Convert.ToUInt16(source.Value, CultureInfo.InvariantCulture); break;
                    case DataType.Int32: value = Convert.ToInt32(source.Value, CultureInfo.InvariantCulture); break;
                    case DataType.UInt32: value = Convert.ToUInt32(source.Value, CultureInfo.InvariantCulture); break;
                    case DataType.Int64: value = Convert.ToInt64(source.Value, CultureInfo.InvariantCulture); break;
                    case DataType.UInt64: value = Convert.ToUInt64(source.Value, CultureInfo.InvariantCulture); break;
                    case DataType.Float: value = Convert.ToSingle(source.Value, CultureInfo.InvariantCulture); break;
                    case DataType.Double: value = Convert.ToDouble(source.Value, CultureInfo.InvariantCulture); break;
                    case DataType.String: value = Convert.ToString(source.Value, CultureInfo.InvariantCulture); break;
                    case DataType.ByteArray: value = raw ?? throw new InvalidCastException("OPC UA value is not a byte array."); break;
                    default: throw new NotSupportedException();
                }
                return new DataValue(request.Address, request.DataType, value, raw, QualityStatus.Good, timestamp, null);
            }
            catch (Exception ex)
            { return new DataValue(request.Address, request.DataType, null, null, QualityStatus.Bad, timestamp, ex.Message); }
        }
    }
}
