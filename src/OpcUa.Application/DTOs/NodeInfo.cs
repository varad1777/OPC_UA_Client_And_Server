using System;
using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;

namespace OpcUa.Application.DTOs
{
    public class NodeInfo
        {
            public NodeId NodeId { get; set; } = default!;
            public string BrowseName { get; set; } = string.Empty;
            public string DisplayName { get; set; } = string.Empty;
            public NodeClass NodeClass { get; set; }
        }
}