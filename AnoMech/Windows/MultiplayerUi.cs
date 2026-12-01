using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Native.Implementations;
using AnoMech.Multiplayer;
using AnoMech.Network;
using AnoMech.Scenarios;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Utility;

namespace AnoMech.Windows;

// The multiplayer parts of the main window: the setup screen it switches to, the session strip
// under the scenario header, and the session's Start button and scenario settings.
internal sealed class MultiplayerUi
{
    internal static readonly Vector4 GoodColor = new(0.4f, 0.9f, 0.4f, 1f);
    internal static readonly Vector4 WarnColor = new(1f, 0.7f, 0.3f, 1f);
    internal static readonly Vector4 BadColor = new(1f, 0.4f, 0.4f, 1f);
    internal static readonly Vector4 MutedColor = new(0.6f, 0.6f, 0.6f, 1f);
    private static readonly Vector4 CodeColor = new(1f, 0.85f, 0.3f, 1f);
    // Hidden until EmbeddedRelay is backed by a real server.
    private static bool ShowEmbeddedServer => false;
    private static string LockedWhileRunning => Loc.T("Locked while the fight is running -- changes apply to the next start.");

    private readonly Plugin plugin;
    private readonly MultiplayerManager mp;
    private string joinCode = "";
    private string? embeddedError;
    // Shown until the code is edited.
    private (string Code, string Message)? codeError;

    internal MultiplayerUi(Plugin plugin)
    {
        this.plugin = plugin;
        mp = Plugin.Multiplayer;
    }

    // ObjectTable.LocalPlayer is main-thread-only, so the name is read at Host/Join time.
    private void UseCharacterName()
    {
        if (Plugin.ObjectTable.LocalPlayer?.Name.TextValue is { Length: > 0 } name)
            mp.DisplayName = name;
    }

    // ---- Setup screen ---------------------------------------------------------------------

    internal void DrawSetupScreen(Action back)
    {
        var scale = ImGuiHelpers.GlobalScale;
        if (ImGui.Button(Loc.T("‹ Back"))) back();
        ImGui.SameLine();
        ImGui.TextUnformatted(Loc.T("Multiplayer"));
        ImGui.Separator();

        if (ShowEmbeddedServer)
        {
            if (ImGui.Button(Loc.T("Run embedded server")))
            {
                UseCharacterName();
                embeddedError = mp.HostEmbeddedSession(Plugin.Config.EmbeddedRelayPort);
            }
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(Loc.T("Run the server on this PC and host a session on it."));
            if (embeddedError != null) ImGui.TextColored(BadColor, embeddedError);

            ImGui.Spacing();
            ImGui.Separator();
        }
        var serverProblem = DrawServer();
        var canConnect = serverProblem == null;
        var relayUrl = Plugin.Config.ActiveRelayUrl();
        var group = RelayGroups.Current;
        ImGui.Spacing();

        var hostLabel = Loc.T("Host");
        var joinLabel = Loc.T("Join");
        var buttonWidth = MathF.Max(80f * scale,
            MathF.Max(ImGui.CalcTextSize(hostLabel).X, ImGui.CalcTextSize(joinLabel).X) + ImGui.GetStyle().FramePadding.X * 2);
        ImGui.BeginDisabled(!canConnect);
        if (ImGui.Button(hostLabel, new Vector2(buttonWidth, 0)))
        {
            UseCharacterName();
            embeddedError = null;
            codeError = null;
            mp.HostSession(group is null
                ? [relayUrl]
                : RelayGroups.HostOrder(group, Plugin.Config.HostRelayUrl, RelayPings.Of).Select(m => RelayGroups.DialUrl(group, m, relayUrl)).ToList());
        }
        if (serverProblem != null && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(serverProblem);
        // The code only matters for joining: a hosted session gets one from the server.
        var code = joinCode.Trim().ToUpperInvariant();
        var codeProblem = code.Length == 0 ? Loc.T("Type the session code first.")
            : RelayWire.IsValidCode(code) ? null
            : code.Length != RelayWire.CodeLength ? Loc.F("A session code is {0} characters.", RelayWire.CodeLength)
            : Loc.T("Session codes never contain 0, O, 1 or I. Check it for typos.");
        ImGui.BeginDisabled(codeProblem != null);
        var join = ImGui.Button(joinLabel, new Vector2(buttonWidth, 0));
        ImGui.EndDisabled();
        if ((serverProblem ?? codeProblem) is { } joinBlocked && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(joinBlocked);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(100f * scale);
        join |= ImGui.InputTextWithHint("##joincode", Loc.T("Session code"), ref joinCode, 16,
            ImGuiInputTextFlags.CharsUppercase | ImGuiInputTextFlags.EnterReturnsTrue);
        ImGui.EndDisabled();
        if (join && canConnect)
        {
            // The server has listed every member of its group, so a code naming none of them is mistyped.
            var problem = codeProblem ?? (group is not null && RelayGroups.Confirmed && group.Member(RelayWire.CodeServer(code)) is null
                ? Loc.F("No server has a session {0}. Check the code for typos.", code)
                : null);
            codeError = problem is null ? null : (code, problem);
            if (problem is null)
            {
                UseCharacterName();
                embeddedError = null;
                mp.JoinSession(RelayGroups.JoinUrl(group, code, relayUrl), code);
            }
        }

        if (codeError is { } shown && shown.Code == code)
            ImGui.TextColored(BadColor, shown.Message);
        else if (mp.ConnectionError is { } err)
            ImGui.TextColored(BadColor, Loc.F("Connection failed: {0}", err));
        else if (mp.SessionEndReason is { } endReason)
            ImGui.TextColored(WarnColor, endReason);
    }

    internal const string RelayReadmeUrl = "https://github.com/anomek/AnoMech/blob/master/AnoMech.Relay.Host/README.md";
    private static readonly Vector4 LinkColor = new(0.45f, 0.7f, 1f, 1f);

    internal static void DrawLink(string label, string url)
    {
        ImGui.TextColored(LinkColor, label);
        if (!ImGui.IsItemHovered()) return;
        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        ImGui.GetWindowDrawList().AddLine(new Vector2(min.X, max.Y), max, ImGui.GetColorU32(LinkColor));
        ImGui.SetTooltip(url);
        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left)) Util.OpenLink(url);
    }

    // The server Host and Join use, as picked in Settings. Returns why it can't be used yet.
    private string? DrawServer()
    {
        var config = Plugin.Config;
        var url = config.ActiveRelayUrl();
        var valid = IsPlausibleRelayUrl(url);
        var (state, needsPassword) = valid ? RelayServerStatus.Of(url) : default;
        var group = valid ? RelayGroups.Current : null;
        if (group is not null) RelayPings.Measure(url, group);

        ImGui.AlignTextToFramePadding();
        ImGui.TextDisabled(Loc.T("Server"));
        ImGui.SameLine();
        var detailX = ImGui.GetCursorPosX();
        if (valid)
        {
            ImGui.TextUnformatted(config.UseCustomRelay ? url : Loc.T("Default server"));
            ImGui.SameLine();
            DrawServerStatus(state);
        }
        else ImGui.TextColored(WarnColor, Loc.T("No address set"));
        ImGui.SameLine();
        if (ImGui.Button(Loc.T("Change..."))) plugin.OpenSettings();
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(Loc.T("Choose the server in Settings."));
        ImGui.SetCursorPosX(detailX);
        if (group is not null) DrawHostTarget(group);
        else ImGui.TextDisabled(config.UseCustomRelay ? Loc.T("Custom server") : DefaultRelay.Location);

        if (!valid) return Loc.T("Enter your server's address in Settings first.");
        if (!needsPassword || config.TokenForRelay(url).Length != 0) return null;
        var passwordMissing = Loc.T("This server needs a password. Enter it in Settings.");
        ImGui.TextColored(WarnColor, passwordMissing);
        return passwordMissing;
    }

    // Where a session hosted now would run.
    private void DrawHostTarget(RelayGroupInfo group)
    {
        var chosen = Plugin.Config.HostRelayUrl;
        var target = RelayGroups.HostOrder(group, chosen, RelayPings.Of)[0];
        ImGui.TextDisabled(RelayGroups.SameServer(target.Url, chosen) ? Loc.F("{0}{1} (picked in Settings)", target.Location, PingSuffix(target.Url))
            : RelayPings.Of(target.Url) is not null ? Loc.F("Closest: {0}{1}", target.Location, PingSuffix(target.Url))
            : RelayPings.Measuring ? Loc.T("Finding the closest server...")
            : target.Location);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(Loc.T("Sessions you host run on this server. Players who join are connected to it automatically.\n") +
                             Loc.T("Pick a different server in Settings."));
    }

    internal static string PingSuffix(string url) => RelayPings.Of(url) is { } ms ? $" · {ms:F0} ms" : "";

    internal static void DrawServerStatus(RelayServerStatus.Reachability state)
    {
        switch (state)
        {
            case RelayServerStatus.Reachability.Online:
                ImGui.TextColored(GoodColor, Loc.T("● Online"));
                break;
            case RelayServerStatus.Reachability.Unreachable:
                ImGui.TextColored(BadColor, Loc.T("● Can't reach"));
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(Loc.T("No answer from this server. Check the address, or try again later."));
                break;
            default:
                ImGui.TextColored(MutedColor, Loc.T("● Checking..."));
                break;
        }
    }

    // Fails fast on a blank/garbled field, not reachability. A bare "host:port" parses as an
    // absolute URI on its own (scheme "host"), so "://" is checked first.
    internal static bool IsPlausibleRelayUrl(string url)
    {
        var trimmed = url.Trim();
        if (trimmed.Length == 0) return false;
        if (trimmed.Contains("://", StringComparison.Ordinal))
            return Uri.TryCreate(trimmed, UriKind.Absolute, out var explicitUri)
                && explicitUri.Scheme is "ws" or "wss" or "http" or "https";
        return Uri.TryCreate($"ws://{trimmed}", UriKind.Absolute, out var probe) && !string.IsNullOrEmpty(probe.Host);
    }

    // ---- Session strip --------------------------------------------------------------------

    internal void DrawSessionStrip(PartyPanelWindow partyPanel)
    {
        ImGui.AlignTextToFramePadding();
        DrawConnectionDot();
        ImGui.SameLine();

        var joining = !mp.IsHost && !mp.EverHeardFromHost;
        if (mp.IsHostConnecting || joining)
        {
            ImGui.TextUnformatted(mp.IsHostConnecting ? Loc.T("Starting session...") : Loc.F("Joining {0}: {1}", mp.SessionCode, JoinProgress()));
            ImGui.SameLine();
            if (StripButton(Loc.T("Cancel"))) LeaveSession();
            return;
        }

        if (mp.IsHost)
        {
            ImGui.TextUnformatted(Loc.T("Hosting"));
            ImGui.SameLine();
            ImGui.TextColored(CodeColor, mp.SessionCode);
            ImGui.SameLine();
            if (StripButton(Loc.T("Copy"))) ImGui.SetClipboardText(mp.SessionCode);
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(Plugin.Config.UseCustomRelay
                    ? Loc.T("Copy the session code. Others join with it and your server's address.")
                    : Loc.T("Copy the session code. Anyone on the default server can join with it."));
        }
        else
        {
            ImGui.TextUnformatted(Loc.F("Joined {0} · host {1}", mp.SessionCode, mp.Session.NameOf(mp.Session.HostId)));
        }

        ImGui.SameLine();
        if (StripButton(Loc.F("Party {0}/8###partyToggle", mp.Session.Names.Count))) partyPanel.ToggleRequested();

        if (mp.Embedded.IsRunning)
        {
            ImGui.SameLine();
            ImGui.TextColored(GoodColor, Loc.F("Server :{0}", mp.Embedded.Port));
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(Loc.F("Running the server on this PC (port {0}). It stops when you leave.", mp.Embedded.Port));
        }

        ImGui.SameLine();
        MainWindow.PushSemanticColors(MainWindow.StopColor);
        if (StripButton(Loc.T("Disconnect###leave-session"))) LeaveSession();
        MainWindow.PopSemanticColors();
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(mp.IsHost
                ? Loc.T("End the session for everyone and go back to solo play.")
                : Loc.T("Leave the session and go back to solo play. Mid-fight this ends the run for everyone."));
    }

    // Where the join is, and how long until it gives up.
    private string JoinProgress()
    {
        var step = mp.IsReconnecting ? Loc.T("can't reach the server, retrying")
            : mp.IsWaitingForHost ? Loc.T("waiting for the host to answer")
            : Loc.T("connecting to the server");
        return $"{step}... ({mp.JoinElapsedSeconds:F0}/{MultiplayerManager.JoinDeadlineSeconds:F0}s)";
    }

    // One fixed height for every strip button, whatever styling each pushes.
    private static bool StripButton(string label) =>
        ImGui.Button(label, new Vector2(0f, ImGui.GetFrameHeight()));

    private void DrawConnectionDot()
    {
        Vector4 color;
        string tooltip;
        if (mp.IsConnected)
        {
            color = mp.IsEncrypted ? GoodColor : WarnColor;
            tooltip = (RelayGroups.LocationOf(mp.RelayUrl) is { } location ? Loc.F("Connected to the server in {0}", location) : Loc.T("Connected to the server"))
                      + (mp.IsEncrypted ? Loc.T(" (encrypted).")
                         : mp.FellBackToUnencrypted ? Loc.T(" -- NOT encrypted, this server doesn't support wss://.")
                         : Loc.T(" -- NOT encrypted."));
            if (!mp.SupportsCompression) tooltip += Loc.T("\nThis server doesn't support compression.");
        }
        else if (mp.IsReconnecting)
        {
            color = WarnColor;
            tooltip = Loc.F("Reconnecting to the server... (attempt {0})", mp.ReconnectAttempt);
        }
        else if (mp.IsHostConnecting || (!mp.IsHost && !mp.EverHeardFromHost))
        {
            color = MutedColor;
            tooltip = Loc.T("Connecting...");
        }
        else
        {
            color = BadColor;
            tooltip = Loc.T("Not connected to the server.");
        }
        if (!mp.IsConnected && mp.ConnectionError is { } err) tooltip += Loc.F("\nLast error: {0}", err);

        ImGui.TextColored(color, "●");
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
    }

    internal void LeaveSession()
    {
        mp.LeaveSession();
        // Leave() assumes a zone was entered.
        if (Plugin.Game.World.Map.IsInInstance) Plugin.Game.Leave();
    }

    // ---- Start ----------------------------------------------------------------------------

    internal void DrawStartButton(Vector2 size, ScenarioSelection? selection)
    {
        if (!mp.IsHost)
        {
            ImGui.BeginDisabled();
            ImGui.Button(Loc.T("Waiting for host###start"), size);
            ImGui.EndDisabled();
            return;
        }

        var blocked = StartBlockedReason(selection);
        ImGui.BeginDisabled(blocked != null);
        MainWindow.PushSemanticColors(MainWindow.StartColor);
        if (ImGui.Button($"{(mp.StartWaitingOn != null || mp.IsStartCheckPending ? Loc.T("Waiting to start...") : Loc.T("Start"))}###start", size))
            mp.StartScenario(selection);
        MainWindow.PopSemanticColors();
        ImGui.EndDisabled();
        if (blocked != null && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(blocked);
    }

    // Warnings and errors, between the session strip and Start.
    internal void DrawSessionMessages(ScenarioSelection? selection)
    {
        if (mp.IsHostConnecting) return;
        if (!mp.IsHost && !mp.EverHeardFromHost)
        {
            if (mp.ConnectionError is { } joinError) ImGui.TextColored(WarnColor, Loc.F("Last attempt: {0}", joinError));
            return;
        }

        if (!mp.IsConnected)
        {
            ImGui.TextColored(mp.IsReconnecting ? WarnColor : BadColor, mp.IsReconnecting
                ? Loc.F("⚠ Reconnecting to the server... (attempt {0})", mp.ReconnectAttempt)
                : Loc.T("⚠ Not connected to the server."));
            if (mp.ConnectionError is { } err) ImGui.TextColored(BadColor, Loc.F("Last error: {0}", err));
        }

        // Shown with both checksums rather than as a silently rejected Claim.
        if (!mp.IsHost && mp.IsVersionMismatched(mp.Session.HostId))
        {
            var hostBuild = mp.Session.Builds.GetValueOrDefault(mp.Session.HostId);
            ImGui.TextColored(WarnColor, Loc.T("⚠ Different AnoMech build than the host -- update before taking a seat."));
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(Loc.F("Yours: {0} ({1})\nHost: {2} ({3})", PluginBuildInfo.Version, PluginBuildInfo.ShortChecksum, hostBuild?.Version ?? "?", hostBuild?.ShortChecksum ?? "?"));
        }

        if (mp.IsHost)
        {
            if (mp.IsStartCheckPending)
                ImGui.TextColored(CodeColor, Loc.T("Checking everyone's ready..."));
            else if (mp.StartWaitingOn is { } waitingOn)
                ImGui.TextColored(CodeColor, Loc.F("Waiting for {0} to settle...", Loc.T(waitingOn)));
            else if (mp.StartCheckFailureReason is { } startFail)
                ImGui.TextColored(BadColor, startFail);
            else if (mp.IsConnected && StartBlockedReason(selection) is { } blocked && !mp.Session.Started)
                ImGui.TextColored(WarnColor, $"⚠ {blocked}");
            else if (OwnStartRefusal() is { } own)
                ImGui.TextColored(WarnColor, own);
            else if (mp.RunEndReason is { } runEnd)
                ImGui.TextColored(WarnColor, Loc.F("Last run ended: {0}", runEnd));
        }
        else if (OwnStartRefusal() is { } own)
        {
            ImGui.TextColored(WarnColor, own);
        }
        else if (mp.RunEndReason is { } runEnd)
        {
            ImGui.TextColored(WarnColor, Loc.F("Last run ended: {0}", runEnd));
        }
    }

    // What keeps this client out of a run, shown before anyone presses Start; a settle passes by itself.
    private string? OwnStartRefusal()
        => mp.IsConnected && !mp.Session.Started && ZoneControl.StartBlockedReason(out var settling) is { } blocked && settling == null
            ? Loc.F("⚠ You can't start a run yet: {0}.", blocked)
            : null;

    private string? StartBlockedReason(ScenarioSelection? selection)
    {
        if (!mp.IsConnected) return Loc.T("Not connected to the server.");
        if (selection is not { Scenario: { SupportsMultiplayer: true } scenario })
            return Loc.T("Select a multiplayer-supported scenario.");
        if (selection.Strat is null) return Loc.T("No strat available for the selected scenario/region.");
        var conflicts = scenario.SettingsConflicts;
        if (conflicts.Count > 0)
            return Loc.F("The fight can't produce these settings together:\n{0}", string.Join("\n", conflicts));
        if (mp.Session.ClaimedBy.Values.Any(mp.IsVersionMismatched))
            return Loc.T("A player is on a different plugin build -- everyone needs to match.");
        if (mp.MyClaimedRole == null) return Loc.T("Take a seat in the Party panel first.");
        // A connected person without a seat would be left behind at Start.
        var seated = mp.Session.ClaimedBy.Values.ToHashSet();
        if (mp.Session.Names.Keys.FirstOrDefault(id => !seated.Contains(id)) is var unseated && unseated != Guid.Empty)
            return Loc.F("{0} hasn't taken a seat.", mp.Session.NameOf(unseated));
        return null;
    }

    // ---- Scenario settings ----------------------------------------------------------------

    // The host edits the scenario as in solo play; everyone else sees what the host forced.
    // Speed is deliberately absent: a session always runs at 1x.
    internal void DrawScenarioSettings(IScenario scenario)
    {
        if (!mp.IsHost)
        {
            var lines = mp.Session.ScenarioSettings;
            ImGui.TextDisabled(lines.Count == 0 ? Loc.T("Set by the host -- everything random.") : Loc.T("Set by the host:"));
            foreach (var line in lines) ImGui.BulletText(line);
            return;
        }
        if (!scenario.SupportsMultiplayer)
        {
            ImGui.TextDisabled(Loc.T("This scenario doesn't support multiplayer."));
            return;
        }
        ImGui.BeginGroup();
        ImGui.BeginDisabled(mp.Session.Started);
        scenario.DrawSettings();
        ImGui.EndDisabled();
        ImGui.EndGroup();
        if (mp.Session.Started && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(LockedWhileRunning);
        DrawAssignMechanicsButton(scenario, mp.Session.Started, LockedWhileRunning);
        scenario.DrawMultiplayerSettings();
    }

    private static string MechanicsPopupId => Loc.T("Mechanics###AnoMechAssignMechanics");

    // The mechanic a given player carries (a number, an Accretion, a tether) is a different
    // question from the fight-wide rolls, so it gets its own dialog.
    private static void DrawAssignMechanicsButton(IScenario scenario, bool locked, string lockedReason)
    {
        if (!scenario.HasPerPlayerSettings) return;
        ImGui.BeginDisabled(locked);
        if (ImGui.Button(Loc.T("Assign specific mechanics to players"))) ImGui.OpenPopup(MechanicsPopupId);
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(locked
                ? lockedReason
                : Loc.F("Choose which mechanic each player gets in {0}. Anyone left on Auto gets the fight's own roll.", Loc.T(scenario.Name)));

        if (!ImGui.BeginPopup(MechanicsPopupId)) return;
        ImGui.TextUnformatted(Loc.F("{0}: mechanics per player", Loc.T(scenario.Name)));
        ImGui.TextDisabled(PerRole.SeatsActive
            ? Loc.T("Pick a seat, then what that player gets. Anyone left on Auto gets the fight's own roll.")
            : Loc.T("Yours only. Anything left on Auto gets the fight's own roll."));
        ImGui.Separator();
        scenario.DrawPerPlayerSettings();
        ImGui.Separator();
        if (ImGui.Button(Loc.T("Done"))) ImGui.CloseCurrentPopup();
        ImGui.EndPopup();
    }
}
