# 草澤擋鹿 MR

Unity 版本依 `ProjectSettings/ProjectVersion.txt`。此關使用共用 MR 面板，依賴 `feature/xr-teatarossa-polish` 的共用面板程式與 prefab。

- 單關測試開啟 `L_Deer_XR.unity`，使用 XR Interaction Toolkit 模擬器進入 Play。沙盤會在開場時依本次棋盤配置生成。需要重建場景時，使用「尋跡宜大 → MR 原型 → 關卡 → 草澤擋鹿」。
- 驗收時測試移動與收回柵欄、在無效格放手、放行後鎖定柵欄、暫停、成功、逃出、超時、重試及繼續。每張棋盤的路徑提示顯示在關卡 HUD。
- Editor 由 Boot 進入時會依場景名稱載入；Quest 輸出前由主流程負責人把此場景加入 Build Settings。以 Quest 3 檢查字級、桌上距離、抓放及震動。
- 共用 3D FBX 與資產對照表在 [Art3D](../../../Art3D/README.md)。六件文物可由考古小隊與終章依檔名換入各自場景。
