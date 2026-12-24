using System.Collections.Generic;

namespace RepoXR.Input;

public static class VRInputGlyphs
{
    private static readonly Dictionary<string, string> MetaQuestMap = new()
    {
        { "lefthand/primary2daxis", "quest_stick_l" },
        { "righthand/primary2daxis", "quest_stick_r" },
        { "lefthand/primary2daxisclick", "quest_stick_l_press" },
        { "righthand/primary2daxisclick", "quest_stick_r_press" },
        { "lefthand/primary2daxis/left", "quest_stick_l_left" },
        { "righthand/primary2daxis/left", "quest_stick_r_left" },
        { "lefthand/primary2daxis/up", "quest_stick_l_up" },
        { "righthand/primary2daxis/up", "quest_stick_r_up" },
        { "lefthand/primary2daxis/down", "quest_stick_l_down" },
        { "righthand/primary2daxis/down", "quest_stick_r_down" },
        { "lefthand/primary2daxis/right", "quest_stick_l_right" },
        { "righthand/primary2daxis/right", "quest_stick_r_right" },

        { "lefthand/triggerpressed", "quest_trigger_left" },
        { "righthand/triggerpressed", "quest_trigger_right" },
        { "lefthand/trigger", "quest_trigger_left" },
        { "righthand/trigger", "quest_trigger_right" },
        { "lefthand/gripbutton", "quest_grip_left" },
        { "righthand/gripbutton", "quest_grip_right" },
        { "lefthand/grippressed", "quest_grip_left" },
        { "righthand/grippressed", "quest_grip_right" },

        { "lefthand/primarybutton", "quest_button_x" },
        { "lefthand/secondarybutton", "quest_button_y" },
        { "righthand/primarybutton", "quest_button_a" },
        { "righthand/secondarybutton", "quest_button_b" }
    };

    private static readonly Dictionary<string, string> SteamFrameMap = new()
    {
        { "lefthand/thumbstick", "frame_stick_l" },
        { "righthand/thumbstick", "frame_stick_r" },
        { "lefthand/thumbstickclicked", "frame_stick_l_press" },
        { "righthand/thumbstickclicked", "frame_stick_r_press" },
        { "lefthand/thumbstick/left", "frame_stick_l_left" },
        { "righthand/thumbstick/left", "frame_stick_r_left" },
        { "lefthand/thumbstick/up", "frame_stick_l_up" },
        { "righthand/thumbstick/up", "frame_stick_r_up" },
        { "lefthand/thumbstick/down", "frame_stick_l_down" },
        { "righthand/thumbstick/down", "frame_stick_r_down" },
        { "lefthand/thumbstick/right", "frame_stick_l_right" },
        { "righthand/thumbstick/right", "frame_stick_r_right" },

        { "lefthand/shoulder", "frame_button_l1" },
        { "righthand/shoulder", "frame_button_r1" },
        { "lefthand/triggerpressed", "frame_button_l2" },
        { "righthand/triggerpressed", "frame_button_r2" },
        { "lefthand/trigger", "frame_button_l2" },
        { "righthand/trigger", "frame_button_r2" },
        { "lefthand/grippressed", "frame_lg" },
        { "righthand/grippressed", "frame_rg" },
        { "lefthand/gripbutton", "frame_lg" },
        { "righthand/gripbutton", "frame_rg" },

        { "righthand/facebuttoninside", "frame_button_x" },
        { "righthand/facebuttontop", "frame_button_y" },
        { "righthand/facebuttonbottom", "frame_button_a" },
        { "righthand/facebuttonoutside", "frame_button_b" },

        { "lefthand/facebuttoninside", "frame_dpad_right" },
        { "lefthand/facebuttontop", "frame_dpad_up" },
        { "lefthand/facebuttonbottom", "frame_dpad_down" },
        { "lefthand/facebuttonoutside", "frame_dpad_left" },

        { "lefthand/menu", "frame_button_view" },
        { "righthand/menu", "frame_button_options" }
    };

    private static readonly Dictionary<string, string> ValveIndexMap = new()
    {
        { "lefthand/primary2daxis", "index_stick_l" },
        { "righthand/primary2daxis", "index_stick_r" },
        { "lefthand/primary2daxisclick", "index_stick_l_press" },
        { "righthand/primary2daxisclick", "index_stick_r_press" },
        { "lefthand/primary2daxis/left", "index_stick_l_left" },
        { "righthand/primary2daxis/left", "index_stick_r_left" },
        { "lefthand/primary2daxis/up", "index_stick_l_up" },
        { "righthand/primary2daxis/up", "index_stick_r_up" },
        { "lefthand/primary2daxis/down", "index_stick_l_down" },
        { "righthand/primary2daxis/down", "index_stick_r_down" },
        { "lefthand/primary2daxis/right", "index_stick_l_right" },
        { "righthand/primary2daxis/right", "index_stick_r_right" }
    };

    public static Dictionary<string, string> XRMap(string schemeName)
    {
        return schemeName.ToLowerInvariant() switch
        {
            "oculus" or "meta quest" => MetaQuestMap,
            "steam frame" => SteamFrameMap,
            "valve index" => ValveIndexMap,

            // No custom glyphs for these schemes
            // TODO: With input from people with these devices: create a proper map
            "hp reverb" or "wmr" => MetaQuestMap,

            // Fallback to Meta Quest
            _ => MetaQuestMap
        };
    }
}