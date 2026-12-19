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

        [HarmonyPatch(typeof(Game), "OnSpawn")]
        public static class Game_OnSpawn_Patch
        {
            public static void Postfix(Game __instance)
            {
                if (__instance == null || __instance.gameObject == null)
                    return;

                if (__instance.gameObject.GetComponent<TileSpeedConfigUI>() == null)
                {
                    __instance.gameObject.AddComponent<TileSpeedConfigUI>();
                    Debug.Log($"[CustomizeMovespeedOnTile] 游戏内配置面板已挂载，按 {ConfigManager.ToggleKeyCode} 开关。");
                }
            }
        }

        private static bool IsPointerOrScrollAction(KButtonEvent e)
        {
            return e.IsAction(Action.MouseLeft)
                || e.IsAction(Action.ShiftMouseLeft)
                || e.IsAction(Action.MouseRight)
                || e.IsAction(Action.MouseMiddle)
                || e.IsAction(Action.ZoomIn)
                || e.IsAction(Action.ZoomOut);
        }

        [HarmonyPatch(typeof(PlayerController), "OnKeyDown")]
        public static class PlayerController_OnKeyDown_Patch
        {
            public static bool Prefix(KButtonEvent e)
            {
                if (e == null)
                    return true;

                if (TileSpeedConfigUI.IsTypingInWindow ||
                    TileSpeedConfigUI.IsBindingKey ||
                    (TileSpeedConfigUI.ShouldBlockPointer && IsPointerOrScrollAction(e)))
                {
                    e.Consumed = true;
                    return false;
                }

                return true;
            }
        }

        [HarmonyPatch(typeof(PlayerController), "UpdateHover")]
        public static class PlayerController_UpdateHover_Patch
        {
            public static bool Prefix(InterfaceTool ___activeTool)
            {
                if (TileSpeedConfigUI.ShouldBlockPointer)
                {
                    if (___activeTool != null)
                        ___activeTool.OnFocus(false);
                    return false;
                }

                return true;
            }
        }

        [HarmonyPatch(typeof(InterfaceTool), "ShowHoverUI")]
        public static class InterfaceTool_ShowHoverUI_Patch
        {
            public static bool Prefix(ref bool __result)
            {
                if (TileSpeedConfigUI.ShouldBlockPointer)
                {
                    __result = false;
                    return false;
                }

                return true;
            }
        }

        [HarmonyPatch(typeof(CameraController), "OnKeyDown")]
        public static class CameraController_OnKeyDown_Patch
        {
            public static bool Prefix(KButtonEvent e)
            {
                if (e == null)
                    return true;

                if (TileSpeedConfigUI.IsTypingInWindow ||
                    TileSpeedConfigUI.IsBindingKey ||
                    (TileSpeedConfigUI.ShouldBlockPointer &&
                     (e.IsAction(Action.ZoomIn) || e.IsAction(Action.ZoomOut) || e.IsAction(Action.MouseMiddle))))
                {
                    e.Consumed = true;
                    return false;
                }

                return true;
            }
        }
    }
}
