using OpcUa.Application.Configuration;
using OpcUa.Application.DTOs;
using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;

namespace OpcUa.Application.Interfaces
{

    public interface IOpcClient
{
    Task ConnectAsync(string serverUrl, CancellationToken ct = default);
    Task<object?> ReadNodeAsync(string nodeId, CancellationToken ct = default);
    Task<bool> WriteNodeAsync(string nodeId, object value, CancellationToken ct = default);
    Task SubscribeToNodeAsync(string nodeId,
            Func<string, object, Task> onValueChanged,
            CancellationToken ct = default);
    bool IsConnected { get; }
    Task DisconnectAsync();
    void BrowseRecursive(NodeId nodeId, int indent);
    void BrowseAndPrint();
}


}

// ConnectAsync
// ReadNodeAsync
// WriteNodeAsync
// DisconnectAsync