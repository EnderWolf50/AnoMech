using AnoMech;
using AnoMech.Core.Compat;
using FFXIVClientStructs.FFXIV.Client.Game.Network;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

// TC API13 port: these PacketDispatcher handlers are absent from the ClientStructs TC Dalamud 13
// ships. Same signatures as CS a318c0b unless noted; each matches exactly once in the TC 2026.11.05 binary.
// Lives in CS's namespace so call sites only swap `PacketDispatcher.` for `PacketDispatcherCompat.`.
// A miss logs through SignatureReport and turns the call into a no-op instead of a crash.
namespace FFXIVClientStructs.FFXIV.Client.Network;

public static unsafe class PacketDispatcherCompat
{
    private static nint actorControl = -1, spawnNpc = -1, spawnPlayer = -1, spawnObject = -1;

    private static nint Resolve(ref nint slot, string name, string sig)
    {
        if (slot == -1) slot = SignatureReport.TryScanText(name, sig);
        return slot;
    }

    // Resolved up front so the startup signature report lists them.
    public static void Initialize()
    {
        Resolve(ref actorControl, "PacketDispatcher.HandleActorControlPacket", ActorControlSig);
        Resolve(ref spawnNpc, "PacketDispatcher.HandleSpawnNpcPacket", SpawnNpcSig);
        Resolve(ref spawnPlayer, "PacketDispatcher.HandleSpawnPlayerPacket", SpawnPlayerSig);
        Resolve(ref spawnObject, "PacketDispatcher.HandleSpawnObjectPacket", SpawnObjectSig);
    }

    private const string ActorControlSig = "40 55 53 57 41 54 41 56 48 8D AC 24 ?? ?? ?? ?? B8 ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 2B E0 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 85 ?? ?? ?? ?? 8B 85";
    private const string SpawnPlayerSig = "48 89 5C 24 ?? 57 48 81 EC ?? ?? ?? ?? 48 8B DA 8B F9 0F B6 92";
    private const string SpawnNpcSig = "48 89 5C 24 ?? 57 48 81 EC ?? ?? ?? ?? 48 8B DA 8B F9 E8 ?? ?? ?? ?? 3C ?? 75 ?? E8 ?? ?? ?? ?? 3C ?? 75 ?? 80 BB ?? ?? ?? ?? ?? 75 ?? 8B 05 ?? ?? ?? ?? 39 43 ?? 0F 85 ?? ?? ?? ?? 0F B6 53 ?? 48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 0F B6 53 ?? 48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 8D 44 24 ?? C7 44 24 ?? ?? ?? ?? ?? BA ?? ?? ?? ?? 66 90 48 8D 80 ?? ?? ?? ?? ?? ?? ?? 0F 10 4B ?? 48 8D 9B ?? ?? ?? ?? 0F 11 40 ?? 0F 10 43 ?? 0F 11 48 ?? 0F 10 4B ?? 0F 11 40 ?? 0F 10 43 ?? 0F 11 48 ?? 0F 10 4B ?? 0F 11 40 ?? 0F 10 43 ?? 0F 11 48 ?? 0F 10 4B ?? 0F 11 40 ?? 0F 11 48 ?? 48 83 EA ?? 75 ?? ?? ?? ?? 4C 8D 44 24";
    private const string SpawnObjectSig = "40 53 57 48 83 EC ?? F6 42";

    // 7.3 takes six arguments before the target, where later clients take eight; arg7 and arg8 have nowhere to go.
    public static void HandleActorControlPacket(uint entityId, uint category, uint arg1, uint arg2, uint arg3, uint arg4,
        uint arg5, uint arg6, uint arg7, uint arg8, GameObjectId targetId, bool isRecorded)
    {
        var fn = Resolve(ref actorControl, "PacketDispatcher.HandleActorControlPacket", ActorControlSig);
        if (fn == 0) return;
        ((delegate* unmanaged<uint, uint, uint, uint, uint, uint, uint, uint, GameObjectId, byte, void>)fn)(
            entityId, category, arg1, arg2, arg3, arg4, arg5, arg6, targetId, isRecorded ? (byte)1 : (byte)0);
    }

    public static void HandleSpawnNpcPacket(uint targetId, SpawnNpcPacket* packet)
    {
        var fn = Resolve(ref spawnNpc, "PacketDispatcher.HandleSpawnNpcPacket", SpawnNpcSig);
        if (fn == 0) return;
        ((delegate* unmanaged<uint, SpawnNpcPacket*, void>)fn)(targetId, packet);
    }

    public static void HandleSpawnPlayerPacket(uint targetId, SpawnPlayerPacket* packet)
    {
        var fn = Resolve(ref spawnPlayer, "PacketDispatcher.HandleSpawnPlayerPacket", SpawnPlayerSig);
        if (fn == 0) return;
        ((delegate* unmanaged<uint, SpawnPlayerPacket*, void>)fn)(targetId, packet);
    }

    public static void HandleSpawnObjectPacket(uint targetId, SpawnObjectPacket* packet)
    {
        var fn = Resolve(ref spawnObject, "PacketDispatcher.HandleSpawnObjectPacket", SpawnObjectSig);
        if (fn == 0) return;
        ((delegate* unmanaged<uint, SpawnObjectPacket*, void>)fn)(targetId, packet);
    }
}
