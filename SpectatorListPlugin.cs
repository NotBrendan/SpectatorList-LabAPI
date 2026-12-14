using System;
using LabApi.Features.Console;
using LabApi.Loader.Features.Plugins;

namespace SpectatorList
{
    public sealed class SpectatorListPlugin : Plugin<Config>
    {
        public static SpectatorListPlugin Instance { get; private set; }

        public SpectatorHudManager HudManager { get; private set; }

        public override string Name
        {
            get { return "SpectatorList"; }
        }

        public override string Description
        {
            get { return "Modern LabAPI 1.1.7 SpectatorList with Overwatch/staff stealth and HintServiceMeow compatibility."; }
        }

        public override string Author
        {
            get { return "NotBrendan"; }
        }

        public override Version Version
        {
            get { return new Version(1, 0, 0); }
        }

        public override Version RequiredApiVersion
        {
            get { return new Version(1, 1, 7); }
        }

        public override void Enable()
        {
            Instance = this;
            if (Config == null)
                Config = new Config();

            if (!Config.IsEnabled)
            {
                Logger.Info("[SpectatorList] Plugin is disabled in config (is_enabled: false).");
                return;
            }

            HudManager = new SpectatorHudManager(this);
            HudManager.RegisterEvents();

            Logger.Info(string.Format(
                "[SpectatorList] Enabled v{0} (refresh_rate={1}s, ignore_overwatch={2}, ignore_remote_admin={3}, use_hint_service_meow={4}, max_names_shown={5}).",
                Version,
                Config.RefreshRate,
                Config.IgnoreOverwatch,
                Config.IgnoreRemoteAdmin,
                Config.UseHintServiceMeow,
                Config.MaxNamesShown));
        }

        public override void Disable()
        {
            if (HudManager != null)
            {
                HudManager.UnregisterEvents();
                HudManager = null;
            }
            Instance = null;
            Logger.Info("[SpectatorList] Disabled.");
        }
    }
}
