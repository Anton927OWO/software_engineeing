# 尋跡宜大共用 3D 素材

`Artifacts/` 依 `ArtifactId` 命名，模型的原點在底面中心，單位為公尺。這些模型是以 Blender 為遊戲製作的原創低面數展品示意。模型用 URP Lit 純色材質，來源見 [素材來源與授權.csv](素材來源與授權.csv)。

| ArtifactId／FBX 檔名 | 文物 |
| --- | --- |
| GoldenCarp | 金鯉魚 |
| GoldFoil | 金箔片 |
| PotteryJar | 幾何印紋陶罐 |
| WoodenSpade | 木鏟 |
| WoodenDisc | 木質圓形雕板 |
| AgateBead | 瑪瑙珠 |

考古小隊和終章可在自己的場景加入對應的 FBX 模型。互動碰撞體請加在場景或 prefab，使用 Box／Capsule Collider。道具在 `Props/`，其中 `Props/Resources/Art3D/` 的鹿和柵欄由草澤擋鹿在執行時載入。

FBX 由 Git LFS 管理，取得分支後請確認模型檔案已下載。
