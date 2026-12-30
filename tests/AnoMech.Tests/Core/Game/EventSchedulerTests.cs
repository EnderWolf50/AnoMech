using AnoMech.Core.Game;

namespace AnoMech.Tests;

public class EventSchedulerTests
{
    [Test]
    public void AScheduleStartedPartwayKeepsOnlyWhatIsStillAhead()
    {
        var scheduler = new EventScheduler();
        var fired = new List<string>();
        scheduler.Tick(2f);
        scheduler.StartingAt(10f, () =>
        {
            scheduler.Add(9.9f, () => fired.Add("past"));
            scheduler.Add(10f, () => fired.Add("now"));
            scheduler.Add(13f, () => fired.Add("later"));
        });
        scheduler.Add(1f, () => fired.Add("from now"));

        scheduler.Tick(0.01f);
        Assert.That(fired, Is.EqualTo(new[] { "now" }));
        scheduler.Tick(1f);
        Assert.That(fired, Is.EqualTo(new[] { "now", "from now" }));
        scheduler.Tick(1.98f);
        Assert.That(fired, Has.Count.EqualTo(2));
        scheduler.Tick(0.02f);
        Assert.That(fired, Is.EqualTo(new[] { "now", "from now", "later" }));
    }

    [Test]
    public void AStartAtZeroSchedulesEverything()
    {
        var scheduler = new EventScheduler();
        var fired = 0;
        scheduler.StartingAt(0f, () => scheduler.Add(0f, () => fired++));
        scheduler.Tick(0f);
        Assert.That(fired, Is.EqualTo(1));
    }
}
