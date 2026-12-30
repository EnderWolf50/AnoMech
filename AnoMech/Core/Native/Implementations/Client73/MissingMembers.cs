using System.Runtime.CompilerServices;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.LayoutEngine;
using FFXIVClientStructs.FFXIV.Client.Sound;

namespace AnoMech.Core.Native.Implementations.Client73;

// Members FFXIVClientStructs has for later clients only, as methods of the same name.
internal static unsafe class MissingMembers
{
    private const int LayoutActiveBit = 0x10;
    private const int IsPrimaryLoadedSlot = 22;

    public static bool IsActive(this ref ILayoutInstance instance) => (instance.Flags3 & LayoutActiveBit) != 0;

    public static bool IsPrimaryLoaded(this ref ILayoutInstance instance)
    {
        var self = (ILayoutInstance*)Unsafe.AsPointer(ref instance);
        return ((delegate* unmanaged<ILayoutInstance*, byte>)(*(void***)self)[IsPrimaryLoadedSlot])(self) != 0;
    }

    public static bool IsPrimaryReady(this ref ILayoutInstance instance)
        => !instance.HavePrimary() || instance.IsPrimaryLoaded();

    public static bool IsCurrentWeatherForced(this ref WeatherManager.ServerWeather weather) => ReadBool(ref weather, 0x14);
    public static bool IsNextWeatherForced(this ref WeatherManager.ServerWeather weather) => ReadBool(ref weather, 0x15);

    // True mutes. SoundManager.SoundEnabled is this flag's older name, at an offset 7.3 has moved it from.
    public static bool IsSndMaster(this ref SoundManager manager) => ReadBool(ref manager, 0x243);

    private static bool ReadBool<T>(ref T owner, int offset) where T : unmanaged
        => ((byte*)Unsafe.AsPointer(ref owner))[offset] != 0;
}
