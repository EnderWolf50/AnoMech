using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

// The head marks the sim sent in one run: hand Path to ScenarioRunOptions.TimelinePath and Watch
// every frame, then read them; a sim that marks twice is read over one stretch of its clock.
internal sealed class MarksSent
{
    private const string Marking = "0x1F6";

    private readonly Dictionary<string, PartyRole> roles = [];

    public string Path { get; } = System.IO.Path.Combine(TestContext.CurrentContext.WorkDirectory, $"marks-{Guid.NewGuid():N}.csv");

    public void Watch(ScenarioProbe probe)
    {
        if (roles.Count == PerRole.All.Length) return;
        foreach (var role in PerRole.All)
            if (probe.Member(role) is { } member) roles[member.GameObjectId.ObjectId.ToString("X8")] = role;
    }

    public Dictionary<PartyRole, Sign> Read(float from = 0f, float to = float.MaxValue)
    {
        try
        {
            return File.ReadLines(Path).Select(line => line.Split(','))
                .Where(row => row[1] == "ac_target" && row[4] == Marking && roles.ContainsKey(row[6]))
                .Where(row => float.Parse(row[0], CultureInfo.InvariantCulture) is var time && time >= from && time < to)
                .ToDictionary(row => roles[row[6]], row => (Sign)int.Parse(row[19].Trim('"')[2..], NumberStyles.HexNumber));
        }
        finally
        {
            File.Delete(Path);
        }
    }
}
