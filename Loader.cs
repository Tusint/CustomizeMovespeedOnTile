using System.Reflection;
using HarmonyLib;
using KMod;
using UnityEngine;

namespace CustomizeMovespeedOnTile
{
    public class Loader : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);

            Debug.Log("[CustomizeMovespeedOnTile] === Mod Loading Started ===");

            // 加载或生成默认配置文件
            ConfigManager.LoadConfig();

            // 应用所有 Harmony 补丁
            harmony.PatchAll(Assembly.GetExecutingAssembly());

            Debug.Log("[CustomizeMovespeedOnTile] === Patches Applied Successfully ===");
        }
    }
}
