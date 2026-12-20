// BepInEx 6 (NET.Framework) entry point for SnsMapMod: no change to ProjectMage.exe.
// The map is drawn right after the game draws its version number on the HUD (same place as before).
using BepInEx;
using BepInEx.NET.Common;
using HarmonyLib;

namespace SnsMapMod
{
    [BepInPlugin("hunsteur.snsmapmod", "SnsMapMod", "2.0.0")]
    public class Plugin : BasePlugin
    {
        public override void Load()
        {
            var h = new Harmony("hunsteur.snsmapmod");
            h.Patch(AccessTools.Method(AccessTools.TypeByName("ProjectMage.GameVersion"), "Draw"),
                    postfix: new HarmonyMethod(typeof(Plugin), nameof(AfterVersionDraw)));
            Log.LogInfo("SnsMapMod loaded");
        }

        static void AfterVersionDraw() { MapOverlay.Draw(); }
    }
}
