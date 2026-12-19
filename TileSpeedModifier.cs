using Klei.AI;
using UnityEngine;

namespace CustomizeMovespeedOnTile
{
    public class TileSpeedModifier : KMonoBehaviour, ISim200ms
    {
        private AttributeModifier _currentSpeedModifier;
        private string _lastTileType;
        private int _lastConfigVersion = -1;
        private Attributes _attributes;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            _attributes = this.GetAttributes();
            if (_attributes == null)
            {
                Debug.LogError($"[CustomizeMovespeedOnTile] 无法获取 {this.GetProperName()} 的 Attributes 组件！");
            }
        }

        public void Sim200ms(float dt)
        {
            if (_attributes == null)
            {
                _attributes = this.GetAttributes();
                if (_attributes == null) return;
            }

            // 向下偏移 0.2f，检测复制人脚下踩着的砖块格子
            Vector3 pos = this.transform.position + Vector3.down * 0.2f;
            int cell = Grid.PosToCell(pos);
            if (!Grid.IsValidCell(cell)) return;

            string tileId = GetTileInfo(cell, out float baseMultiplier);
            int configVersion = ConfigManager.ConfigVersion;

            if (tileId != _lastTileType || _lastConfigVersion != configVersion)
            {
                UpdateSpeedModifier(tileId, baseMultiplier);
                _lastTileType = tileId;
                _lastConfigVersion = configVersion;
            }
        }

        /// <summary>
        /// 优先读取 FoundationTile 层，避免被同格内的电线、管道或背景墙误拦截；
        /// 若 FoundationTile 层为空，再在其余层中查找存在于配置表里的建筑。
        /// 同时读取砖块自带的 SimCellOccupier.movementSpeedMultiplier，避免与原版移速加成重复叠加。
        /// </summary>
        private string GetTileInfo(int cell, out float baseMultiplier)
        {
            baseMultiplier = 1.0f;

            GameObject foundationObj = Grid.Objects[cell, (int)ObjectLayer.FoundationTile];
            if (foundationObj != null)
            {
                KPrefabID prefab = foundationObj.GetComponent<KPrefabID>();
                if (prefab != null)
                {
                    SimCellOccupier occupier = foundationObj.GetComponent<SimCellOccupier>();
                    if (occupier != null)
                    {
                        baseMultiplier = occupier.movementSpeedMultiplier;
                    }
                    return prefab.PrefabTag.Name;
                }
            }

            int numLayers = (int)ObjectLayer.NumLayers;
            for (int i = 0; i < numLayers; i++)
            {
                if (i == (int)ObjectLayer.FoundationTile) continue;

                GameObject obj = Grid.Objects[cell, i];
                if (obj == null) continue;

                KPrefabID prefab = obj.GetComponent<KPrefabID>();
                if (prefab != null && ConfigManager.TryGetMultiplier(prefab.PrefabTag.Name, out _))
                {
                    SimCellOccupier occupier = obj.GetComponent<SimCellOccupier>();
                    if (occupier != null)
                    {
                        baseMultiplier = occupier.movementSpeedMultiplier;
                    }
                    return prefab.PrefabTag.Name;
                }
            }

            return null;
        }

        private void UpdateSpeedModifier(string tileId, float baseMultiplier)
        {
            RemoveCurrentModifier();

            if (string.IsNullOrEmpty(tileId) || _attributes == null)
                return;

            if (!ConfigManager.TryGetMultiplier(tileId, out float targetMultiplier))
                return;

            float deltaMultiplier = targetMultiplier - baseMultiplier;
            if (Mathf.Abs(deltaMultiplier) < 0.001f)
                return;

            float athleticsDelta = deltaMultiplier * 10f;

            _currentSpeedModifier = new AttributeModifier(
                "Athletics",
                athleticsDelta,
                "Tile Speed Bonus",
                false,
                false,
                false
            );

            _attributes.Add(_currentSpeedModifier);
        }

        private void RemoveCurrentModifier()
        {
            if (_currentSpeedModifier != null && _attributes != null)
            {
                _attributes.Remove(_currentSpeedModifier);
                _currentSpeedModifier = null;
            }
        }

        protected override void OnCleanUp()
        {
            RemoveCurrentModifier();
            base.OnCleanUp();
        }
    }
}
