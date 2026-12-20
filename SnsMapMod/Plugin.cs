// BepInEx 6 (NET.Framework) entry point for SnsMapMod: no change to ProjectMage.exe.
// The map is drawn right after the game draws its version number on the HUD.
using BepInEx;
using BepInEx.NET.Common;
using HarmonyLib;

namespace SnsMapMod
{
    [BepInPlugin("hunsteur.snsmapmod", "SnsMapMod", "2.2.0")]
    [BepInDependency("amione.SaS2ModOptions", BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BasePlugin
    {
        public override void Load()
        {
            MapConfig.Init(Config);
            var h = new Harmony("hunsteur.snsmapmod");
            h.Patch(AccessTools.Method(AccessTools.TypeByName("ProjectMage.GameVersion"), "Draw"),
                    postfix: new HarmonyMethod(typeof(Plugin), nameof(AfterVersionDraw)));
            // pause while the full map is open (MapOverlay.Paused is only true when playing alone)
            var skip = new HarmonyMethod(typeof(Plugin), nameof(SkipWhenPaused));
            h.Patch(AccessTools.Method(AccessTools.TypeByName("ProjectMage.character.CharMgr"), "Update"), prefix: skip);
            h.Patch(AccessTools.Method(AccessTools.TypeByName("ProjectMage.player.PlayerMgr"), "Update", new[] { typeof(float), typeof(float) }), prefix: skip);
            h.Patch(AccessTools.Method(AccessTools.TypeByName("ProjectMage.map.MapMgr"), "Update", new[] { typeof(float) }), prefix: skip);
            h.Patch(AccessTools.Method(AccessTools.TypeByName("ProjectMage.particles.ParticleManager"), "UpdateParticles"), prefix: skip);
            Log.LogInfo("SnsMapMod loaded");
        }

        static void AfterVersionDraw() { MapOverlay.Draw(); }

        static bool SkipWhenPaused() { return !MapOverlay.Paused; }
    }
}
