using Opc.Ua;
using Opc.Ua.Server;
using System.Timers;

public sealed class SimulatorNodeManager : CustomNodeManager2
{
private BaseDataVariableState _counter = null!;
private BaseDataVariableState _random  = null!;
private BaseDataVariableState _sine    = null!;
    private double _angle;

    public SimulatorNodeManager(IServerInternal server, ApplicationConfiguration configuration)
        : base(server, configuration, "http://wonderbiz/simulator/")
    {
        SystemContext.NodeIdFactory = this;
    }

   public override void CreateAddressSpace(
    IDictionary<NodeId, IList<IReference>> externalReferences)
{
    // 1️⃣ Get ObjectsFolder
    var objectsFolder = ObjectIds.ObjectsFolder;

    // 2️⃣ Create your root folder
    var folder = CreateFolder("SimulatedSensors");

    // 3️⃣ LINK folder → ObjectsFolder (THIS WAS MISSING)
    if (!externalReferences.TryGetValue(objectsFolder, out var refs))
    {
        refs = new List<IReference>();
        externalReferences[objectsFolder] = refs;
    }

    refs.Add(new NodeStateReference(
        ReferenceTypeIds.Organizes,
        false,
        folder.NodeId
    ));

    folder.AddReference(
        ReferenceTypeIds.Organizes,
        true,
        objectsFolder
    );

    // 4️⃣ Create variables
    _counter = CreateVariable(folder, "Counter1", DataTypeIds.Int32, 0);
    _random  = CreateVariable(folder, "Random1",  DataTypeIds.Double, 0.0);
    _sine    = CreateVariable(folder, "Sine1",    DataTypeIds.Double, 0.0);

    StartSimulation();
}

    private void StartSimulation()
    {
        var timer = new System.Timers.Timer(1000);
        timer.Elapsed += (_, _) =>
        {
            _counter.Value = (int)_counter.Value + 1;
            _random.Value = Random.Shared.NextDouble() * 100;
            _sine.Value = Math.Sin(_angle) * 1500;
            _angle += 0.1;

            _counter.Timestamp = DateTime.UtcNow;
            _random.Timestamp = DateTime.UtcNow;
            _sine.Timestamp = DateTime.UtcNow;

            // 🔥 THIS triggers PubSub notifications
            _counter.ClearChangeMasks(SystemContext, false);
            _random.ClearChangeMasks(SystemContext, false);
            _sine.ClearChangeMasks(SystemContext, false);
        };
        timer.Start();
    }

    private FolderState CreateFolder(string name)
    {
        var folder = new FolderState(null)
        {
            NodeId = new NodeId(name, 2),
            BrowseName = new QualifiedName(name, 2),
            DisplayName = name,
            TypeDefinitionId = ObjectTypeIds.FolderType
        };

        AddPredefinedNode(SystemContext, folder);
        return folder;
    }

    private BaseDataVariableState CreateVariable(
        NodeState parent, string name, NodeId dataType, object initialValue)
    {
        var variable = new BaseDataVariableState(parent)
        {
            NodeId = new NodeId(name, 2),
            BrowseName = new QualifiedName(name, 2),
            DisplayName = name,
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
