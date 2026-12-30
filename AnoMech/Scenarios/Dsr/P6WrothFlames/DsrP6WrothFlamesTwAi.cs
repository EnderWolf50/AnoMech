using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Scenarios.Dsr.P6WrothFlames;

public sealed class DsrP6WrothFlamesTwAi : DsrP6WrothFlamesAi
{
    public override string Name => "Tuufless: Attack 1-4 from the west wall to the centre, then Bind 1 with Ignore 1, Bind 2 with Ignore 2 at the east wall";
    public override string Group => "TW";

    private static readonly Dictionary<WrothFlame, Sign[]> SignsFromCentreToEdge = new()
    {
        [WrothFlame.Spreading] = [Sign.Attack4, Sign.Attack3, Sign.Attack2, Sign.Attack1],
        [WrothFlame.Entangled] = [Sign.Bind1, Sign.Bind2],
        [WrothFlame.None] = [Sign.Ignore1, Sign.Ignore2],
    };

    private static readonly Dictionary<Sign, Vector2> HotTailSpots = new()
    {
        [Sign.Attack1] = new(-17.4f, -10.2f),
        [Sign.Attack2] = new(-12.8f, -17.5f),
        [Sign.Attack3] = new(-8.4f, -10.2f),
        [Sign.Attack4] = new(-4.5f, -17.5f),
        [Sign.Bind1] = new(7.4f, -12.9f),
        [Sign.Ignore1] = new(7.4f, -12.9f),
        [Sign.Bind2] = new(16.6f, -13.2f),
        [Sign.Ignore2] = new(16.6f, -13.2f),
    };

    private static readonly Dictionary<Sign, Vector2> HotWingSpots = new()
    {
        [Sign.Attack1] = new(-18.2f, 1.8f),
        [Sign.Attack2] = new(-12.8f, -1.8f),
        [Sign.Attack3] = new(-7.2f, 2.1f),
        [Sign.Attack4] = new(-1.4f, -1.8f),
        [Sign.Bind1] = new(7.9f, 0f),
        [Sign.Ignore1] = new(7.9f, 0f),
        [Sign.Bind2] = new(16.2f, 0f),
        [Sign.Ignore2] = new(16.2f, 0f),
    };

    protected override Dictionary<PartyRole, Sign> MarkFlames()
    {
        var marks = new Dictionary<PartyRole, Sign>();
        foreach (var (flame, order) in SignsFromCentreToEdge)
        {
            var open = order.ToList();
            var holders = state.Holding(flame).ToList();
            foreach (var role in holders)
                if (state.PickedMarks.TryGetValue(role, out var picked) && open.Remove((Sign)picked))
                    marks[role] = (Sign)picked;
            foreach (var (role, sign) in holders.Where(r => !marks.ContainsKey(r)).Zip(open))
                marks[role] = sign;
        }
        return marks;
    }

    protected override IAiMove FlameSpots()
    {
        var spots = state.HotWing ? HotWingSpots : HotTailSpots;
        return ByRole(role => OnThirdOrbsSide(spots[signs[role]].X, spots[signs[role]].Y));
    }
}
