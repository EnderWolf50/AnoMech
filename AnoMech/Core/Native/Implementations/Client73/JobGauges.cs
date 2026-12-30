using System;
using System.Runtime.InteropServices;

namespace AnoMech.Core.Native.Implementations.Client73;

// The gauges as FFXIVClientStructs lays them out later: its 7.3 build has the same bits, but
// read-only, and names AetherFlags' demi-summon values after the primals.
[StructLayout(LayoutKind.Explicit, Size = 0x30)]
public struct BlackMageGauge
{
    [FieldOffset(0x08)] public short EnochianTimer;
    [FieldOffset(0x0A)] public sbyte ElementStance;
    [FieldOffset(0x0B)] public byte UmbralHearts;
    [FieldOffset(0x0C)] public byte PolyglotStacks;
    [FieldOffset(0x0D)] private byte bits;

    public bool EnochianActive
    {
        readonly get => (bits & 0x1) != 0;
        set => bits = (byte)(value ? bits | 0x1 : bits & ~0x1);
    }

    public bool ParadoxActive
    {
        readonly get => (bits & 0x2) != 0;
        set => bits = (byte)(value ? bits | 0x2 : bits & ~0x2);
    }

    public int AstralSoulStacks
    {
        readonly get => (bits >> 2) & 0x7;
        set => bits = (byte)((bits & ~0x1C) | ((value & 0x7) << 2));
    }
}

[StructLayout(LayoutKind.Explicit, Size = 0x10)]
public struct SummonerGauge
{
    [FieldOffset(0x08)] public ushort SummonTimer;
    [FieldOffset(0x0A)] public ushort AttunementTimer;
    [FieldOffset(0x0C)] public byte ReturnSummon;
    [FieldOffset(0x0E)] private byte attunement;
    [FieldOffset(0x0F)] public AetherFlags AetherFlags;

    public byte AttunementType
    {
        readonly get => (byte)(attunement & 0x3);
        set => attunement = (byte)((attunement & ~0x3) | (value & 0x3));
    }

    public byte AttunementCount
    {
        readonly get => (byte)(attunement >> 2);
        set => attunement = (byte)((attunement & 0x3) | (value << 2));
    }
}

[Flags]
public enum AetherFlags : byte
{
    None = 0,
    Aetherflow1 = 0x1,
    Aetherflow2 = 0x2,
    Aetherflow = Aetherflow1 | Aetherflow2,
    PhoenixPrimed = 0x4,
    SolarBahamutFirstPrimed = 0x8,
    SolarBahamutSecondPrimed = PhoenixPrimed | SolarBahamutFirstPrimed,
    IfritReady = 0x20,
    TitanReady = 0x40,
    GarudaReady = 0x80,
}
