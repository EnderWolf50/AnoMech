using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine.Group;

namespace AnoMech.Core.Native.Implementations.Interop;

// Whether a native SharedGroup (MapEffects' arena pieces) has actually finished streaming in on
// this client.
//
// TC API13 port: the API13 ClientStructs lacks most of what upstream reads here (child node
// instances, timeline state, Vfx/Light layout instances, the IsPrimary* functions), so this only
// reports id, flags and activation. It feeds log lines alone; nothing branches on it.
internal static unsafe class LayoutInstanceDiagnostics
{
    // ILayoutInstance.IsActive upstream; bit 4 of Flags3 in the API13 snapshot.
    public static bool IsActive(ILayoutInstance* inst) => (inst->Flags3 & 0x10) != 0;

    public static string Describe(uint layoutId)
    {
        var world = LayoutWorld.Instance();
        if (world == null) return "LayoutWorld null";
        var instance = LayoutWorld.GetLayoutInstanceStatic(InstanceType.SharedGroup, layoutId);
        if (instance == null) return "GetLayoutInstance returned null (no such SharedGroup instance on this client)";
        return Describe((SharedGroupLayoutInstance*)instance);
    }

    public static string Describe(SharedGroupLayoutInstance* sg)
    {
        if (sg == null) return "SharedGroupLayoutInstance null (SG context not attached to the actor yet)";
        var instance = (ILayoutInstance*)sg;
        var layer = instance->Layer;
        var layerDesc = layer == null ? "Layer=null" : $"Layer=0x{layer->LayerGroupId:X}(flags=0x{layer->Flags:X})";
        return $"{layerDesc} Id={instance->Id.Type}/{instance->Id.LayerKey:X}:{instance->Id.InstanceKey:X} SubId=0x{instance->SubId:X} "
             + $"Flags1-3=0x{instance->Flags1:X}/0x{instance->Flags2:X}/0x{instance->Flags3:X} IsActive={IsActive(instance)} (reduced on API13)";
    }

    public static string DescribeLive(uint layoutId)
    {
        if (LayoutWorld.Instance() == null || layoutId == 0) return "no SharedGroup";
        var instance = LayoutWorld.GetLayoutInstanceStatic(InstanceType.SharedGroup, layoutId);
        if (instance == null) return "SharedGroup not loaded";
        return $"SG active={IsActive(instance)} (live children not readable on API13)";
    }

    // shortcut: lists nothing on API13 (no ChildNodeInstance in its CS); port the child walk by raw offsets if live-effect debugging is needed.
    public static void CollectLiveEffects(ILayoutInstance* inst, int depth, List<string> into) { }
}
