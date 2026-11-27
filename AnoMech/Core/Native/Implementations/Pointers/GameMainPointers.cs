using Dalamud.Utility.Signatures;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.Native.Implementations.Pointers;

internal unsafe class GameMainPointers
{
    // TC API13 port: upstream's 7.5 pattern does not occur in the 7.3 binary. This is Hyperborea's
    // api13-tw pattern (via the AnoMech-TW fork), unique there; that build takes one more byte arg.
    [Signature("40 55 41 54 41 55 41 56 41 57 48 83 EC 60 4C 8B F1", UseFlags = SignatureUseFlags.Pointer, ScanType = ScanType.Text, Fallibility = Fallibility.Fallible)]
    public static LoadZoneDelegate LoadZone = null!;

    public delegate nint LoadZoneDelegate(GameMain* thisPtr, uint territoryTypeId, int transitionTerritoryFilterKey, byte a4, byte a5, byte a6);

    public static void Initialize()
    {
        Plugin.GameInterop.InitializeFromAttributes(new GameMainPointers());
    }
}
