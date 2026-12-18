using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Opc.Ua;
using Opc.Ua.Server;

namespace ChainView;

public class EdgeNodeManager : AsyncCustomNodeManager
{
    public EdgeNodeManager(IServerInternal server, ApplicationConfiguration configuration)
        : base(server, configuration, "http://edgecontroller/UA/")
    {
    }

    public override async ValueTask CreateAddressSpaceAsync(
        IDictionary<NodeId, IList<IReference>> externalReferences,
        CancellationToken cancellationToken)
    {
        await base.CreateAddressSpaceAsync(externalReferences, cancellationToken);

        // Root folder
        var root = CreateFolder(null, "EdgeController", "EdgeController");
        root.AddReference(ReferenceTypeIds.Organizes, true, ObjectIds.ObjectsFolder);

        // Register root (children stay attached via AddChild)
#pragma warning disable CS0618 // Type or member is obsolete
        await AddPredefinedNodeAsync(SystemContext, root, cancellationToken);
#pragma warning restore CS0618
        
        // Devices folder
        var devices = CreateFolder(root, "Devices", "Devices");

        // Example device
        var device = CreateObject(devices, "Device1", "Device1");

        // Example variables
        CreateVariable(device, "Status", "Status", DataTypeIds.Int32, ValueRanks.Scalar, 0);
        CreateVariable(device, "Temperature", "Temperature", DataTypeIds.Double, ValueRanks.Scalar, 0.0);

        // Endpoints folder
        var endpoints = CreateFolder(root, "Endpoints", "Endpoints");
    }

    private FolderState CreateFolder(NodeState parent, string path, string name)
    {
        var folder = new FolderState(parent)
        {
            SymbolicName = name,
            ReferenceTypeId = ReferenceTypeIds.Organizes,
            TypeDefinitionId = ObjectTypeIds.FolderType,
            NodeId = new NodeId(path, NamespaceIndex),
            BrowseName = new QualifiedName(name, NamespaceIndex),
            DisplayName = LocalizedText.From(name),
            WriteMask = AttributeWriteMask.None,
            UserWriteMask = AttributeWriteMask.None,
            EventNotifier = EventNotifiers.None
        };

        if (parent != null)
            parent.AddChild(folder);

        return folder;
    }

    private BaseObjectState CreateObject(NodeState parent, string path, string name)
    {
        var obj = new BaseObjectState(parent)
        {
            SymbolicName = name,
            ReferenceTypeId = ReferenceTypeIds.Organizes,
            TypeDefinitionId = ObjectTypeIds.BaseObjectType,
            NodeId = new NodeId(path, NamespaceIndex),
            BrowseName = new QualifiedName(name, NamespaceIndex),
            DisplayName = LocalizedText.From(name),
            WriteMask = AttributeWriteMask.None,
            UserWriteMask = AttributeWriteMask.None,
            EventNotifier = EventNotifiers.None
        };

        if (parent != null)
            parent.AddChild(obj);

        return obj;
    }

    private BaseDataVariableState CreateVariable(
        NodeState parent,
        string path,
        string name,
        NodeId dataType,
        int valueRank,
        object initialValue)
    {
        var variable = new BaseDataVariableState(parent)
        {
            SymbolicName = name,
            ReferenceTypeId = ReferenceTypeIds.Organizes,
            TypeDefinitionId = VariableTypeIds.BaseDataVariableType,
            NodeId = new NodeId(path, NamespaceIndex),
            BrowseName = new QualifiedName(name, NamespaceIndex),
            DisplayName = LocalizedText.From(name),
            WriteMask = AttributeWriteMask.DisplayName | AttributeWriteMask.Description,
            UserWriteMask = AttributeWriteMask.DisplayName | AttributeWriteMask.Description,
            DataType = dataType,
            ValueRank = valueRank,
            AccessLevel = AccessLevels.CurrentReadOrWrite,
            UserAccessLevel = AccessLevels.CurrentReadOrWrite,
            Historizing = false,
            Value = (Variant)initialValue,
            StatusCode = StatusCodes.Good,
            Timestamp = DateTime.UtcNow
        };

        if (parent != null)
            parent.AddChild(variable);

        return variable;
    }
}