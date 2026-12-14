using System;
using CommandSystem;
using LabApi.Features.Wrappers;

namespace SpectatorList
{
    [CommandHandler(typeof(ClientCommandHandler))]
    public sealed class SpectatorListCommand : ICommand
    {
        public string Command
        {
            get { return "speclist"; }
        }

        public string[] Aliases
        {
            get { return new string[] { "spectatorlist", "sl" }; }
        }

        public string Description
        {
            get { return "Toggle your personal SpectatorList HUD on or off."; }
        }

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            SpectatorListPlugin plugin = SpectatorListPlugin.Instance;
            if (plugin == null || plugin.HudManager == null)
            {
                response = "SpectatorList plugin is not enabled.";
                return false;
            }

            Player player = Player.Get(sender);
            if (player == null)
            {
                response = "This command can only be executed by an in-game player.";
                return false;
            }

            bool nowHidden;
            if (!plugin.HudManager.TogglePlayerHidden(player, out nowHidden))
            {
                response = "Unable to toggle SpectatorList HUD right now.";
                return false;
            }

            response = nowHidden
                ? "SpectatorList HUD hidden for this session. Run .speclist again to show it."
                : "SpectatorList HUD enabled.";
            return true;
        }
    }
}
