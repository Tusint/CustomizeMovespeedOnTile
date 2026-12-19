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
            "砖块移动速度倍率配置（1.0 = 0%，1.25 = +25%，1.5 = +50%，0.75 = -25%；可直接修改 Multiplier，或在游戏内按 F9 打开配置面板实时编辑保存）";

        /// <summary>
        /// 开关游戏内配置面板的快捷键（Unity KeyCode 名称，默认 F9）
        /// </summary>
        public string ToggleKey { get; set; } = "F9";

        /// <summary>
        /// 游戏内配置面板默认字号（默认 16，范围 10~36）
        /// </summary>
        public int FontSize { get; set; } = 16;

        /// <summary>
        /// 游戏内配置面板背景不透明度（默认 0.94，范围 0.3~1.0）
        /// </summary>
        public float BackgroundOpacity { get; set; } = 0.94f;

        /// <summary>
        /// 窗口初始位置与尺寸
        /// </summary>
        public float WindowX { get; set; } = 80f;
        public float WindowY { get; set; } = 80f;
        public float WindowWidth { get; set; } = 980f;
        public float WindowHeight { get; set; } = 660f;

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
        public static string ConfigPath { get; private set; }
        public static int ConfigVersion { get; private set; }
        public static KeyCode ToggleKeyCode { get; private set; } = KeyCode.F9;

        private static Dictionary<string, float> _lookup =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        public static void LoadConfig()
        {
            try
            {
                string dllPath = Assembly.GetExecutingAssembly().Location;
                string modFolder = Path.GetDirectoryName(dllPath);
                ConfigPath = Path.Combine(modFolder, "config.json");

                if (File.Exists(ConfigPath))
                {
                    string jsonContent = File.ReadAllText(ConfigPath, Encoding.UTF8);
                    ModConfig loaded = JsonConvert.DeserializeObject<ModConfig>(jsonContent);

                    bool hasTiles = loaded?.Tiles != null && loaded.Tiles.Count > 0;
                    bool hasLegacy = loaded?.SpeedMultipliers != null && loaded.SpeedMultipliers.Count > 0;

                    if (loaded != null && (hasTiles || hasLegacy))
                    {
                        Config = loaded;
                        if (Config.Tiles == null)
                            Config.Tiles = new Dictionary<string, TileSpeedEntry>();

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
                    if (WriteConfigToDisk(ConfigPath, out _))
                    {
                        Debug.Log($"[CustomizeMovespeedOnTile] 已自动生成默认配置文件: {ConfigPath}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CustomizeMovespeedOnTile] 读取配置文件失败: {ex.Message}，使用内置默认配置。");
                Config = ModConfig.CreateDefault();
            }

            SanitizeConfig();
            RebuildLookup();
            ConfigVersion++;
        }

        public static bool SaveConfig(out string errorMessage)
        {
            errorMessage = null;

            if (Config == null)
                Config = ModConfig.CreateDefault();

            if (Config.Tiles == null)
                Config.Tiles = new Dictionary<string, TileSpeedEntry>();

            // 若之前读取的是旧版平铺格式，保存时统一迁移到 Tiles 并置空 SpeedMultipliers
            MigrateLegacySpeedMultipliers();

            if (string.IsNullOrEmpty(ConfigPath))
            {
                string dllPath = Assembly.GetExecutingAssembly().Location;
                string modFolder = Path.GetDirectoryName(dllPath);
                ConfigPath = Path.Combine(modFolder, "config.json");
            }

            SanitizeConfig();
            RebuildLookup();

            if (!WriteConfigToDisk(ConfigPath, out errorMessage))
                return false;

            ConfigVersion++;
            Debug.Log($"[CustomizeMovespeedOnTile] 已保存配置文件，共 {Config.Tiles.Count} 个砖块配置 (ConfigVersion={ConfigVersion})。");
            return true;
        }

        /// <summary>
        /// 仅持久化 UI 偏好设置（如窗口尺寸、快捷键）到 config.json，不改动已保存的砖块倍率配置，
        /// 也不递增 ConfigVersion，避免触发复制人无谓重算移速。
        /// </summary>
        public static bool SaveUiPreferences(out string errorMessage)
        {
            errorMessage = null;

            if (Config == null)
                Config = ModConfig.CreateDefault();

            if (string.IsNullOrEmpty(ConfigPath))
            {
                string dllPath = Assembly.GetExecutingAssembly().Location;
                string modFolder = Path.GetDirectoryName(dllPath);
                ConfigPath = Path.Combine(modFolder, "config.json");
            }

            SanitizeConfig();

            if (!WriteConfigToDisk(ConfigPath, out errorMessage))
                return false;

            Debug.Log($"[CustomizeMovespeedOnTile] 已自动保存 UI 偏好（ToggleKey={Config.ToggleKey}, Size={Config.WindowWidth:0}x{Config.WindowHeight:0}）。");
            return true;
        }

        public static bool SetToggleKey(KeyCode key, out string errorMessage)
        {
            Config.ToggleKey = key.ToString();
            ToggleKeyCode = key;
            return SaveUiPreferences(out errorMessage);
        }

        private static void MigrateLegacySpeedMultipliers()
        {
            if (Config.SpeedMultipliers == null)
                return;

            foreach (var kv in Config.SpeedMultipliers)
            {
                if (string.IsNullOrEmpty(kv.Key))
                    continue;

                string existingKey = FindTileKey(Config.Tiles, kv.Key);
                if (existingKey == null)
                {
                    Config.Tiles[kv.Key] = new TileSpeedEntry
                    {
                        Name = kv.Key,
                        Multiplier = kv.Value
                    };
                }
            }

            Config.SpeedMultipliers = null;
        }

        public static string FindTileKey(Dictionary<string, TileSpeedEntry> dict, string tileId)
        {
            if (dict == null || string.IsNullOrEmpty(tileId))
                return null;

            if (dict.ContainsKey(tileId))
                return tileId;

            foreach (var key in dict.Keys)
            {
                if (string.Equals(key, tileId, StringComparison.OrdinalIgnoreCase))
                    return key;
            }

            return null;
        }

        private static bool WriteConfigToDisk(string configPath, out string errorMessage)
        {
            errorMessage = null;
            try
            {
                string json = JsonConvert.SerializeObject(Config, Formatting.Indented);
                File.WriteAllText(configPath, json, new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                Debug.LogError($"[CustomizeMovespeedOnTile] 写入配置文件失败: {ex.Message}");
                return false;
            }
        }

        private static void SanitizeConfig()
        {
            Config.FontSize = Mathf.Clamp(Config.FontSize, 10, 36);
            Config.BackgroundOpacity = Mathf.Clamp(Config.BackgroundOpacity, 0.3f, 1.0f);

            if (Config.WindowWidth < 680f)
                Config.WindowWidth = 680f;

            if (Config.WindowHeight < 420f)
                Config.WindowHeight = 420f;

            if (!string.IsNullOrEmpty(Config.ToggleKey) &&
                Enum.TryParse(Config.ToggleKey.Trim(), true, out KeyCode parsed))
            {
                ToggleKeyCode = parsed;
            }
            else
            {
                ToggleKeyCode = KeyCode.F9;
                Debug.LogWarning($"[CustomizeMovespeedOnTile] 无法解析快捷键 '{Config.ToggleKey}'，已回退为 F9。");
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
