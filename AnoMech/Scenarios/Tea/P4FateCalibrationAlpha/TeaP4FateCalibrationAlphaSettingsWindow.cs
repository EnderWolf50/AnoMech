using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Tea.P4FateCalibrationAlpha;

public sealed class TeaP4FateCalibrationAlphaSettingsWindow
{
    public TeaP4FateCalibrationAlphaStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    private static string[] OrderLabels => [Loc.T("Random"), Loc.T("Ordained Motion"), Loc.T("Ordained Stillness")];
    private static string[] SafeImageLabels => [Loc.T("Random"), Loc.T("NNW (2nd from the west)"), Loc.T("NNE (3rd from the west)")];
    private static string[] SentenceLabels =>
        [Loc.T("Random"), Loc.T("Defamation"), Loc.T("Shared Sentence"), Loc.T("Aggravated Assault"), Loc.T("Nothing")];

    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button(Loc.T("Auto")))
        {
            Overrides.FirstOrderMotion = null;
            Overrides.SecondOrderMotion = null;
            Overrides.SafeImageEast = null;
            if (solo) Overrides.Sentence.Mine = null;
        }

        if (!SettingsGrid.Begin("##teap4alpha")) return;
        Overrides.FirstOrderMotion = Choice(Loc.T("First order:"), "##teap4alphafirst", OrderLabels, Overrides.FirstOrderMotion);
        Overrides.SecondOrderMotion = Choice(Loc.T("Second order:"), "##teap4alphasecond", OrderLabels, Overrides.SecondOrderMotion);

        SettingsGrid.Row(Loc.T("Image without a Sacrament:"));
        var safe = Overrides.SafeImageEast is { } east ? east ? 2 : 1 : 0;
        SettingsGrid.ItemWidth(200);
        if (ImGui.Combo("##teap4alphasafe", ref safe, SafeImageLabels, SafeImageLabels.Length))
            Overrides.SafeImageEast = safe == 0 ? null : safe == 2;

        if (solo) DrawPlayerRows();
        SettingsGrid.End();
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button(Loc.T("Auto"))) Overrides.Sentence.Clear();
        if (SettingsGrid.Begin("##teap4alphaplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##teap4alphaseat", editingSeat);
            DrawPlayerRows();
            SettingsGrid.ForcedRecapRow(Loc.T("Sentences set:"), Overrides.Sentence);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawPlayerRows()
    {
        SettingsGrid.Row(PerRole.SeatsActive ? Loc.T("Sentence:") : Loc.T("Your sentence:"));
        var sentence = Overrides.Sentence.Effective(editingSeat) is { } set ? (int)set + 1 : 0;
        SettingsGrid.ItemWidth(200);
        if (ImGui.Combo("##teap4alphasentence", ref sentence, SentenceLabels, SentenceLabels.Length))
            Overrides.Sentence.Set(editingSeat, sentence == 0 ? null : (AlphaSentence)(sentence - 1));
    }

    private static bool? Choice(string label, string id, string[] labels, bool? value)
    {
        SettingsGrid.Row(label);
        var index = value is { } first ? first ? 1 : 2 : 0;
        SettingsGrid.ItemWidth(200);
        ImGui.Combo(id, ref index, labels, labels.Length);
        return index == 0 ? null : index == 1;
    }
}
