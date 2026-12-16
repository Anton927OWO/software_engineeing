# 草澤擋鹿 MR

Unity 版本依 `ProjectSettings/ProjectVersion.txt`。此關使用共用 MR 面板，依賴 `feature/xr-teatarossa-polish` 的共用面板程式與 prefab。

- 玩法：鹿一直往前走，碰到石頭或柵欄就向右轉。用側鍵抓柵欄放到格子上（藍色底影標示會放在哪一格），拿著時按扳機鍵可以轉向（只影響外觀），擺好後按面板的「讓鹿出發」。倒數只在擺柵欄時進行。過關後先展示金鯉魚，再顯示得分。
- 金鯉魚（`Common/XR/Artifacts/GoldenCarpWeave`）由 `Editor/GoldenCarpBuilder.cs` 依終章的 2D 插圖產生，是銅線編成的彎月形飾物；重建場景時會一起更新。
- `Art3D` 的 FBX 靠根物件的旋轉把模型立起來，放進場景時要保留，歸零會躺平。
- 單關測試開啟 `L_Deer_XR.unity`，使用 XR Interaction Toolkit 模擬器進入 Play。沙盤會在開場時依本次棋盤配置生成。需要重建場景時，使用「尋跡宜大 → MR 原型 → 關卡 → 草澤擋鹿」。
- 驗收時測試移動與收回柵欄、在無效格放手、放行後鎖定柵欄、暫停、成功、逃出、超時、重試及繼續。每張棋盤的路徑提示顯示在關卡 HUD，文字在 `DeerXRController.MapHints`。
- Editor 由 Boot 進入時會依場景名稱載入；Quest 輸出前由主流程負責人把此場景加入 Build Settings。以 Quest 3 檢查字級、桌上距離、抓放及震動。
- 共用 3D FBX 與資產對照表在 [Art3D](../../../Art3D/README.md)。六件文物可由考古小隊與終章依檔名換入各自場景。
