// SnsMapMod settings and key bindings.
// Everything lives in BepInEx\config\hunsteur.snsmapmod.cfg. When SaS2ModOptions (amione) is installed,
// the same entries also appear in its in-game "Mod Options" menu, where keys and gamepad buttons can be
// rebound. Without it, the mod reads the .cfg file itself (keyboard only).
using System;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using XI = Microsoft.Xna.Framework.Input;

namespace SnsMapMod
{
    public static class MapConfig
    {
        public const string MOD_NAME = "SnsMapMod";

        // actions, in menu order
        public const int A_TOGGLE = 0, A_REVEAL = 1, A_ZOOM_IN = 2, A_ZOOM_OUT = 3, A_CENTER = 4,
                         A_PAN_UP = 5, A_PAN_DOWN = 6, A_PAN_LEFT = 7, A_PAN_RIGHT = 8, A_FILTER0 = 9;
        public const int ACTIONS = 19;

        // key strings use the SaS2ModOptions format: modifier|key|pad modifier|pad button|enabled
        static readonly string[] IDS = { "ToggleMap", "ShowWholeArea", "ZoomIn", "ZoomOut", "CenterOnPlayer",
            "PanUp", "PanDown", "PanLeft", "PanRight",
            "FilterObelisks", "FilterBosses", "FilterNpcs", "FilterDoors", "FilterMages", "FilterChests", "FilterSacks", "FilterClues", "FilterTomes", "FilterTraversal" };
        static readonly string[] LABELS = { "Minimap / map / hide", "Show whole area (fog)", "Zoom in", "Zoom out", "Center on player",
            "Move map up", "Move map down", "Move map left", "Move map right",
            "Filter: obelisks", "Filter: bosses", "Filter: NPCs", "Filter: doors and levers", "Filter: mages (tracked / all / none)",
            "Filter: chests", "Filter: sacks", "Filter: mage clues", "Filter: Tomes of Fates", "Filter: grapple, Luna and ether points" };
        // shown at the bottom of the Mod Options menu (and as comments in the .cfg file)
        static readonly string[] HELP = {
            "Switches between minimap, full map and hidden.",
            "Shows the whole area or only the parts you explored.",
            "Zooms in on the minimap or the full map.",
            "Zooms out on the minimap or the full map.",
            "Centers the full map on you.",
            "Moves the zoomed full map up.", "Moves the zoomed full map down.",
            "Moves the zoomed full map left.", "Moves the zoomed full map right.",
            "Shows or hides obelisks (full map open).", "Shows or hides bosses (full map open).",
            "Shows or hides NPCs (full map open).", "Shows or hides doors and levers (full map open).",
            "Mages: tracked one only, all, or none (full map open).", "Shows or hides unopened chests (full map open).",
            "Shows or hides untaken sacks (full map open).", "Shows or hides mage clues (full map open).",
            "Shows or hides Tomes of Fates (full map open).", "Shows or hides grapple points, Luna points and ether vents (full map open)." };
        static readonly string[] DEFAULTS = { "None|M|0|0|1", "None|N|0|0|1", "None|Add|0|0|1", "None|Subtract|0|0|1", "None|Home|0|0|1",
            "None|Up|0|0|1", "None|Down|0|0|1", "None|Left|0|0|1", "None|Right|0|0|1",
            "None|D1|0|0|1", "None|D2|0|0|1", "None|D3|0|0|1", "None|D4|0|0|1", "None|D5|0|0|1", "None|D6|0|0|1", "None|D7|0|0|1", "None|D8|0|0|1", "None|D9|0|0|1", "None|D0|0|0|1" };

        public static ConfigEntry<string>[] Keys = new ConfigEntry<string>[ACTIONS];
        public static ConfigEntry<float> MiniSize, MiniOpacity, MiniZoom, FullBackground;
        public static ConfigEntry<string> MiniCorner;
        public static ConfigEntry<bool> MiniHint, Legend, WheelZoom, PauseGame, MouseDrag, PadControls;
        public static readonly string[] CORNERS = { "Top right", "Top left", "Bottom right", "Bottom left" };

        static bool ready, withModOptions;

        public static void Init(ConfigFile cfg)
        {
            for (int i = 0; i < ACTIONS; i++)
                Keys[i] = cfg.Bind("Keys", IDS[i], DEFAULTS[i], HELP[i]);
            // 2.1 test builds used PageUp / PageDown for the zoom: move them to the numeric keypad + / -
            if (Keys[A_ZOOM_IN].Value == "None|PageUp|0|0|1") Keys[A_ZOOM_IN].Value = DEFAULTS[A_ZOOM_IN];
            if (Keys[A_ZOOM_OUT].Value == "None|PageDown|0|0|1") Keys[A_ZOOM_OUT].Value = DEFAULTS[A_ZOOM_OUT];
            MiniSize = cfg.Bind("Minimap", "Size", 1f, new ConfigDescription("Minimap size (1 = default).", new AcceptableValueRange<float>(0.5f, 2f)));
            MiniZoom = cfg.Bind("Minimap", "Zoom", 1f, new ConfigDescription("Minimap zoom (1 = default, higher = closer). Also changed with the zoom keys.", new AcceptableValueRange<float>(0.5f, 4f)));
            MiniOpacity = cfg.Bind("Minimap", "Opacity", 0.85f, new ConfigDescription("Minimap opacity.", new AcceptableValueRange<float>(0.3f, 1f)));
            MiniCorner = cfg.Bind("Minimap", "Corner", CORNERS[0], new ConfigDescription("Screen corner of the minimap.", new AcceptableValueList<string>(CORNERS)));
            MiniHint = cfg.Bind("Minimap", "ShowHint", true, "Show the key hint under the minimap.");
            FullBackground = cfg.Bind("FullMap", "BackgroundOpacity", 0.7f, new ConfigDescription("How much the game is darkened behind the full map.", new AcceptableValueRange<float>(0f, 1f)));
            Legend = cfg.Bind("FullMap", "ShowLegend", true, "Show the legend panel next to the full map.");
            WheelZoom = cfg.Bind("FullMap", "MouseWheelZoom", true, "Zoom the open map with the mouse wheel.");
            PauseGame = cfg.Bind("FullMap", "PauseGame", true, "Pause the game while the full map is open (only when playing alone, never online or in local co-op).");
            MouseDrag = cfg.Bind("FullMap", "MouseDrag", true, "Move the zoomed map by dragging it with the left or right mouse button (while the game is paused).");
            PadControls = cfg.Bind("FullMap", "GamepadControls", true, "While the game is paused on the full map: left stick / d-pad move the map, right stick moves a cursor and A clicks the legend, RT / LT zoom, right stick click centers.");
            ready = true;

            try { withModOptions = ModOptionsPresent() && RegisterWithModOptions(); }
            catch (Exception e) { withModOptions = false; MapOverlay.LogPublic("Mod Options: " + e.Message); }
        }

        static bool ModOptionsPresent()
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                if (asm.GetName().Name == "amione.SaS2ModOptions") return true;
            return false;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool RegisterWithModOptions()
        {
            for (int i = 0; i < ACTIONS; i++)
                ModOptionsBridge.Bind(i, Keys[i], i < A_PAN_UP ? "Keys" : i < A_FILTER0 ? "Keys: move the zoomed map" : "Keys: filters", LABELS[i], i);
            ModOptionsBridge.Option(MiniSize, "Minimap", "Size", 100, true);
            ModOptionsBridge.Option(MiniZoom, "Minimap", "Zoom", 101, true);
            ModOptionsBridge.Option(MiniOpacity, "Minimap", "Opacity", 102, true);
            ModOptionsBridge.Option(MiniCorner, "Minimap", "Corner", 103, false, CORNERS);
            ModOptionsBridge.Option(MiniHint, "Minimap", "Show key hint", 104, false);
            ModOptionsBridge.Option(FullBackground, "Full map", "Background darkness", 200, true);
            ModOptionsBridge.Option(Legend, "Full map", "Show legend", 201, false);
            ModOptionsBridge.Option(WheelZoom, "Full map", "Mouse wheel zoom", 202, false);
            ModOptionsBridge.Option(PauseGame, "Full map", "Pause the game (solo)", 203, false);
            ModOptionsBridge.Option(MouseDrag, "Full map", "Drag with the mouse", 204, false);
            ModOptionsBridge.Option(PadControls, "Full map", "Gamepad controls on the map", 205, false);
            return true;
        }

        // --- input -------------------------------------------------------------------------------
        static readonly bool[] prev = new bool[ACTIONS];
        static readonly string[] parsedRaw = new string[ACTIONS];
        static readonly XI.Keys[] kMod = new XI.Keys[ACTIONS], kKey = new XI.Keys[ACTIONS];
        static readonly bool[] kOn = new bool[ACTIONS];

        static void Parse(int a)
        {
            string raw = Keys[a].Value ?? "";
            if (raw == parsedRaw[a]) return;
            parsedRaw[a] = raw;
            string[] p = raw.Split('|');
            kMod[a] = p.Length > 1 ? K(p[0]) : XI.Keys.None;
            kKey[a] = p.Length > 1 ? K(p[1]) : K(p[0]);
            kOn[a] = p.Length < 5 || p[4] != "0";
        }

        static XI.Keys K(string s)
        {
            XI.Keys k;
            if (string.IsNullOrEmpty(s) || s == "None" || s == "0") return XI.Keys.None;
            if (Enum.TryParse(s.Trim(), true, out k)) return k;
            int n;
            return int.TryParse(s, out n) ? (XI.Keys)n : XI.Keys.None;
        }

        static bool ModDown(XI.KeyboardState ks, XI.Keys m)
        {
            if (m == XI.Keys.None) return true;
            if (m == XI.Keys.LeftControl || m == XI.Keys.RightControl) return ks.IsKeyDown(XI.Keys.LeftControl) || ks.IsKeyDown(XI.Keys.RightControl);
            if (m == XI.Keys.LeftShift || m == XI.Keys.RightShift) return ks.IsKeyDown(XI.Keys.LeftShift) || ks.IsKeyDown(XI.Keys.RightShift);
            if (m == XI.Keys.LeftAlt || m == XI.Keys.RightAlt) return ks.IsKeyDown(XI.Keys.LeftAlt) || ks.IsKeyDown(XI.Keys.RightAlt);
            return ks.IsKeyDown(m);
        }

        static XI.KeyboardState frameKs;
        static bool frameActive;

        public static void BeginFrame(bool active)
        {
            frameActive = active;
            frameKs = active ? XI.Keyboard.GetState() : default(XI.KeyboardState);
        }

        public static bool Held(int a)
        {
            if (!ready || !frameActive) return false;
            if (withModOptions)
            {
                try { return ModOptionsBridge.Held(a); }
                catch { withModOptions = false; }
            }
            Parse(a);
            return kOn[a] && kKey[a] != XI.Keys.None && frameKs.IsKeyDown(kKey[a]) && ModDown(frameKs, kMod[a]);
        }

        public static bool Pressed(int a)
        {
            bool h = Held(a);
            bool p = h && !prev[a];
            prev[a] = h;
            return p;
        }

        // kbOnly: just the keyboard part ("Up", not "Up / DUp"), for the long legend lines
        public static string Name(int a, bool kbOnly)
        {
            string n = Name(a);
            int i = kbOnly ? n.IndexOf(" / ") : -1;
            return i > 0 ? n.Substring(0, i) : n;
        }

        public static string Name(int a)
        {
            if (!ready) return "";
            if (withModOptions)
            {
                try { string d = ModOptionsBridge.Display(a); if (!string.IsNullOrEmpty(d)) return Shorten(d.Replace(" [off]", "")); }
                catch { }
            }
            Parse(a);
            string s = KeyName(kKey[a]);
            if (kMod[a] != XI.Keys.None) s = KeyName(kMod[a]) + "+" + s;
            return s;
        }

        // "PageUp+D1" style names from SaS2ModOptions, written like ours
        static string Shorten(string d)
        {
            d = d.Replace("PageUp", "PgUp").Replace("PageDown", "PgDn").Replace("LeftControl", "Ctrl").Replace("RightControl", "Ctrl")
                 .Replace("LeftShift", "Shift").Replace("RightShift", "Shift").Replace("LeftAlt", "Alt").Replace("RightAlt", "Alt");
            d = System.Text.RegularExpressions.Regex.Replace(d, @"\bAdd\b", "Num+");
            d = System.Text.RegularExpressions.Regex.Replace(d, @"\bSubtract\b", "Num-");
            return System.Text.RegularExpressions.Regex.Replace(d, @"\bD([0-9])\b", "$1");
        }

        static string KeyName(XI.Keys k)
        {
            switch (k)
            {
                case XI.Keys.None: return "-";
                case XI.Keys.PageUp: return "PgUp";
                case XI.Keys.PageDown: return "PgDn";
                case XI.Keys.LeftControl: case XI.Keys.RightControl: return "Ctrl";
                case XI.Keys.LeftShift: case XI.Keys.RightShift: return "Shift";
                case XI.Keys.LeftAlt: case XI.Keys.RightAlt: return "Alt";
                case XI.Keys.OemPlus: return "+";
                case XI.Keys.OemMinus: return "-";
                case XI.Keys.Add: return "Num+";
                case XI.Keys.Subtract: return "Num-";
            }
            if (k >= XI.Keys.D0 && k <= XI.Keys.D9) return ((int)(k - XI.Keys.D0)).ToString();
            if (k >= XI.Keys.NumPad0 && k <= XI.Keys.NumPad9) return "Num" + (int)(k - XI.Keys.NumPad0);
            return k.ToString();
        }
    }

    // Only this class touches SaS2ModOptions, so the map still works when that mod is not installed.
    static class ModOptionsBridge
    {
        // object[]: a field typed with a SaS2ModOptions class would need that mod just to load this class
        static readonly object[] binds = new object[MapConfig.ACTIONS];

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Bind(int a, ConfigEntry<string> e, string category, string label, int order)
        {
            SaS2ModOptions.SaS2ModOptions.RegisterKeybind(e, MapConfig.MOD_NAME, category, label, order);
            // the list of registered entries is not public: read the last one by reflection
            var f = HarmonyLib.AccessTools.Field(typeof(SaS2ModOptions.SaS2ModOptions), "RegisteredConfigs");
            var list = f != null ? f.GetValue(null) as System.Collections.IList : null;
            if (list == null || list.Count == 0) return;
            object last = list[list.Count - 1];
            var prop = HarmonyLib.AccessTools.Property(last.GetType(), "Keybind");
            binds[a] = prop != null ? prop.GetValue(last, null) : null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Option(ConfigEntryBase e, string category, string label, int order, bool percent, string[] values = null)
        {
            SaS2ModOptions.SaS2ModOptions.RegisterConfig(e, MapConfig.MOD_NAME, category, label, order, false, values, percent);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool Held(int a)
        {
            var b = binds[a] as SaS2ModOptions.Keybind;
            if (b == null) return false;
            var gp = default(Common.GamePadState);
            var gps = ProjectMage.gamestate.GlobalInputMgr.gps;
            int pad = MapOverlay.MainPad();
            if (gps != null && pad >= 0 && pad < gps.Length) gp = gps[pad];
            return b.Held(ProjectMage.gamestate.GlobalInputMgr.ks, gp);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static string Display(int a)
        {
            var b = binds[a] as SaS2ModOptions.Keybind;
            return b != null ? b.DisplayString() : null;
        }
    }
}
