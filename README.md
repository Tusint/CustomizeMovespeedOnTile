# CustomizeMovespeedOnTile
一款可以改变小人在砖块上面行走速度的模组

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
    "MetalTile": {
      "Name": "金属砖 (Metal Tile, 原版 +50%)",
      "Multiplier": 1.5
    },
    "PlasticTile": {
      "Name": "塑料砖 (Plastic Tile, 原版 +50%)",
      "Multiplier": 1.5
    }
  }
}
