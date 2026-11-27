using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Core.Compat;

// TC API13 port: the API13 ClientStructs exposes these packed gauge bits as read-only getters.
// Same byte (BLM +0x0D, SMN +0x0E) and bit layout as upstream CS's BitField setters.
internal static unsafe class GaugeCompat
{
    public static void SetEnochianActive(BlackMageGauge* g, bool on) => SetBits((byte*)g + 0x0D, 0, 1, on ? 1 : 0);
    public static void SetParadoxActive(BlackMageGauge* g, bool on) => SetBits((byte*)g + 0x0D, 1, 1, on ? 1 : 0);
    public static void SetAstralSoulStacks(BlackMageGauge* g, int stacks) => SetBits((byte*)g + 0x0D, 2, 3, stacks);
    public static void SetAttunementType(SummonerGauge* g, int type) => SetBits((byte*)g + 0x0E, 0, 2, type);
    public static void SetAttunementCount(SummonerGauge* g, int count) => SetBits((byte*)g + 0x0E, 2, 6, count);

    private static void SetBits(byte* b, int shift, int width, int value)
    {
        var mask = ((1 << width) - 1) << shift;
        *b = (byte)((*b & ~mask) | ((value << shift) & mask));
    }
}
