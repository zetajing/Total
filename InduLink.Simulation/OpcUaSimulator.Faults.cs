using System;
using System.Threading;
using System.Threading.Tasks;
using Opc.Ua;

namespace InduLink.Simulation
{
    public sealed partial class OpcUaSimulator
    {
        private sealed partial class SimulatorServer
        {
            private readonly CancellationTokenSource _shutdown = new CancellationTokenSource();

            public void CancelDelays() => _shutdown.Cancel();

            protected override void Dispose(bool disposing)
            {
                if (disposing) _shutdown.Dispose();
                base.Dispose(disposing);
            }

            // 使用服务层回调，避免影响建立安全通道、发现服务以及命名空间查询。
            public override async Task<ReadResponse> ReadAsync(SecureChannelContext context, RequestHeader header,
                double maxAge, TimestampsToReturn timestamps, ReadValueIdCollection nodes, CancellationToken token)
            {
                int index = nodes.FindIndex(item => item.AttributeId == Attributes.Value &&
                    _owner._nodeIds.ContainsValue(item.NodeId));
                if (index < 0)
                    return await base.ReadAsync(context, header, maxAge, timestamps, nodes, token).ConfigureAwait(false);

                var fault = await PrepareRequestAsync(false, token).ConfigureAwait(false);
                if (fault == SimulationReadFault.Disconnect)
                {
                    await base.CloseSessionAsync(context, header, true, token).ConfigureAwait(false);
                    _owner.Faults.Record("读取时关闭会话");
                    throw new ServiceResultException(StatusCodes.BadSessionClosed);
                }

                var response = await base.ReadAsync(context, header, maxAge, timestamps, nodes, token).ConfigureAwait(false);
                if (index >= response.Results.Count) return response;
                var badNode = _owner._badReadNode;
                if (badNode != null && fault == SimulationReadFault.None)
                {
                    for (int i = 0; i < nodes.Count; i++)
                    {
                        if (nodes[i].NodeId != badNode || nodes[i].AttributeId != Attributes.Value) continue;
                        response.Results[i] = new DataValue(StatusCodes.BadNoCommunication);
                        _owner.Faults.Record("指定点位通信异常");
                    }
                }
                if (fault == SimulationReadFault.ShortResponse)
                {
                    response.Results.RemoveAt(index);
                    _owner.Faults.Record("读取结果缺少一项");
                }
                else if (fault == SimulationReadFault.CorruptValue)
                {
                    var value = response.Results[index];
                    value.Value = ChangeValue(value.Value);
                    _owner.Faults.Record("读取数据异常");
                }
                return response;
            }

            public override async Task<WriteResponse> WriteAsync(SecureChannelContext context, RequestHeader header,
                WriteValueCollection nodes, CancellationToken token)
            {
                bool hasPoint = nodes.Exists(item => item.AttributeId == Attributes.Value &&
                    _owner._nodeIds.ContainsValue(item.NodeId));
                if (!hasPoint) return await base.WriteAsync(context, header, nodes, token).ConfigureAwait(false);
                await PrepareRequestAsync(true, token).ConfigureAwait(false);
                var response = await base.WriteAsync(context, header, nodes, token).ConfigureAwait(false);
                // 仅在模拟点位写入确定成功后替换确认。权限错误等仍原样返回。
                for (int i = 0; i < response.Results.Count; i++)
                {
                    if (!StatusCode.IsGood(response.Results[i]) || nodes[i].AttributeId != Attributes.Value ||
                        !_owner._nodeIds.ContainsValue(nodes[i].NodeId)) continue;
                    if (_owner.Faults.TakeWriteFault()) throw new ServiceResultException(StatusCodes.BadTimeout);
                    break;
                }
                return response;
            }

            private async Task<SimulationReadFault> PrepareRequestAsync(bool isWrite, CancellationToken token)
            {
                var fault = _owner.Faults.Select(isWrite, out int delay);
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, _shutdown.Token);
                if (delay > 0) await Task.Delay(delay, linked.Token).ConfigureAwait(false);
                linked.Token.ThrowIfCancellationRequested();
                if (fault == SimulationReadFault.Timeout)
                {
                    _owner.Faults.Record("服务超时，未执行");
                    throw new ServiceResultException(StatusCodes.BadTimeout);
                }
                if (fault == SimulationReadFault.DeviceError)
                {
                    _owner.Faults.Record("设备故障，未执行");
                    throw new ServiceResultException(StatusCodes.BadDeviceFailure);
                }
                return fault;
            }

            private static object ChangeValue(object value)
            {
                return value switch
                {
                    bool flag => !flag,
                    short number => (short)(number ^ 1),
                    ushort number => (ushort)(number ^ 1),
                    int number => number ^ 1,
                    uint number => number ^ 1u,
                    float number => number == 0 ? 1f : -number,
                    double number => number == 0 ? 1d : -number,
                    string text => text + "!",
                    _ => value
                };
            }
        }
    }
}
