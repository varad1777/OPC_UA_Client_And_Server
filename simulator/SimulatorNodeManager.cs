using Opc.Ua;
using Opc.Ua.Server;
using System;
using System.Collections.Generic;
using System.Timers;

public sealed class SimulatorNodeManager : CustomNodeManager2
{
    private BaseDataVariableState _voltage = null!;
    private BaseDataVariableState _temperature = null!;
    private BaseDataVariableState _rpm = null!;
    private double _angle;

    // REQUIRED to store external references
    private IDictionary<NodeId, IList<IReference>> _externalReferences = null!;

    public SimulatorNodeManager(
        IServerInternal server,
        ApplicationConfiguration configuration)
        : base(server, configuration, "http://wonderbiz/simulator/")
    {
        SystemContext.NodeIdFactory = this;
    }

    public override void CreateAddressSpace(
        IDictionary<NodeId, IList<IReference>> externalReferences)
    {
        // 🔑 Save for later use
        _externalReferences = externalReferences;

        var objects = ObjectIds.ObjectsFolder;

        // ─── Plant ──────────────────────────────
        var plant = CreateFolder(
            objects,
            "MUMBAI_PLANT",
            "Plant=MUMBAI_PLANT"
        );

        // ─── Line ───────────────────────────────
        var line = CreateFolder(
            plant.NodeId,
            "ASSEMBLY_01",
            "Plant=MUMBAI_PLANT/Line=ASSEMBLY_01"
        );

        // ─── Machine ────────────────────────────
        var machine = CreateFolder(
            line.NodeId,
            "CNC_02",
            "Plant=MUMBAI_PLANT/Line=ASSEMBLY_01/Machine=CNC_02"
        );

        // ─── Signals ────────────────────────────
        _voltage = CreateVariable(
            machine,
            "VOLTAGE",
            "Plant=MUMBAI_PLANT/Line=ASSEMBLY_01/Machine=CNC_02/Signal=VOLTAGE",
            DataTypeIds.Double,
            415.0
        );

        _temperature = CreateVariable(
            machine,
            "TEMP",
            "Plant=MUMBAI_PLANT/Line=ASSEMBLY_01/Machine=CNC_02/Signal=TEMP",
            DataTypeIds.Double,
            35.0
        );

        _rpm = CreateVariable(
            machine,
            "RPM",
            "Plant=MUMBAI_PLANT/Line=ASSEMBLY_01/Machine=CNC_02/Signal=RPM",
            DataTypeIds.Double,
            0.0
        );

        StartSimulation();
    }

    // ─────────────────────────────────────────────
    // Simulation
    // ─────────────────────────────────────────────
    private void StartSimulation()
{
    var timer = new System.Timers.Timer(1000);
    timer.Elapsed += (_, _) =>
    {
        // ─── Generate fluctuating values within your ranges ───
        _voltage.Value = 22 + Random.Shared.NextDouble() * (26 - 22);        // 22 - 26 V
        _temperature.Value = 25 + Random.Shared.NextDouble() * (32 - 25);    // 25 - 32 °C
        _rpm.Value = 100 + Random.Shared.NextDouble() * (600 - 100);         // 100 - 600 RPM

        _angle += 0.1; // Optional: keep sine-based variation if you want smooth changes

        var now = DateTime.UtcNow;

        _voltage.Timestamp = now;
        _temperature.Timestamp = now;
        _rpm.Timestamp = now;

        // Notify OPC UA clients / subscriptions
        _voltage.ClearChangeMasks(SystemContext, false);
        _temperature.ClearChangeMasks(SystemContext, false);
        _rpm.ClearChangeMasks(SystemContext, false);
    };

    timer.AutoReset = true;
    timer.Start();
}


    // ─────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────
    private FolderState CreateFolder(
        NodeId parentId,
        string browseName,
        string nodeId)
    {
        var folder = new FolderState(null)
        {
            NodeId = new NodeId(nodeId, 2),
            BrowseName = new QualifiedName(browseName, 2),
            DisplayName = browseName,
            TypeDefinitionId = ObjectTypeIds.FolderType
        };

        AddPredefinedNode(SystemContext, folder);

        // Parent → Child
        folder.AddReference(ReferenceTypeIds.Organizes, true, parentId);

        if (!_externalReferences.TryGetValue(parentId, out var refs))
        {
            refs = new List<IReference>();
            _externalReferences[parentId] = refs;
        }

        refs.Add(new NodeStateReference(
            ReferenceTypeIds.Organizes,
            false,
            folder.NodeId
        ));

        return folder;
    }

    private BaseDataVariableState CreateVariable(
        NodeState parent,
        string browseName,
        string nodeId,
        NodeId dataType,
        object initialValue)
    {
        var variable = new BaseDataVariableState(parent)
        {
            NodeId = new NodeId(nodeId, 2),
            BrowseName = new QualifiedName(browseName, 2),
            DisplayName = browseName,
            DataType = dataType,
            Value = initialValue,
            StatusCode = StatusCodes.Good,
            AccessLevel = AccessLevels.CurrentRead,
            UserAccessLevel = AccessLevels.CurrentRead
        };

        parent.AddChild(variable);
        AddPredefinedNode(SystemContext, variable);

        return variable;
    }
}
