using System.Collections.Generic;
using System.ComponentModel;
using PlayerRoles;

namespace SpectatorList
{
    public sealed class Config
    {
        public Config()
        {
            IsEnabled = true;
            Debug = false;
            RefreshRate = 1.5f;
            IgnoreOverwatch = true;
            IgnoreRemoteAdmin = false;
            IgnoreNorthwoodStaff = true;
            UseHintServiceMeow = true;
            ShowWhenEmpty = false;
            MaxNamesShown = 8;
            FontSize = 20;
            YCoordinate = 140f;
            HeaderText = "<color=#9ad1ff><b>Spectators ({count})</b></color>";
            PlayerLineFormat = "<color=#d8e6f2>\u2022 {name}</color>";
            OverflowFormat = "<color=#9aa8b6>+{extra} more</color>";
            NoSpectatorsText = string.Empty;
            HiddenForTeams = new List<Team>();
            HiddenForRoles = new List<RoleTypeId>
            {
                RoleTypeId.Spectator,
                RoleTypeId.Overwatch,
                RoleTypeId.Filmmaker,
                RoleTypeId.None
            };
        }

        [Description("Whether SpectatorList is enabled.")]
        public bool IsEnabled { get; set; }

        [Description("Enable verbose debug logging in the server console.")]
        public bool Debug { get; set; }

        [Description("Seconds between spectator list HUD refreshes.")]
        public float RefreshRate { get; set; }

        [Description("Hide staff in Overwatch or Filmmaker from the spectator list.")]
        public bool IgnoreOverwatch { get; set; }

        [Description("Hide all Remote Admin staff spectators from the spectator list.")]
        public bool IgnoreRemoteAdmin { get; set; }

        [Description("Hide Northwood Studios staff and Global Moderators from the spectator list.")]
        public bool IgnoreNorthwoodStaff { get; set; }

        [Description("Route hints through HintServiceMeow when loaded to prevent HUD flicker with other plugins.")]
        public bool UseHintServiceMeow { get; set; }

        [Description("Show a placeholder message when nobody is spectating you.")]
        public bool ShowWhenEmpty { get; set; }

        [Description("Maximum spectator names shown before summarizing remaining count.")]
        public int MaxNamesShown { get; set; }

        [Description("HUD font size (used by HintServiceMeow and native LabAPI fallback hints).")]
        public int FontSize { get; set; }

        [Description("Vertical Y coordinate for HintServiceMeow display (pixels from top).")]
        public float YCoordinate { get; set; }

        [Description("Header line format ({count} = spectator count).")]
        public string HeaderText { get; set; }

        [Description("Each spectator line format ({name} = sanitized player name).")]
        public string PlayerLineFormat { get; set; }

        [Description("Overflow footer format ({extra} = hidden spectator count).")]
        public string OverflowFormat { get; set; }

        [Description("Optional text displayed when ShowWhenEmpty is true and spectator count is zero.")]
        public string NoSpectatorsText { get; set; }

        [Description("Teams whose players do not see the spectator HUD.")]
        public List<Team> HiddenForTeams { get; set; }

        [Description("Specific roles whose players do not see the spectator HUD.")]
        public List<RoleTypeId> HiddenForRoles { get; set; }
    }
}
