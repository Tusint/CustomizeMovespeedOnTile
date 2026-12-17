using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

namespace CustomizeMovespeedOnTile
{
    public class TileSpeedEntry
    {
        /// <summary>
        /// 砖块中英文备注名称（仅供阅读，不影响游戏逻辑）
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 目标移动速度倍率（1.0 = 0%，1.25 = +25%，1.5 = +50%，0.75 = -25%）
        /// </summary>
        public float Multiplier { get; set; } = 1.0f;
    }

    public class ModConfig
    {
        public string Description { get; set; } =
            "砖块移动速度倍率配置（1.0 = 0%，1.25 = +25%，1.5 = +50%，0.75 = -25%；直接修改 Multiplier 即可）";

        public Dictionary<string, TileSpeedEntry> Tiles { get; set; } = new Dictionary<string, TileSpeedEntry>();

        /// <summary>
        /// 兼容旧版平铺格式（仅在读取旧版 config.json 时生效，默认生成时不输出）
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public Dictionary<string, float> SpeedMultipliers { get; set; }

        public static ModConfig CreateDefault()
        {
            return new ModConfig
            {
                Tiles = new Dictionary<string, TileSpeedEntry>
                {
                    ["Tile"] = new TileSpeedEntry { Name = "砖块 (Tile, 原版 +25%)", Multiplier = 1.25f },
                    ["MeshTile"] = new TileSpeedEntry { Name = "网格砖 (Mesh Tile, 原版 0%)", Multiplier = 1.0f },
                    ["CarpetTile"] = new TileSpeedEntry { Name = "地毯砖 (Carpeted Tile, 原版 -25%)", Multiplier = 0.75f },
                    ["GasPermeableMembrane"] = new TileSpeedEntry { Name = "透气砖 (Airflow Tile, 原版 0%)", Multiplier = 1.0f },
                    ["InsulationTile"] = new TileSpeedEntry { Name = "隔热砖 (Insulated Tile, 原版 0%)", Multiplier = 1.0f },
                    ["MetalTile"] = new TileSpeedEntry { Name = "金属砖 (Metal Tile, 原版 +50%)", Multiplier = 1.5f },
                    ["GlassTile"] = new TileSpeedEntry { Name = "窗户砖 (Window Tile, 原版 0%)", Multiplier = 1.0f },
                    ["BunkerTile"] = new TileSpeedEntry { Name = "地堡砖 (Bunker Tile, 原版 0%)", Multiplier = 1.0f },
                    ["StorageTile"] = new TileSpeedEntry { Name = "存储砖 (Storage Tile, 原版 0%)", Multiplier = 1.0f },
                    ["PlasticTile"] = new TileSpeedEntry { Name = "塑料砖 (Plastic Tile, 原版 +50%)", Multiplier = 1.5f },
                    ["WoodTile"] = new TileSpeedEntry { Name = "木砖 (Wood Tile, 寒霜行星包 DLC, 原版 +25%)", Multiplier = 1.25f },
                    ["FarmTile"] = new TileSpeedEntry { Name = "土培砖 (Farm Tile, 原版 0%)", Multiplier = 1.0f },
                    ["HydroponicFarm"] = new TileSpeedEntry { Name = "液培砖 (Hydroponic Farm, 原版 0%)", Multiplier = 1.0f },
                    ["MouldingTile"] = new TileSpeedEntry { Name = "镶边砖 (Moulding Tile, Ronivan 工业革命 Mod)", Multiplier = 1.0f },
                    ["InsulationCompositionTile"] = new TileSpeedEntry { Name = "复合隔热砖 (Insulation Composition Tile, Ronivan 工业革命 Mod)", Multiplier = 1.0f }
                }
            };
        }
    }

    public static class ConfigManager
    {
        public static ModConfig Config { get; private set; } = ModConfig.CreateDefault();

        private static Dictionary<string, float> _lookup =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        public static void LoadConfig()
        {
            try
            {
                string dllPath = Assembly.GetExecutingAssembly().Location;
                string modFolder = Path.GetDirectoryName(dllPath);
                string configPath = Path.Combine(modFolder, "config.json");

                if (File.Exists(configPath))
                {
                    string jsonContent = File.ReadAllText(configPath, Encoding.UTF8);
                    ModConfig loaded = JsonConvert.DeserializeObject<ModConfig>(jsonContent);

                    bool hasTiles = loaded?.Tiles != null && loaded.Tiles.Count > 0;
                    bool hasLegacy = loaded?.SpeedMultipliers != null && loaded.SpeedMultipliers.Count > 0;

                    if (hasTiles || hasLegacy)
                    {
                        Config = loaded;
                        int count = hasTiles ? Config.Tiles.Count : Config.SpeedMultipliers.Count;
                        Debug.Log($"[CustomizeMovespeedOnTile] 成功加载配置文件，共 {count} 个砖块速度配置。");
                    }
                    else
                    {
                        Debug.LogWarning("[CustomizeMovespeedOnTile] 配置文件为空或格式无效，使用内置默认配置。");
                        Config = ModConfig.CreateDefault();
                    }
                }
                else
                {
                    Config = ModConfig.CreateDefault();
                    SaveDefaultConfig(configPath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CustomizeMovespeedOnTile] 读取配置文件失败: {ex.Message}，使用内置默认配置。");
                Config = ModConfig.CreateDefault();
            }

            RebuildLookup();
        }

        private static void SaveDefaultConfig(string configPath)
        {
            try
            {
                string json = JsonConvert.SerializeObject(Config, Formatting.Indented);
                File.WriteAllText(configPath, json, new UTF8Encoding(false));
                Debug.Log($"[CustomizeMovespeedOnTile] 已自动生成默认配置文件: {configPath}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CustomizeMovespeedOnTile] 生成默认配置文件失败: {ex.Message}");
            }
        }

        private static void RebuildLookup()
        {
            _lookup = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            if (Config == null) return;

            if (Config.SpeedMultipliers != null)
            {
                foreach (var kv in Config.SpeedMultipliers)
                {
                    if (!string.IsNullOrEmpty(kv.Key))
                    {
                        _lookup[kv.Key] = kv.Value;
                    }
                }
            }

            if (Config.Tiles != null)
            {
                foreach (var kv in Config.Tiles)
                {
                    if (!string.IsNullOrEmpty(kv.Key) && kv.Value != null)
                    {
                        _lookup[kv.Key] = kv.Value.Multiplier;
                    }
                }
            }
        }

        public static bool TryGetMultiplier(string tileId, out float multiplier)
        {
            multiplier = 1.0f;
            if (string.IsNullOrEmpty(tileId) || _lookup == null)
                return false;

            return _lookup.TryGetValue(tileId, out multiplier);
        }
    }
}
