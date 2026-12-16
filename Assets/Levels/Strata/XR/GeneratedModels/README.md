# 地層解碼的 3D 模型

全部由 `Editor/` 的程式產生，重新執行場景選單就會更新，請不要手動修改。

| 模型 | 產生器 | 做法 |
|---|---|---|
| `StrataLayer_0～3` | `StrataTerrainBuilder` | 土色取自 `Art/StrataLayers.png`，前坡看得到該層斷面；凹坑、碎石、樹根與陶片碎屑是實際網格 |
| `StrataRope_0～3` | `StrataTerrainBuilder` | 凹坑邊緣的測量繩。四層都有，不洩漏生土層沒有文物 |
| `StrataBrick3D`、`StrataPottery3D` | `StrataArtifactBuilder` | 輪廓與顏色取自 2D 插圖，厚度與表面起伏另外建模 |
| `StrataGlassBeads3D` | `StrataArtifactBuilder` | 兩顆獨立的珠子，穿孔往內凹 |
| `StrataSherd_*_Display`、`_Piece` | `StrataSherdBuilder` | 缺了中段的陶片與補缺口的碎片，凹槽刻進網格 |

- 文物背面沒有圖可以參考，是推定外觀。
- 紋飾依期中版三張紋飾圖重畫，僅供教學示意，不代表特定出土文物。
