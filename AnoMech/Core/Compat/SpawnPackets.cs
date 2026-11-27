using System.Numerics;
using System.Runtime.InteropServices;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

// TC API13 port: the ClientStructs that TC Dalamud 13 ships predates these packets, so they are
// carried here in CS's own namespace, letting upstream's `using` lines resolve unchanged. Layouts
// are CS a318c0b (Game/Network/SpawnPackets.cs) without its source-generated arrays; upstream
// AnoMech writes those by raw offset anyway. Checked against the TC 2026.11.05 binary:
// HandleSpawnNpcPacket copies 0x290 bytes and reads SpawnIndex (+0x6E), SubKind (+0x72) and
// OwnerId (+0x44) of Common at the offsets below.
namespace FFXIVClientStructs.FFXIV.Client.Game.Network;

[StructLayout(LayoutKind.Explicit, Size = 0x290)]
public struct SpawnNpcPacket
{
    [FieldOffset(0x00)] public uint GimmickId;
    [FieldOffset(0x04)] public uint EventNpcInstanceId;
    [FieldOffset(0x08)] public byte CharacterDataFlags;
    [FieldOffset(0x09)] public byte CharacterDataIcon;
    [FieldOffset(0x0B)] public byte MaxLinks;
    [FieldOffset(0x0C)] public byte LinkFamily;
    [FieldOffset(0x0D)] public byte LinkRange;
    [FieldOffset(0x10)] public CommonSpawnData Common;
}

[StructLayout(LayoutKind.Explicit, Size = 0x298)]
public struct SpawnPlayerPacket
{
    [FieldOffset(0x00)] public ulong AccountId;
    [FieldOffset(0x08)] public ulong ContentId;
    [FieldOffset(0x10)] public ushort TitleId;
    [FieldOffset(0x12)] public ushort TimelineBaseOverride;
    [FieldOffset(0x14)] public ushort CurrentWorldId;
    [FieldOffset(0x16)] public ushort HomeWorldId;
    [FieldOffset(0x18)] public byte GMRank;
    [FieldOffset(0x20)] public CommonSpawnData Common;
}

[StructLayout(LayoutKind.Explicit, Size = 0x278)]
public struct CommonSpawnData
{
    [FieldOffset(0x00)] public GameObjectId TargetId;
    [FieldOffset(0x08)] public ulong FreeCompanyCrestData;
    [FieldOffset(0x10)] public WeaponModelId MainhandWeaponModel;
    [FieldOffset(0x18)] public WeaponModelId OffhandWeaponModel;
    [FieldOffset(0x20)] public WeaponModelId CraftToolModel;
    [FieldOffset(0x28)] public GameObjectId CombatTaggerId;
    [FieldOffset(0x30)] public uint BaseId;
    [FieldOffset(0x34)] public uint NameId;
    [FieldOffset(0x38)] public uint LayoutId;
    [FieldOffset(0x3C)] public uint ObjectType;
    [FieldOffset(0x40)] public uint EventId;
    [FieldOffset(0x44)] public uint OwnerId;
    [FieldOffset(0x48)] public uint TetherTargetId;
    [FieldOffset(0x4C)] public uint MaxHealthPoints;
    [FieldOffset(0x50)] public uint HealthPoints;
    [FieldOffset(0x54)] public uint DisplayFlags;
    [FieldOffset(0x58)] public ushort FateId;
    [FieldOffset(0x5A)] public ushort MaxResourcePoints;
    [FieldOffset(0x5C)] public ushort ResourcePoints;
    [FieldOffset(0x5E)] public ushort Behavior;
    [FieldOffset(0x60)] public ushort ModelChara;
    [FieldOffset(0x62)] public ushort Rotation;
    [FieldOffset(0x64)] public ushort MountId;
    [FieldOffset(0x66)] public ushort CompanionId;
    [FieldOffset(0x68)] public ushort FollowMountId;
    [FieldOffset(0x6A)] public ushort OrnamentId;
    [FieldOffset(0x6C)] public ushort TetherId;
    [FieldOffset(0x6E)] public byte SpawnIndex;
    [FieldOffset(0x6F)] public CharacterModes CharacterMode;
    [FieldOffset(0x70)] public byte ModeParam;
    [FieldOffset(0x71)] public ObjectKind ObjectKind;
    [FieldOffset(0x72)] public byte SubKind;
    [FieldOffset(0x73)] public byte VoiceId;
    [FieldOffset(0x74)] public byte FreeCompanyCrestBitfield;
    [FieldOffset(0x75)] public byte Battalion;
    [FieldOffset(0x76)] public byte Level;
    [FieldOffset(0x77)] public byte ClassJobId;
    [FieldOffset(0x78)] public byte EventState;
    [FieldOffset(0x79)] public bool IsHidden;
    [FieldOffset(0x7A)] public byte CombatTagType;
    [FieldOffset(0x7F)] public byte StatusLoopVfxId;
    [FieldOffset(0x82)] public byte ModelScaleId;
    [FieldOffset(0x83)] public byte ModelState;
    [FieldOffset(0x84)] public byte ModelAttributeFlags;
    [FieldOffset(0x85)] public byte AnimationState;
    // 0x88: 30 x StatusEffect; 0x1FC: 10 x LegacyEquipmentModelId; 0x232: name (32 bytes).
    [FieldOffset(0x1F0)] public Vector3 Position;
    [FieldOffset(0x252)] public CustomizeData CustomizeData;

    [StructLayout(LayoutKind.Explicit, Size = 0x0C)]
    public struct StatusEffect
    {
        [FieldOffset(0x0)] public ushort StatusId;
        [FieldOffset(0x2)] public ushort Param;
        [FieldOffset(0x4)] public float RemainingTime;
        [FieldOffset(0x8)] public uint SourceObjectId;
    }
}

[StructLayout(LayoutKind.Explicit, Size = 0x40)]
public struct SpawnObjectPacket
{
    [FieldOffset(0x00)] public byte ObjectIndex;
    [FieldOffset(0x01)] public byte ObjectKind;
    [FieldOffset(0x02)] public byte TargetableStatus;
    [FieldOffset(0x03)] public bool IsHidden;
    [FieldOffset(0x04)] public uint BaseId;
    [FieldOffset(0x08)] public uint EntityId;
    [FieldOffset(0x0C)] public uint LayoutId;
    [FieldOffset(0x10)] public EventId EventId;
    [FieldOffset(0x14)] public uint OwnerId;
    [FieldOffset(0x18)] public uint GimmickId;
    [FieldOffset(0x1C)] public float Radius;
    [FieldOffset(0x22)] public ushort Rotation;
    [FieldOffset(0x24)] public ushort FateId;
    [FieldOffset(0x26)] public byte EventState;
    [FieldOffset(0x2C)] public uint Arg1;
    [FieldOffset(0x30)] public uint Arg2;
    [FieldOffset(0x34)] public float PositionX;
    [FieldOffset(0x38)] public float PositionY;
    [FieldOffset(0x3C)] public float PositionZ;
}
