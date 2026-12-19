using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace CustomizeMovespeedOnTile
{
    public class TileSpeedConfigUI : MonoBehaviour
    {
        private const int WindowId = 824913;
        private const string TextFieldControlPrefix = "CustomizeMovespeedOnTile_Input_";
        private const float MinMultiplier = 0.1f;
        private const float MaxMultiplier = 10.0f;
        private const float SliderMin = 0.25f;
        private const float SliderMax = 3.0f;
        private const float DiffEpsilon = 0.001f;
        private const float MinWindowWidth = 680f;
        private const float MinWindowHeight = 420f;
        private const float ResizeHandleSize = 18f;

        private static readonly KeyCode[] BindableKeys = BuildBindableKeys();

        private static KeyCode[] BuildBindableKeys()
        {
            var list = new List<KeyCode>();
            foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
            {
                if (key == KeyCode.None || key == KeyCode.Escape)
                    continue;
                // 排除鼠标按键与手柄按键
                if (key >= KeyCode.Mouse0)
                    continue;
                // 排除单独的修饰键（防止误锁死在 Shift/Ctrl/Alt 等）
                if (key == KeyCode.LeftShift || key == KeyCode.RightShift ||
                    key == KeyCode.LeftControl || key == KeyCode.RightControl ||
                    key == KeyCode.LeftAlt || key == KeyCode.RightAlt ||
                    key == KeyCode.LeftCommand || key == KeyCode.RightCommand ||
                    key == KeyCode.LeftApple || key == KeyCode.RightApple ||
                    key == KeyCode.LeftWindows || key == KeyCode.RightWindows ||
                    key == KeyCode.AltGr || key == KeyCode.CapsLock ||
                    key == KeyCode.Numlock || key == KeyCode.ScrollLock)
                    continue;

                list.Add(key);
            }
            return list.ToArray();
        }

        private sealed class TileDraftEntry
        {
            public string TileId;
            public string DisplayName;
            public string OriginalConfigName;
            public float VanillaMultiplier;
            public float DraftMultiplier;
            public string TextBuffer;
            public bool InConfig;
            public bool IsManualAdd;
            public bool IsMissingDef;
            public bool HasParseError;

            public bool IsModifiedFromVanilla =>
                Mathf.Abs(DraftMultiplier - VanillaMultiplier) > DiffEpsilon;
        }

        private static TileSpeedConfigUI _activeInstance;

        private bool _isVisible;
        private bool _dirty;
        private bool _onlyConfiguredOrModified;
        private bool _pointerCapturedByWindow;
        private bool _isTypingInWindow;
        private bool _isBindingKey;
        private bool _isResizing;
        private bool _clearFocusPending;
        private Vector2 _resizeStartMouse;
        private Vector2 _resizeStartSize;
        private string _searchText = string.Empty;

        /// <summary>
        /// 当前鼠标位于配置窗口内或正在拖拽窗口/滑块时返回 true，供 Harmony 补丁拦截底层游戏点击、滚轮缩放与悬停提示。
        /// </summary>
        public static bool ShouldBlockPointer
        {
            get
            {
                var inst = _activeInstance;
                if (inst == null || !inst._isVisible)
                    return false;

                return inst._pointerCapturedByWindow || inst.IsMouseOverWindowInternal();
            }
        }

        /// <summary>
        /// 当前是否正在配置窗口的 TextField 中输入文本，供 Harmony 补丁避免触发游戏快捷键（如 WASD/空格）。
        /// </summary>
        public static bool IsTypingInWindow
        {
            get
            {
                var inst = _activeInstance;
                return inst != null && inst._isVisible && inst._isTypingInWindow;
            }
        }

        /// <summary>
        /// 当前是否正在监听新快捷键，供 Harmony 补丁避免绑定期间触发游戏快捷键。
        /// </summary>
        public static bool IsBindingKey
        {
            get
            {
                var inst = _activeInstance;
                return inst != null && inst._isVisible && inst._isBindingKey;
            }
        }

        private bool IsMouseOverWindowInternal()
        {
            Vector2 guiMousePos = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            return _windowRect.Contains(guiMousePos);
        }

        private int _fontSize = 16;
        private int _styledFontSize = -1;
        private Rect _windowRect;
        private Vector2 _scrollPos = Vector2.zero;

        private string _statusMessage;
        private bool _statusIsError;
        private float _statusExpireTime;

        private readonly List<TileDraftEntry> _entries = new List<TileDraftEntry>();

        private Texture2D _windowBgTex;
        private Texture2D _rowAltBgTex;
        private Texture2D _rowHighlightBgTex;
        private Texture2D _buttonBgTex;
        private Texture2D _buttonHoverBgTex;
        private Texture2D _saveButtonBgTex;
        private Texture2D _saveButtonHoverBgTex;
        private Texture2D _bindingButtonBgTex;
        private Texture2D _bindingButtonHoverBgTex;
        private Texture2D _textFieldBgTex;
        private Texture2D _resizeGripTex;
        private Texture2D _resizeGripHoverTex;

        private GUIStyle _windowStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _saveButtonStyle;
        private GUIStyle _bindingButtonStyle;
        private GUIStyle _textFieldStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _headerRowStyle;
        private GUIStyle _cellStyle;
        private GUIStyle _nameStyle;
        private GUIStyle _mutedStyle;
        private GUIStyle _metaLabelStyle;
        private GUIStyle _statusOkStyle;
        private GUIStyle _statusErrorStyle;
        private GUIStyle _rowNormalStyle;
        private GUIStyle _rowAltStyle;
        private GUIStyle _rowHighlightStyle;
        private GUIStyle _badgeConfiguredStyle;
        private GUIStyle _badgeModifiedStyle;
        private GUIStyle _badgeManualStyle;
        private GUIStyle _badgeMissingStyle;
        private GUIStyle _badgeVanillaStyle;

        private void Awake()
        {
            _activeInstance = this;
            var cfg = ConfigManager.Config;
            _fontSize = Mathf.Clamp(cfg.FontSize, 10, 36);
            _windowRect = new Rect(cfg.WindowX, cfg.WindowY, cfg.WindowWidth, cfg.WindowHeight);
        }

        private void OnDestroy()
        {
            if (_activeInstance == this)
                _activeInstance = null;

            _pointerCapturedByWindow = false;
            _isTypingInWindow = false;
            _isBindingKey = false;
            _isResizing = false;
            _clearFocusPending = false;

            DestroyTex(ref _windowBgTex);
            DestroyTex(ref _rowAltBgTex);
            DestroyTex(ref _rowHighlightBgTex);
            DestroyTex(ref _buttonBgTex);
            DestroyTex(ref _buttonHoverBgTex);
            DestroyTex(ref _saveButtonBgTex);
            DestroyTex(ref _saveButtonHoverBgTex);
            DestroyTex(ref _bindingButtonBgTex);
            DestroyTex(ref _bindingButtonHoverBgTex);
            DestroyTex(ref _textFieldBgTex);
            DestroyTex(ref _resizeGripTex);
            DestroyTex(ref _resizeGripHoverTex);
        }

        private static void DestroyTex(ref Texture2D tex)
        {
            if (tex != null)
            {
                Destroy(tex);
                tex = null;
            }
        }

        private static Texture2D MakeSolidTex(Color color)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeResizeGripTex(int size, Color lineColor)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Texture2D 原点在左下角，右下角斜纹满足 (x - y) 在靠近 (size-1, 0) 的三条对角线
                    int dist = (size - 1 - x) + y;
                    bool onLine = (dist >= 2 && dist <= 3) || (dist >= 6 && dist <= 7) || (dist >= 10 && dist <= 11);
                    bool inCorner = x >= 2 && y <= size - 3 && (x + (size - 1 - y)) >= size;
                    tex.SetPixel(x, y, (onLine && inCorner) ? lineColor : clear);
                }
            }
            tex.Apply();
            return tex;
        }

        private void Update()
        {
            // 绑定快捷键时最优先拦截按键，避免刚绑定完就立刻把窗口关掉
            if (_isVisible && _isBindingKey)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    _isBindingKey = false;
                    SetStatus("已取消绑定快捷键。");
                    return;
                }

                for (int i = 0; i < BindableKeys.Length; i++)
                {
                    KeyCode key = BindableKeys[i];
                    if (Input.GetKeyDown(key))
                    {
                        _isBindingKey = false;
                        if (ConfigManager.SetToggleKey(key, out string err))
                        {
                            if (key == KeyCode.F8)
                                SetStatus("快捷键已绑定为 F8 并自动保存（提示：F8 为 CropConsumptionMonitor 默认热键，若同时安装请注意冲突）。", durationSeconds: 7f);
                            else
                                SetStatus($"快捷键已绑定为 {key} 并自动保存。");
                        }
                        else
                        {
                            SetStatus($"快捷键已切换为 {key}，但写入配置失败：{err}", isError: true);
                        }
                        return;
                    }
                }
                return;
            }

            if (Input.GetKeyDown(ConfigManager.ToggleKeyCode))
            {
                _isVisible = !_isVisible;
                if (_isVisible)
                {
                    RebuildDrafts();
                }
                else
                {
                    _pointerCapturedByWindow = false;
                    _isTypingInWindow = false;
                    _isBindingKey = false;
                    _isResizing = false;
                    _clearFocusPending = true;
                }
            }

            if (!_isVisible)
            {
                _pointerCapturedByWindow = false;
                _isTypingInWindow = false;
                _isBindingKey = false;
                _isResizing = false;
                return;
            }

            // 拖拽右下角缩放窗口：使用屏幕坐标避免窗口尺寸变动引起局部坐标抖动
            if (_isResizing)
            {
                if (Input.GetMouseButton(0))
                {
                    Vector2 guiMousePos = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
                    Vector2 delta = guiMousePos - _resizeStartMouse;
                    float maxW = Mathf.Max(MinWindowWidth, Screen.width - _windowRect.x - 10f);
                    float maxH = Mathf.Max(MinWindowHeight, Screen.height - _windowRect.y - 10f);
                    _windowRect.width = Mathf.Clamp(_resizeStartSize.x + delta.x, MinWindowWidth, maxW);
                    _windowRect.height = Mathf.Clamp(_resizeStartSize.y + delta.y, MinWindowHeight, maxH);
                    _pointerCapturedByWindow = true;
                }
                else
                {
                    FinishResizing();
                }
            }

            bool anyMouseDown = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);
            bool anyMouseHeld = Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2);

            if (anyMouseDown)
            {
                if (IsMouseOverWindowInternal())
                {
                    _pointerCapturedByWindow = true;
                }
                else
                {
                    if (_isTypingInWindow)
                    {
                        // 点击窗口外部时取消输入框焦点，立即恢复游戏快捷键
                        _isTypingInWindow = false;
                        _clearFocusPending = true;
                    }
                    if (_isBindingKey)
                    {
                        _isBindingKey = false;
                    }
                }
            }

            if (!anyMouseHeld && !_isResizing)
            {
                _pointerCapturedByWindow = false;
            }
        }

        private void FinishResizing()
        {
            _isResizing = false;
            bool changed = Mathf.Abs(_windowRect.width - _resizeStartSize.x) >= 1f ||
                           Mathf.Abs(_windowRect.height - _resizeStartSize.y) >= 1f;
            if (!changed)
                return;

            ConfigManager.Config.WindowWidth = Mathf.Round(_windowRect.width);
            ConfigManager.Config.WindowHeight = Mathf.Round(_windowRect.height);
            if (!ConfigManager.SaveUiPreferences(out string err))
            {
                SetStatus($"窗口尺寸自动保存失败：{err}", isError: true);
            }
        }

        private void SetStatus(string message, bool isError = false, float durationSeconds = 5f)
        {
            _statusMessage = message;
            _statusIsError = isError;
            _statusExpireTime = Time.unscaledTime + durationSeconds;
        }

        private void RebuildDrafts()
        {
            _entries.Clear();
            _dirty = false;

            var existingEntries = BuildExistingConfigMap();
            var scannedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. 自动扫描已加载的砖块 BuildingDef（默认仅收录 FoundationTile 层且未废弃、可建造的建筑）
            if (Assets.BuildingDefs != null)
            {
                for (int i = 0; i < Assets.BuildingDefs.Count; i++)
                {
                    BuildingDef def = Assets.BuildingDefs[i];
                    if (def == null || def.BuildingComplete == null || def.Deprecated)
                        continue;

                    if (def.ObjectLayer != ObjectLayer.FoundationTile)
                        continue;

                    bool inConfig = existingEntries.TryGetValue(def.PrefabID, out var existing);

                    // 非已配置砖块时，仅收录建造菜单中可见且符合当前存档 DLC 的砖块
                    if (!inConfig)
                    {
                        if (!def.ShouldShowInBuildMenu())
                            continue;

                        if (!IsDlcValidForCurrentSave(def))
                            continue;
                    }

                    if (!scannedIds.Add(def.PrefabID))
                        continue;

                    float vanillaMult = ReadVanillaMultiplier(def.BuildingComplete);
                    string strippedName = StripRichText(def.Name, def.PrefabID);
                    float initialMult = inConfig ? existing.Multiplier : vanillaMult;

                    string displayName = inConfig && !string.IsNullOrWhiteSpace(existing.OriginalName)
                        ? existing.OriginalName
                        : strippedName;

                    _entries.Add(new TileDraftEntry
                    {
                        TileId = inConfig ? existing.TileId : def.PrefabID,
                        DisplayName = displayName,
                        OriginalConfigName = inConfig ? existing.OriginalName : null,
                        VanillaMultiplier = vanillaMult,
                        DraftMultiplier = initialMult,
                        TextBuffer = FormatMultiplier(initialMult),
                        InConfig = inConfig,
                        IsManualAdd = false,
                        IsMissingDef = false
                    });
                }
            }

            // 2. 补充 config.json 中存在但不在 FoundationTile 自动扫描结果里的条目（如第三方 Mod 特殊地块或已卸载 Mod 残留）
            foreach (var kv in existingEntries)
            {
                if (scannedIds.Contains(kv.Key))
                    continue;

                var existing = kv.Value;
                BuildingDef def = Assets.GetBuildingDef(existing.TileId);
                bool hasDef = def != null && def.BuildingComplete != null;
                float vanillaMult = hasDef ? ReadVanillaMultiplier(def.BuildingComplete) : 1.0f;

                string displayName = !string.IsNullOrWhiteSpace(existing.OriginalName)
                    ? existing.OriginalName
                    : (hasDef ? StripRichText(def.Name, existing.TileId) : existing.TileId);

                _entries.Add(new TileDraftEntry
                {
                    TileId = existing.TileId,
                    DisplayName = displayName,
                    OriginalConfigName = existing.OriginalName,
                    VanillaMultiplier = vanillaMult,
                    DraftMultiplier = existing.Multiplier,
                    TextBuffer = FormatMultiplier(existing.Multiplier),
                    InConfig = true,
                    IsManualAdd = false,
                    IsMissingDef = !hasDef
                });
            }

            SortEntries();
        }

        private sealed class ExistingConfigRecord
        {
            public string TileId;
            public string OriginalName;
            public float Multiplier;
        }

        private static Dictionary<string, ExistingConfigRecord> BuildExistingConfigMap()
        {
            var map = new Dictionary<string, ExistingConfigRecord>(StringComparer.OrdinalIgnoreCase);
            var cfg = ConfigManager.Config;
            if (cfg == null)
                return map;

            if (cfg.SpeedMultipliers != null)
            {
                foreach (var kv in cfg.SpeedMultipliers)
                {
                    if (string.IsNullOrEmpty(kv.Key))
                        continue;

                    map[kv.Key] = new ExistingConfigRecord
                    {
                        TileId = kv.Key,
                        OriginalName = null,
                        Multiplier = kv.Value
                    };
                }
            }

            if (cfg.Tiles != null)
            {
                foreach (var kv in cfg.Tiles)
                {
                    if (string.IsNullOrEmpty(kv.Key) || kv.Value == null)
                        continue;

                    map[kv.Key] = new ExistingConfigRecord
                    {
                        TileId = kv.Key,
                        OriginalName = kv.Value.Name,
                        Multiplier = kv.Value.Multiplier
                    };
                }
            }

            return map;
        }

        private static bool IsDlcValidForCurrentSave(BuildingDef def)
        {
            try
            {
                return Game.IsCorrectDlcActiveForCurrentSave(def);
            }
            catch
            {
                return true;
            }
        }

        private static float ReadVanillaMultiplier(GameObject prefabOrObj)
        {
            if (prefabOrObj == null)
                return 1.0f;

            SimCellOccupier occupier = prefabOrObj.GetComponent<SimCellOccupier>();
            return occupier != null ? occupier.movementSpeedMultiplier : 1.0f;
        }

        private static string StripRichText(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return fallback ?? string.Empty;

            return STRINGS.UI.StripLinkFormatting(raw).Trim();
        }

        private void SortEntries()
        {
            _entries.Sort((a, b) =>
            {
                int cmp = b.IsManualAdd.CompareTo(a.IsManualAdd);
                if (cmp != 0) return cmp;

                cmp = b.InConfig.CompareTo(a.InConfig);
                if (cmp != 0) return cmp;

                return string.Compare(a.TileId, b.TileId, StringComparison.OrdinalIgnoreCase);
            });
        }

        private void AddSelectedTile()
        {
            GameObject target = SelectTool.Instance?.selected != null
                ? SelectTool.Instance.selected.gameObject
                : null;

            // 若当前未直接选中建筑物体，回退检查选中格子上的 FoundationTile 层
            if (target == null && SelectTool.Instance != null)
            {
                int cell = SelectTool.Instance.GetSelectedCell();
                if (Grid.IsValidCell(cell))
                {
                    target = Grid.Objects[cell, (int)ObjectLayer.FoundationTile];
                }
            }

            if (target == null)
            {
                SetStatus("未检测到选中的建筑或砖块，请先在游戏画面中点击一块砖/地块。", isError: true);
                return;
            }

            KPrefabID kpid = target.GetComponent<KPrefabID>();
            if (kpid == null || string.IsNullOrEmpty(kpid.PrefabTag.Name))
            {
                SetStatus("选中的对象没有有效的 PrefabID，无法添加。", isError: true);
                return;
            }

            string tileId = kpid.PrefabTag.Name;
            string displayName = StripRichText(target.GetProperName(), tileId);
            float baseMult = ReadVanillaMultiplier(target);

            var existing = _entries.FirstOrDefault(e =>
                string.Equals(e.TileId, tileId, StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                existing.IsManualAdd = true;
                SortEntries();
                _searchText = string.Empty;
                _scrollPos = Vector2.zero;
                SetStatus($"已定位并置顶：{existing.TileId}（{displayName}）。");
                return;
            }

            var added = new TileDraftEntry
            {
                TileId = tileId,
                DisplayName = displayName,
                OriginalConfigName = null,
                VanillaMultiplier = baseMult,
                DraftMultiplier = baseMult,
                TextBuffer = FormatMultiplier(baseMult),
                InConfig = true,
                IsManualAdd = true,
                IsMissingDef = false
            };

            _entries.Add(added);
            SortEntries();
            _searchText = string.Empty;
            _scrollPos = Vector2.zero;
            _dirty = true;
            SetStatus($"已添加选中地块：{tileId}（原版 {FormatMultiplier(baseMult)}x），请调整倍率后点击“保存并生效”。");
        }

        private void SaveDrafts()
        {
            // 校验所有文本框输入
            int invalidCount = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (!TryParseMultiplier(entry.TextBuffer, out float parsed) || parsed < MinMultiplier || parsed > MaxMultiplier)
                {
                    entry.HasParseError = true;
                    invalidCount++;
                }
                else
                {
                    entry.HasParseError = false;
                    float rounded = (float)Math.Round(parsed, 3);
                    entry.DraftMultiplier = rounded;
                    entry.TextBuffer = FormatMultiplier(rounded);
                }
            }

            if (invalidCount > 0)
            {
                SetStatus($"有 {invalidCount} 项倍率输入格式无效（请输入 {MinMultiplier:0.##} ~ {MaxMultiplier:0.##} 之间的数字），已取消保存。", isError: true);
                return;
            }

            var newTiles = new Dictionary<string, TileSpeedEntry>();
            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];

                // 仅写入“原本已在 config.json 中 / 手动添加”以及“与原版不同的已修改条目”，保持配置文件整洁
                if (!entry.InConfig && !entry.IsManualAdd && !entry.IsModifiedFromVanilla)
                    continue;

                string savedName;
                if (!string.IsNullOrWhiteSpace(entry.OriginalConfigName))
                {
                    savedName = entry.OriginalConfigName;
                }
                else if (string.Equals(entry.DisplayName, entry.TileId, StringComparison.OrdinalIgnoreCase))
                {
                    savedName = $"{entry.TileId} (原版 {FormatPercent(entry.VanillaMultiplier)})";
                }
                else
                {
                    savedName = $"{entry.DisplayName} ({entry.TileId}, 原版 {FormatPercent(entry.VanillaMultiplier)})";
                }

                newTiles[entry.TileId] = new TileSpeedEntry
                {
                    Name = savedName,
                    Multiplier = (float)Math.Round(entry.DraftMultiplier, 3)
                };
            }

            var backupTiles = ConfigManager.Config.Tiles;
            ConfigManager.Config.Tiles = newTiles;

            if (!ConfigManager.SaveConfig(out string error))
            {
                ConfigManager.Config.Tiles = backupTiles;
                SetStatus($"保存失败：{error}", isError: true);
                return;
            }

            foreach (var entry in _entries)
            {
                if (newTiles.TryGetValue(entry.TileId, out var saved))
                {
                    entry.InConfig = true;
                    entry.OriginalConfigName = saved.Name;
                    entry.DisplayName = saved.Name;
                    entry.DraftMultiplier = saved.Multiplier;
                    entry.TextBuffer = FormatMultiplier(saved.Multiplier);
                }
                else
                {
                    entry.InConfig = false;
                }
                entry.IsManualAdd = false;
            }

            _dirty = false;
            SortEntries();
            SetStatus($"已保存 {newTiles.Count} 项配置并立即生效！（复制人将在 200ms 内刷新移速）");
        }

        private void ResetAllToDefault()
        {
            var defaults = ModConfig.CreateDefault().Tiles;

            foreach (var entry in _entries)
            {
                string defaultKey = ConfigManager.FindTileKey(defaults, entry.TileId);
                float target = defaultKey != null ? defaults[defaultKey].Multiplier : entry.VanillaMultiplier;
                entry.DraftMultiplier = target;
                entry.TextBuffer = FormatMultiplier(target);
                entry.HasParseError = false;
            }

            _dirty = true;
            SetStatus("已将草稿重置为默认值，请点击“保存并生效”写入 config.json。");
        }

        private void ReloadFromDisk()
        {
            ConfigManager.LoadConfig();
            RebuildDrafts();
            SetStatus("已从 config.json 重新加载配置。");
        }

        private static float ClampMultiplier(float value)
        {
            return Mathf.Clamp(value, MinMultiplier, MaxMultiplier);
        }

        private static bool TryParseMultiplier(string text, out float value)
        {
            value = 1.0f;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            string trimmed = text.Trim();
            if (trimmed.EndsWith("x", StringComparison.OrdinalIgnoreCase))
                trimmed = trimmed.Substring(0, trimmed.Length - 1).Trim();

            return float.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                || float.TryParse(trimmed, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
        }

        private static string FormatMultiplier(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string FormatPercent(float multiplier)
        {
            int pct = Mathf.RoundToInt((multiplier - 1.0f) * 100f);
            if (pct > 0) return $"+{pct}%";
            return $"{pct}%";
        }

        private void EnsureStyles()
        {
            if (_styledFontSize == _fontSize && _windowStyle != null)
                return;

            float opacity = ConfigManager.Config.BackgroundOpacity;

            if (_windowBgTex == null)
                _windowBgTex = MakeSolidTex(new Color(0.09f, 0.11f, 0.15f, opacity));
            if (_rowAltBgTex == null)
                _rowAltBgTex = MakeSolidTex(new Color(1f, 1f, 1f, 0.055f));
            if (_rowHighlightBgTex == null)
                _rowHighlightBgTex = MakeSolidTex(new Color(0.24f, 0.45f, 0.65f, 0.28f));
            if (_buttonBgTex == null)
                _buttonBgTex = MakeSolidTex(new Color(0.20f, 0.25f, 0.33f, 0.96f));
            if (_buttonHoverBgTex == null)
                _buttonHoverBgTex = MakeSolidTex(new Color(0.28f, 0.36f, 0.48f, 0.98f));
            if (_saveButtonBgTex == null)
                _saveButtonBgTex = MakeSolidTex(new Color(0.18f, 0.50f, 0.32f, 0.98f));
            if (_saveButtonHoverBgTex == null)
                _saveButtonHoverBgTex = MakeSolidTex(new Color(0.24f, 0.62f, 0.40f, 1.0f));
            if (_bindingButtonBgTex == null)
                _bindingButtonBgTex = MakeSolidTex(new Color(0.66f, 0.44f, 0.12f, 0.98f));
            if (_bindingButtonHoverBgTex == null)
                _bindingButtonHoverBgTex = MakeSolidTex(new Color(0.78f, 0.54f, 0.16f, 1.0f));
            if (_textFieldBgTex == null)
                _textFieldBgTex = MakeSolidTex(new Color(0.05f, 0.07f, 0.10f, 0.96f));
            if (_resizeGripTex == null)
                _resizeGripTex = MakeResizeGripTex(18, new Color(0.72f, 0.78f, 0.88f, 0.72f));
            if (_resizeGripHoverTex == null)
                _resizeGripHoverTex = MakeResizeGripTex(18, new Color(0.95f, 0.98f, 1.0f, 0.98f));

            int titleFont = _fontSize + 1;
            int mutedFont = Mathf.Max(10, _fontSize - 3);
            int badgeFont = Mathf.Max(10, _fontSize - 3);
            int topPadding = Mathf.RoundToInt(titleFont * 1.95f);

            Color titleColor = new Color(0.95f, 0.97f, 1.0f);
            _windowStyle = new GUIStyle(GUI.skin.window)
            {
                fontSize = titleFont,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(14, 14, topPadding, 16)
            };
            _windowStyle.normal.background = _windowBgTex;
            _windowStyle.onNormal.background = _windowBgTex;
            _windowStyle.hover.background = _windowBgTex;
            _windowStyle.onHover.background = _windowBgTex;
            _windowStyle.active.background = _windowBgTex;
            _windowStyle.onActive.background = _windowBgTex;
            _windowStyle.focused.background = _windowBgTex;
            _windowStyle.onFocused.background = _windowBgTex;
            _windowStyle.normal.textColor = titleColor;
            _windowStyle.onNormal.textColor = titleColor;
            _windowStyle.hover.textColor = titleColor;
            _windowStyle.onHover.textColor = titleColor;
            _windowStyle.active.textColor = titleColor;
            _windowStyle.onActive.textColor = titleColor;
            _windowStyle.focused.textColor = titleColor;
            _windowStyle.onFocused.textColor = titleColor;

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.Max(11, _fontSize - 1),
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(8, 8, 4, 4)
            };
            _buttonStyle.normal.background = _buttonBgTex;
            _buttonStyle.hover.background = _buttonHoverBgTex;
            _buttonStyle.active.background = _buttonHoverBgTex;
            _buttonStyle.normal.textColor = Color.white;
            _buttonStyle.hover.textColor = Color.white;
            _buttonStyle.active.textColor = Color.white;

            _saveButtonStyle = new GUIStyle(_buttonStyle);
            _saveButtonStyle.normal.background = _saveButtonBgTex;
            _saveButtonStyle.hover.background = _saveButtonHoverBgTex;
            _saveButtonStyle.active.background = _saveButtonHoverBgTex;

            _bindingButtonStyle = new GUIStyle(_buttonStyle);
            _bindingButtonStyle.normal.background = _bindingButtonBgTex;
            _bindingButtonStyle.hover.background = _bindingButtonHoverBgTex;
            _bindingButtonStyle.active.background = _bindingButtonHoverBgTex;

            _textFieldStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = _fontSize,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(4, 4, 3, 3)
            };
            _textFieldStyle.normal.background = _textFieldBgTex;
            _textFieldStyle.focused.background = _textFieldBgTex;
            _textFieldStyle.hover.background = _textFieldBgTex;
            _textFieldStyle.normal.textColor = Color.white;
            _textFieldStyle.focused.textColor = new Color(1.0f, 0.95f, 0.65f);

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = _fontSize,
                wordWrap = false
            };
            _headerStyle.normal.textColor = new Color(0.88f, 0.93f, 1.0f);

            _headerRowStyle = new GUIStyle
            {
                padding = new RectOffset(6, 6, 0, 0)
            };

            _cellStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = _fontSize,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false
            };
            _cellStyle.normal.textColor = new Color(0.94f, 0.95f, 0.97f);

            _nameStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = _fontSize,
                fontStyle = FontStyle.Bold,
                wordWrap = false,
                clipping = TextClipping.Clip
            };
            _nameStyle.normal.textColor = new Color(0.95f, 0.97f, 1.0f);

            _mutedStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = mutedFont,
                wordWrap = true
            };
            _mutedStyle.normal.textColor = new Color(0.72f, 0.78f, 0.85f);

            _metaLabelStyle = new GUIStyle(_mutedStyle)
            {
                wordWrap = false,
                alignment = TextAnchor.MiddleLeft
            };

            _statusOkStyle = new GUIStyle(_mutedStyle)
            {
                fontStyle = FontStyle.Bold,
                fontSize = Mathf.Max(11, _fontSize - 1)
            };
            _statusOkStyle.normal.textColor = new Color(0.45f, 0.95f, 0.62f);

            _statusErrorStyle = new GUIStyle(_statusOkStyle);
            _statusErrorStyle.normal.textColor = new Color(1.0f, 0.45f, 0.42f);

            _rowNormalStyle = new GUIStyle
            {
                padding = new RectOffset(6, 6, 4, 4)
            };

            _rowAltStyle = new GUIStyle();
            _rowAltStyle.normal.background = _rowAltBgTex;
            _rowAltStyle.padding = new RectOffset(6, 6, 4, 4);

            _rowHighlightStyle = new GUIStyle();
            _rowHighlightStyle.normal.background = _rowHighlightBgTex;
            _rowHighlightStyle.padding = new RectOffset(6, 6, 4, 4);

            _badgeConfiguredStyle = CreateBadgeStyle(badgeFont, new Color(0.50f, 0.84f, 1.0f));
            _badgeModifiedStyle = CreateBadgeStyle(badgeFont, new Color(1.0f, 0.85f, 0.30f));
            _badgeManualStyle = CreateBadgeStyle(badgeFont, new Color(0.48f, 0.95f, 0.66f));
            _badgeMissingStyle = CreateBadgeStyle(badgeFont, new Color(1.0f, 0.48f, 0.45f));
            _badgeVanillaStyle = CreateBadgeStyle(badgeFont, new Color(0.68f, 0.73f, 0.80f));

            _styledFontSize = _fontSize;
        }

        private static GUIStyle CreateBadgeStyle(int fontSize, Color color)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = fontSize,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false
            };
            style.normal.textColor = color;
            return style;
        }

        private void OnGUI()
        {
            if (!_isVisible)
            {
                if (_clearFocusPending)
                {
                    GUI.FocusControl(null);
                    _clearFocusPending = false;
                }
                _isTypingInWindow = false;
                return;
            }

            if (_clearFocusPending)
            {
                GUI.FocusControl(null);
                _clearFocusPending = false;
                _isTypingInWindow = false;
            }

            if (_isTypingInWindow && Event.current != null &&
                Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                GUI.FocusControl(null);
                _isTypingInWindow = false;
                Event.current.Use();
            }

            EnsureStyles();

            _windowRect.width = Mathf.Clamp(_windowRect.width, MinWindowWidth, Mathf.Max(MinWindowWidth, Screen.width - 20f));
            _windowRect.height = Mathf.Clamp(_windowRect.height, MinWindowHeight, Mathf.Max(MinWindowHeight, Screen.height - 20f));
            _windowRect.x = Mathf.Clamp(_windowRect.x, 0f, Mathf.Max(0f, Screen.width - 140f));
            _windowRect.y = Mathf.Clamp(_windowRect.y, 0f, Mathf.Max(0f, Screen.height - 60f));

            string dirtyMark = _dirty ? " *" : string.Empty;
            string title = $"Customize Movespeed on Tile{dirtyMark}  [{ConfigManager.ToggleKeyCode} 开关]";
            _windowRect = GUI.Window(WindowId, _windowRect, DrawWindow, title, _windowStyle);

            // 仅在 OnGUI 内读取 GUI.GetNameOfFocusedControl()，避免在 Update 或 Harmony 补丁中抛异常
            string focusedName = GUI.GetNameOfFocusedControl();
            _isTypingInWindow = !string.IsNullOrEmpty(focusedName) &&
                                focusedName.StartsWith(TextFieldControlPrefix, StringComparison.Ordinal);
        }

        private void DrawWindow(int id)
        {
            float scale = _fontSize / 14f;
            float dragBarHeight = Mathf.Max(26f, _fontSize * 1.95f);

            // 顶部筛选与工具栏
            GUILayout.BeginHorizontal();
            GUILayout.Label("搜索:", _headerStyle, GUILayout.Width(46f * scale));
            GUI.SetNextControlName(TextFieldControlPrefix + "Search");
            _searchText = GUILayout.TextField(_searchText ?? string.Empty, _textFieldStyle, GUILayout.Width(170f * scale));
            if (GUILayout.Button("清空", _buttonStyle, GUILayout.Width(48f * scale)))
            {
                _searchText = string.Empty;
            }

            GUILayout.Space(8f);
            string filterLabel = _onlyConfiguredOrModified ? "仅看：已配置/已改" : "显示：全部砖块";
            if (GUILayout.Button(filterLabel, _buttonStyle, GUILayout.Width(135f * scale)))
            {
                _onlyConfiguredOrModified = !_onlyConfiguredOrModified;
            }

            GUILayout.Space(8f);
            if (GUILayout.Button("A-", _buttonStyle, GUILayout.Width(34f * scale)))
            {
                _fontSize = Mathf.Clamp(_fontSize - 2, 10, 36);
            }
            if (GUILayout.Button("A+", _buttonStyle, GUILayout.Width(34f * scale)))
            {
                _fontSize = Mathf.Clamp(_fontSize + 2, 10, 36);
            }

            GUILayout.Space(8f);
            string hotkeyLabel = _isBindingKey
                ? "请按键...(Esc取消)"
                : $"热键: {ConfigManager.ToggleKeyCode}";
            GUIStyle hotkeyStyle = _isBindingKey ? _bindingButtonStyle : _buttonStyle;
            float hotkeyWidth = _isBindingKey ? 156f * scale : 96f * scale;
            if (GUILayout.Button(hotkeyLabel, hotkeyStyle, GUILayout.Width(hotkeyWidth)))
            {
                ClearFocus();
                _isBindingKey = !_isBindingKey;
                if (_isBindingKey)
                    SetStatus("请按下要绑定的键盘按键（按 Esc 取消）...", durationSeconds: 10f);
                else
                    SetStatus("已取消绑定快捷键。");
            }

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("X", _buttonStyle, GUILayout.Width(30f * scale)))
            {
                CloseWindow();
            }
            GUILayout.EndHorizontal();

            // 提示栏
            int configuredCount = _entries.Count(e => e.InConfig || e.IsModifiedFromVanilla);
            GUILayout.Label(
                $"共扫描 {_entries.Count} 种砖块（将写入配置：{configuredCount} 种）  |  倍率说明：1.0 = 0%，1.25 = +25%，1.5 = +50%  |  输入时会自动拦截游戏快捷键，按 Esc 或点窗外恢复。",
                _mutedStyle);

            GUILayout.Space(6f);

            // 动态列宽：为窗口 padding (28)、竖滚动条 (22)、行内 padding (12) 及控件外边距/间距 (40) 预留空间，避免出现横向滚动条和右侧裁切
            float colSlider = 150f * scale;
            float colNudge = 50f * scale;
            float colInput = 64f * scale;
            float colPct = 58f * scale;
            float colReset = 52f * scale;
            float fixedColsWidth = colSlider + (colNudge * 2f) + colInput + colPct + colReset + 40f;
            float availableWidth = _windowRect.width - 28f - 22f - 12f;
            float colInfo = Mathf.Max(200f * scale, availableWidth - fixedColsWidth);

            GUILayout.BeginHorizontal(_headerRowStyle);
            GUILayout.Label("砖块名称 / ID / 状态", _headerStyle, GUILayout.Width(colInfo));
            GUILayout.Label("倍率滑块 (0.25~3.0)", _headerStyle, GUILayout.Width(colSlider));
            GUILayout.Label("微调", _headerStyle, GUILayout.Width(colNudge * 2f + 4f));
            GUILayout.Label("数值", _headerStyle, GUILayout.Width(colInput));
            GUILayout.Label("效果", _headerStyle, GUILayout.Width(colPct));
            GUILayout.Label("还原", _headerStyle, GUILayout.Width(colReset));
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);

            // 滚动列表
            _scrollPos = GUILayout.BeginScrollView(_scrollPos);

            string searchTrimmed = (_searchText ?? string.Empty).Trim();
            int shownCount = 0;

            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];

                if (_onlyConfiguredOrModified && !entry.InConfig && !entry.IsManualAdd && !entry.IsModifiedFromVanilla)
                    continue;

                if (!string.IsNullOrEmpty(searchTrimmed))
                {
                    bool hitId = entry.TileId != null && entry.TileId.IndexOf(searchTrimmed, StringComparison.OrdinalIgnoreCase) >= 0;
                    bool hitName = entry.DisplayName != null && entry.DisplayName.IndexOf(searchTrimmed, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!hitId && !hitName)
                        continue;
                }

                GUIStyle rowStyle = entry.IsManualAdd
                    ? _rowHighlightStyle
                    : (shownCount % 2 == 1 ? _rowAltStyle : _rowNormalStyle);

                GUILayout.BeginHorizontal(rowStyle);

                // 列 1：名称 + ID + 原版参照 + 状态
                GUILayout.BeginVertical(GUILayout.Width(colInfo));
                GUILayout.Label(entry.DisplayName, _nameStyle, GUILayout.Width(colInfo - 6f));
                GUILayout.BeginHorizontal();
                string metaText = $"{entry.TileId}  |  原版 {FormatMultiplier(entry.VanillaMultiplier)}x ({FormatPercent(entry.VanillaMultiplier)})  ";
                GUILayout.Label(metaText, _metaLabelStyle, GUILayout.ExpandWidth(false));
                DrawEntryBadge(entry);
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();

                // 列 2：滑块（防止输入 >3.0 或 <0.25 时被滑块每帧静默截断）
                GUILayout.BeginVertical(GUILayout.Width(colSlider));
                GUILayout.Space(8f);
                float clampedForSlider = Mathf.Clamp(entry.DraftMultiplier, SliderMin, SliderMax);
                float sliderVal = GUILayout.HorizontalSlider(clampedForSlider, SliderMin, SliderMax, GUILayout.Width(colSlider - 10f));
                if (Mathf.Abs(sliderVal - clampedForSlider) > 0.001f)
                {
                    float snapped = (float)Math.Round(sliderVal * 20f) / 20f; // 0.05 步进
                    SetEntryDraft(entry, snapped);
                }
                GUILayout.EndVertical();

                // 列 3：-0.25 / +0.25 微调
                if (GUILayout.Button("-0.25", _buttonStyle, GUILayout.Width(colNudge)))
                {
                    SetEntryDraft(entry, ClampMultiplier((float)Math.Round(entry.DraftMultiplier - 0.25f, 3)));
                }
                if (GUILayout.Button("+0.25", _buttonStyle, GUILayout.Width(colNudge)))
                {
                    SetEntryDraft(entry, ClampMultiplier((float)Math.Round(entry.DraftMultiplier + 0.25f, 3)));
                }

                // 列 4：文本输入框
                GUI.SetNextControlName(TextFieldControlPrefix + entry.TileId);
                string newText = GUILayout.TextField(entry.TextBuffer ?? string.Empty, _textFieldStyle, GUILayout.Width(colInput));
                if (newText != entry.TextBuffer)
                {
                    entry.TextBuffer = newText;
                    _dirty = true;
                    if (TryParseMultiplier(newText, out float parsed) && parsed >= MinMultiplier && parsed <= MaxMultiplier)
                    {
                        entry.DraftMultiplier = parsed;
                        entry.HasParseError = false;
                    }
                    else
                    {
                        entry.HasParseError = true;
                    }
                }

                // 列 5：百分比效果预览
                string pctLabel = entry.HasParseError ? "无效" : FormatPercent(entry.DraftMultiplier);
                GUIStyle pctStyle = entry.HasParseError ? _badgeMissingStyle : _cellStyle;
                GUILayout.Label(pctLabel, pctStyle, GUILayout.Width(colPct));

                // 列 6：单行还原为原版
                if (GUILayout.Button("还原", _buttonStyle, GUILayout.Width(colReset)))
                {
                    SetEntryDraft(entry, entry.VanillaMultiplier);
                }

                GUILayout.EndHorizontal();
                shownCount++;
            }

            if (shownCount == 0)
            {
                GUILayout.Space(12f);
                GUILayout.Label("没有匹配的砖块条目。", _mutedStyle);
            }

            GUILayout.EndScrollView();

            // 状态反馈条
            if (!string.IsNullOrEmpty(_statusMessage) && Time.unscaledTime <= _statusExpireTime)
            {
                GUILayout.Space(4f);
                GUILayout.Label(_statusMessage, _statusIsError ? _statusErrorStyle : _statusOkStyle);
            }
            else
            {
                GUILayout.Space(4f);
            }

            // 底部操作栏
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("保存并生效", _saveButtonStyle, GUILayout.Width(115f * scale)))
            {
                ClearFocus();
                SaveDrafts();
            }
            if (GUILayout.Button("添加当前选中的砖块", _buttonStyle, GUILayout.Width(160f * scale)))
            {
                ClearFocus();
                AddSelectedTile();
            }
            if (GUILayout.Button("恢复默认", _buttonStyle, GUILayout.Width(92f * scale)))
            {
                ClearFocus();
                ResetAllToDefault();
            }
            if (GUILayout.Button("重载 JSON", _buttonStyle, GUILayout.Width(96f * scale)))
            {
                ClearFocus();
                ReloadFromDisk();
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("关闭", _buttonStyle, GUILayout.Width(72f * scale)))
            {
                CloseWindow();
            }
            // 为右下角缩放手柄预留安全间距，避免遮挡“关闭”按钮
            GUILayout.Space(ResizeHandleSize + 4f);
            GUILayout.EndHorizontal();

            // 右下角缩放拖拽手柄（在 DragWindow 之前拦截左键按下事件，互不冲突）
            Rect resizeRect = new Rect(
                _windowRect.width - ResizeHandleSize - 2f,
                _windowRect.height - ResizeHandleSize - 2f,
                ResizeHandleSize,
                ResizeHandleSize);

            Event evt = Event.current;
            bool hoverResize = evt != null && resizeRect.Contains(evt.mousePosition);
            if (_resizeGripTex != null && _resizeGripHoverTex != null)
            {
                GUI.DrawTexture(resizeRect, (_isResizing || hoverResize) ? _resizeGripHoverTex : _resizeGripTex);
            }

            if (evt != null && evt.type == EventType.MouseDown && evt.button == 0 && hoverResize)
            {
                _isResizing = true;
                _pointerCapturedByWindow = true;
                _resizeStartMouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
                _resizeStartSize = new Vector2(_windowRect.width, _windowRect.height);
                ClearFocus();
                evt.Use();
            }

            GUI.DragWindow(new Rect(0, 0, 10000, dragBarHeight));
        }

        private void DrawEntryBadge(TileDraftEntry entry)
        {
            if (entry.IsManualAdd)
            {
                GUILayout.Label("[手动添加]", _badgeManualStyle, GUILayout.ExpandWidth(false));
            }
            else if (entry.IsMissingDef)
            {
                GUILayout.Label("[未检测到建筑]", _badgeMissingStyle, GUILayout.ExpandWidth(false));
            }
            else if (entry.InConfig)
            {
                if (entry.IsModifiedFromVanilla)
                    GUILayout.Label("[已配置·已改]", _badgeModifiedStyle, GUILayout.ExpandWidth(false));
                else
                    GUILayout.Label("[已配置]", _badgeConfiguredStyle, GUILayout.ExpandWidth(false));
            }
            else if (entry.IsModifiedFromVanilla)
            {
                GUILayout.Label("[待保存]", _badgeModifiedStyle, GUILayout.ExpandWidth(false));
            }
            else
            {
                GUILayout.Label("[原版]", _badgeVanillaStyle, GUILayout.ExpandWidth(false));
            }
        }

        private void CloseWindow()
        {
            _isVisible = false;
            _pointerCapturedByWindow = false;
            _isBindingKey = false;
            _isResizing = false;
            ClearFocus();
        }

        private void ClearFocus()
        {
            _isTypingInWindow = false;
            _clearFocusPending = true;
        }

        private void SetEntryDraft(TileDraftEntry entry, float value)
        {
            float clamped = ClampMultiplier(value);
            entry.DraftMultiplier = clamped;
            entry.TextBuffer = FormatMultiplier(clamped);
            entry.HasParseError = false;
            _dirty = true;
        }
    }
}
