using Dalamud.Utility.Signatures;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Core.Native.Implementations.Pointers;

internal unsafe class EventObjectManagerPointers
{
    [Signature("48 89 5C 24 ?? 48 89 6C 24 ?? 57 41 54 41 57 48 83 EC ?? 8B", UseFlags = SignatureUseFlags.Pointer, ScanType = ScanType.Text, Fallibility = Fallibility.Fallible)]
    public static CreateEventObjectDelegate CreateEventObject { get; private set; } = null!;

    // TC API13 port: the 4-byte upstream pattern matches three times in the 7.3 binary and the first
    // hit is mid-instruction; this covers the whole tiny function (AnoMech-TW fork).
    [Signature("83 FA 27 77 09 48 63 C2 48 8B 44 C1 10 C3 33 C0 C3", UseFlags = SignatureUseFlags.Pointer, ScanType = ScanType.Text, Fallibility = Fallibility.Fallible)]
    public static GetEventObjectByIndexDelegate GetEventObjectByIndex { get; private set; } = null!;

    public delegate int CreateEventObjectDelegate(EventObjectManager* thisPtr, uint entityId, uint eObjId, ulong a4, uint layoutId, uint gimmickId, int objectIndex, byte flag);
    public delegate GameObject* GetEventObjectByIndexDelegate(EventObjectManager* eventObjectManager, uint index);

    public static void Initialize()
    {
        Plugin.GameInterop.InitializeFromAttributes(new EventObjectManagerPointers());
    }
}
