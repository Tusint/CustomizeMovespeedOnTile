# CustomizeMovespeedOnTile
一款可以改变小人在砖块上面行走速度的模组

**兼容工业革命这个模组，和那个🧊🧊🧊DLC**

---

*the preview of config.json*

```json
{
  "Description": "砖块移动速度倍率配置（1.0 = 0%，1.25 = +25%，1.5 = +50%，0.75 = -25%；直接修改 Multiplier 即可）",
  "Tiles": {
    "Tile": {
      "Name": "砖块 (Tile, 原版 +25%)",
      "Multiplier": 1.25
    },
    "MeshTile": {
      "Name": "网格砖 (Mesh Tile, 原版 0%)",
      "Multiplier": 1.0
    },
    "CarpetTile": {
      "Name": "地毯砖 (Carpeted Tile, 原版 -25%)",
      "Multiplier": 0.75
    },
    "GasPermeableMembrane": {
      "Name": "透气砖 (Airflow Tile, 原版 0%)",
      "Multiplier": 1.0
    },
    "InsulationTile": {
      "Name": "隔热砖 (Insulated Tile, 原版 0%)",
      "Multiplier": 1.0
    },
    "MetalTile": {
      "Name": "金属砖 (Metal Tile, 原版 +50%)",
      "Multiplier": 1.5
    },
    "GlassTile": {
      "Name": "窗户砖 (Window Tile, 原版 0%)",
      "Multiplier": 1.0
    },
    "BunkerTile": {
      "Name": "地堡砖 (Bunker Tile, 原版 0%)",
      "Multiplier": 1.0
    },
    "StorageTile": {
      "Name": "存储砖 (Storage Tile, 原版 0%)",
      "Multiplier": 1.0
    },
    "PlasticTile": {
      "Name": "塑料砖 (Plastic Tile, 原版 +50%)",
      "Multiplier": 1.5
    },
    "WoodTile": {
      "Name": "木砖 (Wood Tile, 寒霜行星包 DLC, 原版 +25%)",
      "Multiplier": 1.25
    },
    "FarmTile": {
      "Name": "土培砖 (Farm Tile, 原版 0%)",
      "Multiplier": 1.0
    },
    "HydroponicFarm": {
      "Name": "液培砖 (Hydroponic Farm, 原版 0%)",
      "Multiplier": 1.0
    },
    "MouldingTile": {
      "Name": "镶边砖 (Moulding Tile, Ronivan 工业革命 Mod)",
      "Multiplier": 1.0
    },
    "InsulationCompositionTile": {
      "Name": "复合隔热砖 (Insulation Composition Tile, Ronivan 工业革命 Mod)",
      "Multiplier": 1.0
    }
  }
}


