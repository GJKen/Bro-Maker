using BroMakerLib.CustomObjects;
using HarmonyLib;
using UnityEngine;

namespace BroMakerLib
{
    [HarmonyPatch(typeof(PlayerHUD), "FlashAvatar")]
    internal static class PlayerHUD_FlashAvatarCleanup_Patch
    {
        private static void Postfix(PlayerHUD __instance, bool primaryAvatar, int ___playerNum)
        {
            if (!Main.enabled || !__instance.gameObject.activeInHierarchy ||
                ___playerNum < 0 || ___playerNum >= HeroController.players.Length) return;
            Player player = HeroController.players[___playerNum];
            if (player == null || !(player.character is ICustomHero)) return;

            // Match the renderers used by the vanilla flash coroutine. Its first
            // write has already instantiated the material when this postfix runs.
            Renderer renderer = primaryAvatar ? __instance.GetComponent<Renderer>() :
                __instance.secondAvatar.GetComponent<Renderer>();
            var cleanup = __instance.GetComponent<AvatarFlashCleanup>();
            if (cleanup == null) cleanup = __instance.gameObject.AddComponent<AvatarFlashCleanup>();
            cleanup.Track(renderer.sharedMaterial, primaryAvatar);
        }
    }

    internal sealed class AvatarFlashCleanup : MonoBehaviour
    {
        private Material primary;
        private Material secondary;

        internal void Track(Material material, bool primaryAvatar)
        {
            if (primaryAvatar) primary = material;
            else secondary = material;
        }

        private void OnDisable()
        {
            // Vanilla HUD deactivation stops FlashAvatarCoroutine before its
            // neutral write. Remove this cleanup if the game fixes cancellation.
            Restore(primary);
            Restore(secondary);
            primary = secondary = null;
        }

        private static void Restore(Material material)
        {
            if (material != null && material.HasProperty("_TintColor"))
                material.SetColor("_TintColor", Color.gray);
        }
    }
}
