using System;
using System.Collections.Generic;
using System.Text;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MEC;
using PlayerRoles;
using LabLogger = LabApi.Features.Console.Logger;

namespace SpectatorList
{
    public sealed class SpectatorHudManager
    {
        private readonly SpectatorListPlugin _plugin;
        private readonly HintBridge _hints;
        private readonly HashSet<string> _optOutUserIds;
        private CoroutineHandle _tickHandle;
        private bool _eventsRegistered;

        public SpectatorHudManager(SpectatorListPlugin plugin)
        {
            _plugin = plugin;
            _hints = new HintBridge();
            _optOutUserIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        private void LogDebug(string msg)
        {
            if (_plugin.Config != null && _plugin.Config.Debug)
                LabLogger.Debug("[SpectatorList] " + msg, true);
        }

        public void RegisterEvents()
        {
            if (_eventsRegistered)
                return;
            _eventsRegistered = true;

            ServerEvents.RoundStarted += OnRoundStarted;
            ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
            ServerEvents.RoundRestarted += OnRoundReset;
            ServerEvents.RoundEnded += OnRoundEnded;

            PlayerEvents.Left += OnPlayerLeft;
            PlayerEvents.ChangedRole += OnPlayerChangedRole;
            PlayerEvents.ChangedSpectator += OnChangedSpectator;

            if (Round.IsRoundInProgress)
                StartLoop();
        }

        public void UnregisterEvents()
        {
            if (!_eventsRegistered)
                return;
            _eventsRegistered = false;

            StopLoop();

            ServerEvents.RoundStarted -= OnRoundStarted;
            ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
            ServerEvents.RoundRestarted -= OnRoundReset;
            ServerEvents.RoundEnded -= OnRoundEnded;

            PlayerEvents.Left -= OnPlayerLeft;
            PlayerEvents.ChangedRole -= OnPlayerChangedRole;
            PlayerEvents.ChangedSpectator -= OnChangedSpectator;

            ClearAllPlayers();
            _hints.ResetAll();
            _optOutUserIds.Clear();
        }

        private void StartLoop()
        {
            StopLoop();
            _tickHandle = Timing.RunCoroutine(TickLoop());
            LogDebug("HUD refresh loop started.");
        }

        private void StopLoop()
        {
            if (_tickHandle.IsRunning)
                Timing.KillCoroutines(_tickHandle);
            _tickHandle = default(CoroutineHandle);
        }

        private void ClearAllPlayers()
        {
            IEnumerable<Player> list = Player.ReadyList;
            if (list == null)
                return;
            foreach (Player player in list)
            {
                if (player != null && !player.IsDestroyed)
                    _hints.Clear(player);
            }
        }

        private void OnRoundStarted()
        {
            _hints.ResetAll();
            _hints.ResetProbe();
            StartLoop();
        }

        private void OnWaitingForPlayers()
        {
            StopLoop();
            ClearAllPlayers();
            _hints.ResetAll();
        }

        private void OnRoundReset()
        {
            StopLoop();
            _hints.ResetAll();
        }

        private void OnRoundEnded(RoundEndedEventArgs ev)
        {
            StopLoop();
            ClearAllPlayers();
            _hints.ResetAll();
        }

        private void OnPlayerLeft(PlayerLeftEventArgs ev)
        {
            if (ev.Player != null)
                _hints.ClearTracked(ev.Player.PlayerId);
        }

        private void OnPlayerChangedRole(PlayerChangedRoleEventArgs ev)
        {
            if (ev.Player == null || ev.Player.IsDestroyed)
                return;

            Config cfg = _plugin.Config;
            bool newHidden = ev.NewRole != null && cfg != null && cfg.HiddenForRoles != null && cfg.HiddenForRoles.Contains(ev.NewRole.RoleTypeId);
            if (newHidden || IsViewerHidden(ev.Player, cfg))
                _hints.Clear(ev.Player);
        }

        private void OnChangedSpectator(PlayerChangedSpectatorEventArgs ev)
        {
            Config cfg = _plugin.Config;
            if (cfg == null || !cfg.IsEnabled || !Round.IsRoundInProgress)
                return;

            float interval = Math.Max(0.5f, cfg.RefreshRate);
            float fallbackDuration = Math.Max(1.0f, interval + 0.6f);

            if (ev.OldTarget != null && !ev.OldTarget.IsDestroyed)
                RefreshSinglePlayer(ev.OldTarget, cfg, fallbackDuration);
            if (ev.NewTarget != null && !ev.NewTarget.IsDestroyed && ev.NewTarget != ev.OldTarget)
                RefreshSinglePlayer(ev.NewTarget, cfg, fallbackDuration);
        }

        public bool TogglePlayerHidden(Player player, out bool nowHidden)
        {
            nowHidden = false;
            if (player == null || player.IsDestroyed || string.IsNullOrEmpty(player.UserId))
                return false;

            if (_optOutUserIds.Contains(player.UserId))
            {
                _optOutUserIds.Remove(player.UserId);
                nowHidden = false;
                Config cfg = _plugin.Config;
                if (cfg != null && cfg.IsEnabled && Round.IsRoundInProgress)
                {
                    float interval = Math.Max(0.5f, cfg.RefreshRate);
                    RefreshSinglePlayer(player, cfg, Math.Max(1.0f, interval + 0.6f));
                }
            }
            else
            {
                _optOutUserIds.Add(player.UserId);
                nowHidden = true;
                _hints.Clear(player);
            }
            return true;
        }

        private bool IsViewerHidden(Player player, Config cfg)
        {
            if (player == null || player.IsDestroyed || !player.IsReady)
                return true;
            if (player.IsDummy || player.IsNpc || player.IsHost)
                return true;
            if (!player.IsAlive)
                return true;
            if (player.IsOverwatchEnabled)
                return true;
            if (!string.IsNullOrEmpty(player.UserId) && _optOutUserIds.Contains(player.UserId))
                return true;

            if (cfg != null)
            {
                if (cfg.HiddenForRoles != null && cfg.HiddenForRoles.Contains(player.Role))
                    return true;
                if (cfg.HiddenForTeams != null && cfg.HiddenForTeams.Contains(player.Team))
                    return true;
            }
            return false;
        }

        private static bool ShouldHideSpectator(Player target, Player spec, Config cfg)
        {
            if (spec == null || spec.IsDestroyed || !spec.IsReady)
                return true;
            if (spec.PlayerId == target.PlayerId)
                return true;
            if (spec.IsDummy || spec.IsNpc || spec.IsHost)
                return true;

            if (cfg != null)
            {
                if (cfg.IgnoreOverwatch &&
                    (spec.IsOverwatchEnabled || spec.Role == RoleTypeId.Overwatch || spec.Role == RoleTypeId.Filmmaker))
                    return true;
                if (cfg.IgnoreNorthwoodStaff && (spec.IsNorthwoodStaff || spec.IsGlobalModerator))
                    return true;
                if (cfg.IgnoreRemoteAdmin && spec.RemoteAdminAccess)
                    return true;
            }
            return false;
        }

        private static string SanitizeName(Player player)
        {
            string raw = !string.IsNullOrEmpty(player.DisplayName) ? player.DisplayName : player.Nickname;
            if (string.IsNullOrEmpty(raw))
                return "Player";
            string cleaned = raw.Replace("<", string.Empty).Replace(">", string.Empty).Trim();
            return string.IsNullOrEmpty(cleaned) ? "Player" : cleaned;
        }

        private IEnumerator<float> TickLoop()
        {
            yield return Timing.WaitForSeconds(0.5f);

            while (Round.IsRoundInProgress && _plugin != null && _plugin.Config != null && _plugin.Config.IsEnabled)
            {
                Config cfg = _plugin.Config;
                float interval = Math.Max(0.5f, cfg.RefreshRate);
                float fallbackDuration = Math.Max(1.0f, interval + 0.6f);

                try
                {
                    RefreshAllPlayers(cfg, fallbackDuration);
                }
                catch (Exception ex)
                {
                    LabLogger.Warn("[SpectatorList] Refresh error: " + ex.Message);
                }

                yield return Timing.WaitForSeconds(interval);
            }
        }

        private void RefreshSinglePlayer(Player player, Config cfg, float fallbackDuration)
        {
            if (player == null || player.IsDestroyed || !player.IsReady)
                return;

            if (IsViewerHidden(player, cfg))
            {
                _hints.Clear(player);
                return;
            }

            List<string> visibleNames = new List<string>();
            List<Player> rawSpecs = player.CurrentSpectators;
            if (rawSpecs != null && rawSpecs.Count > 0)
            {
                for (int i = 0; i < rawSpecs.Count; i++)
                {
                    Player spec = rawSpecs[i];
                    if (!ShouldHideSpectator(player, spec, cfg))
                        visibleNames.Add(SanitizeName(spec));
                }
            }

            if (visibleNames.Count == 0)
            {
                if (cfg.ShowWhenEmpty && !string.IsNullOrEmpty(cfg.NoSpectatorsText))
                    _hints.ShowOrUpdate(player, cfg.NoSpectatorsText, fallbackDuration, cfg);
                else
                    _hints.Clear(player);
                return;
            }

            StringBuilder sb = new StringBuilder();
            string header = !string.IsNullOrEmpty(cfg.HeaderText)
                ? cfg.HeaderText.Replace("{count}", visibleNames.Count.ToString())
                : string.Format("Spectators ({0})", visibleNames.Count);
            sb.Append(header);

            int max = cfg.MaxNamesShown > 0 ? cfg.MaxNamesShown : 8;
            int shown = Math.Min(visibleNames.Count, max);
            string lineFmt = !string.IsNullOrEmpty(cfg.PlayerLineFormat) ? cfg.PlayerLineFormat : "- {name}";

            for (int i = 0; i < shown; i++)
            {
                sb.Append('\n');
                sb.Append(lineFmt.Replace("{name}", visibleNames[i]));
            }

            int extra = visibleNames.Count - shown;
            if (extra > 0)
            {
                sb.Append('\n');
                string overFmt = !string.IsNullOrEmpty(cfg.OverflowFormat) ? cfg.OverflowFormat : "+{extra} more";
                sb.Append(overFmt.Replace("{extra}", extra.ToString()));
            }

            _hints.ShowOrUpdate(player, sb.ToString(), fallbackDuration, cfg);
        }

        private void RefreshAllPlayers(Config cfg, float fallbackDuration)
        {
            IEnumerable<Player> players = Player.ReadyList;
            if (players == null)
                return;

            foreach (Player player in players)
                RefreshSinglePlayer(player, cfg, fallbackDuration);
        }
    }
}
