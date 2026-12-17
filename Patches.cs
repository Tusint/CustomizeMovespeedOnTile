using HarmonyLib;
using UnityEngine;

namespace CustomizeMovespeedOnTile
{
    public static class Patches
    {
        [HarmonyPatch(typeof(MinionIdentity), "OnSpawn")]
        public static class MinionIdentity_OnSpawn_Patch
        {
            public static void Postfix(MinionIdentity __instance)
            {
                if (__instance == null || __instance.gameObject == null)
                    return;

                if (__instance.gameObject.GetComponent<TileSpeedModifier>() == null)
                {
                    __instance.gameObject.AddComponent<TileSpeedModifier>();
                }
            }
        }
    }
}
