using Dalamud.Utility.Signatures;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Core.Native.Implementations.Client73;

// The packet handlers upstream calls on FFXIVClientStructs' PacketDispatcher, whose 7.3 build
// doesn't have them.
internal sealed unsafe class PacketHandlers
{
    [Signature("40 55 53 57 41 54 41 56 48 8D AC 24 ?? ?? ?? ?? B8 ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 2B E0 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 85 ?? ?? ?? ?? 8B 85", UseFlags = SignatureUseFlags.Pointer, ScanType = ScanType.Text)]
    private static ActorControlDelegate actorControl = null!;

    // The 2 near the end tells it from a twin for NPCs with 60 statuses.
    [Signature("48 89 5C 24 ?? 57 48 81 EC ?? ?? ?? ?? 48 8B DA 8B F9 E8 ?? ?? ?? ?? 3C ?? 75 ?? E8 ?? ?? ?? ?? 3C ?? 75 ?? 80 BB ?? ?? ?? ?? ?? 75 ?? 8B 05 ?? ?? ?? ?? 39 43 ?? 0F 85 ?? ?? ?? ?? 0F B6 53 ?? 48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 0F B6 53 ?? 48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 8D 44 24 ?? C7 44 24 ?? 02 00 00 00", UseFlags = SignatureUseFlags.Pointer, ScanType = ScanType.Text)]
    private static SpawnNpcDelegate spawnNpc = null!;

    [Signature("48 89 5C 24 ?? 57 48 81 EC ?? ?? ?? ?? 48 8B DA 8B F9 0F B6 92", UseFlags = SignatureUseFlags.Pointer, ScanType = ScanType.Text)]
    private static SpawnPlayerDelegate spawnPlayer = null!;

    [Signature("40 53 57 48 83 EC ?? F6 42", UseFlags = SignatureUseFlags.Pointer, ScanType = ScanType.Text)]
    private static SpawnObjectDelegate spawnObject = null!;

    private delegate void ActorControlDelegate(uint entityId, uint category, uint arg1, uint arg2, uint arg3, uint arg4, uint arg5, uint arg6, ulong targetId, byte isRecorded);
    private delegate void SpawnNpcDelegate(uint targetId, SpawnNpcPacket* packet);
    private delegate void SpawnPlayerDelegate(uint targetId, SpawnPlayerPacket* packet);
    private delegate void SpawnObjectDelegate(uint targetId, SpawnObjectPacket* packet);

    public static void Initialize()
    {
        Plugin.GameInterop.InitializeFromAttributes(new PacketHandlers());
    }

    // The 7.3 handler takes six arguments; arg7 and arg8 came with a later client and go nowhere.
    public static void HandleActorControlPacket(uint entityId, uint category, uint arg1, uint arg2, uint arg3, uint arg4, uint arg5, uint arg6, uint arg7, uint arg8, GameObjectId targetId, bool isRecorded)
        => actorControl(entityId, category, arg1, arg2, arg3, arg4, arg5, arg6, targetId, isRecorded ? (byte)1 : (byte)0);

    public static void HandleSpawnNpcPacket(uint targetId, SpawnNpcPacket* packet) => spawnNpc(targetId, packet);
    public static void HandleSpawnPlayerPacket(uint targetId, SpawnPlayerPacket* packet) => spawnPlayer(targetId, packet);
    public static void HandleSpawnObjectPacket(uint targetId, SpawnObjectPacket* packet) => spawnObject(targetId, packet);
}
