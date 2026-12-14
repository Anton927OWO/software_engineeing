# 地層解碼｜MR 完整框架

場景：`Assets/Levels/Strata/XR/L_Strata_XR.unity`。Unity 6000.6.5f1，直接 Play，由 LevelTestLauncher 載入共用 MRCore；不必經 Boot。不修改原版 2D、Dig、共用程式或 Build Settings。

## 目前版本（12/11）

以期中 2D 最終規則與 GOD.md 的 MR 定稿為依據。磚瓦殘片→表土層、玻璃珠→堆積土層、印紋陶片→舊社文化層；生土層不放文物。三件歸位後回答觀察題，答對自動進入菱形紋、折線紋、平行線紋配對。題序與選項位置亂序，兩階段共用 60 秒；答對前兩題展示 0.9 秒，最後一題立即成功。超時優先；失誤不直接致敗，交共用系統扣分。

- 原版地層提示改為按「地層提示」才顯示答案對應，不停表。放錯層、放入生土層、觀察答錯、紋飾配錯及抓起後放空都算一次失誤；放空回原位。XRI 交接延後兩幀確認，同一次拿放避免重複扣分。
- 倒數使用未縮放時間；介紹與知識卡不計時，暫停停止計時及作答。失去焦點時暫停。音樂沿用 2D，介紹開始播放、暫停時暫停、結束停止。
- 使用原版三件文物圖片作立體場景中的平面替代物；地層斷面使用原版地層貼圖，紋飾保留原圖裁切。這些不是正式 3D 文物模型。
- 歸位的文物顯示「已歸層」；HUD 同時顯示各件狀態、倒數與失誤。介紹／觀察題／暫停／知識卡在眼前固定，遊玩 HUD 固定在操作區旁，不追著頭部遮擋物件。
- 成功直接顯示三頁完整知識卡，每件一頁、原圖在文字左側。不顯示資料來源按鈕或本關得分頁；原始教育內容與來源資料仍保留。分數照常 Report，最後「完成關卡」呼叫 Exit，交統一結算。

## 開啟與操作

1. 開啟場景並 Play，點 Game 視窗取得焦點；模擬器初始自動定位，無需 H／R。按住滑鼠右鍵看四周，放開恢復手把操作。
2. 用射線瞄準 UI，T 模擬扳機確認。G 模擬握把：按一下拿起文物／紋飾片，再按放下；拿著後 W/A/S/D 平移、Q/E 升降。靠近正確吸附區放下即可歸位，不必精準對角度。
3. Quest 3 使用實際手把握把鍵單按拿放、實際手部移動及扳機點 UI，不使用鍵盤；頭部自然追蹤，不執行模擬器視角程式。
4. 選單鍵／Esc 或面板暫停；失敗可再試一次。成功看完三件知識卡後完成關卡。單關退出保留測試結束提示；正式流程由 Boot 的 Session 返回地圖。

## 正式模型與面板替換

完整對照與限制見 [StrataMRParityAudit.md](StrataMRParityAudit.md)。選取下列物件的 `StrataModelSlot`，指定 Model Prefab；不替換外層遊戲物件：

| 替換位置 | 內容 | Fit Size（公尺） |
|---|---|---|
| 三件文物底下 ModelSlot | 磚瓦殘片、玻璃珠、印紋陶片 | .11 × .04 × .07 |
| 三個可抓紋飾片底下 ModelSlot | 平面紋飾外觀 | .18 × .012 × .09 |
| completedPattern_0～2 底下 ModelSlot | 完成紋樣展示 | .16 × .012 × .054 |
| LayerSectionModelSlot | 地層斷面 | .42 × .39 × .09 |
| TrayModelSlot | 托盤 | .94 × .016 × .22 |
| PotteryDisplayModelSlot | 陶片展示座 | .26 × .05 × .16 |

Auto Fit 依 Renderer 邊界等比例縮放並底部置中；Model Rotation、Offset、Scale 可調方向與比例。外層 ID、BoxCollider、GripPoint、插槽及答案關聯保持不動；模型內 Collider 禁用。碰撞大小需在外層 Inspector 核對，不保證任意尺寸模型自動符合操作手感。紋飾片與完成展示要分別指定。

正式素材放在 Chun 管理的共用 Art3D，再以唯讀引用指定至插槽。不搬動或修改對方資產；Prefab 應只有外觀、不含 Camera／玩家／XR 互動或遊戲腳本。沿用專案公尺單位、URP 材質與美術規格。知識卡圖片及文字在 Data/StrataXRContent.asset 替換；保留教育內容。

正式面板可停用整個 StrataGrayboxUI，訂閱 Controller 的 Updated／Feedback，讀取 Rule、Content、Result、CanRetry／CanContinue；呼叫 BeginPlay、AnswerObservation、SetPaused、Retry、Continue、AbandonAndContinue。接管選單鍵時關閉 Controller.listenForMenu。

## 場景更新及整合

停止 Play、儲存既有場景，選「尋跡宜大 → MR 原型 → 關卡 → 地層解碼（L_Strata_XR）」。既有場景使用升級流程，保留已指定的 Model Prefab 及其適配設定，不重建整個關卡。首次建立才產生完整灰盒；使用 addToBuild: false。重複執行不覆寫已有內容資料、原版圖片 prefab 或自訂地層貼圖。

所有關卡物件在 XRLevelRoot 下，場景沒有 Camera、AudioListener、EventSystem 或玩家。Report／Retry／Exit 均經 LevelSession。Anton 仍須處理正式場景登錄、Boot 抽關／回地圖、共用面板及 Quest 打包整合。

## 本次驗證範圍

12/11：Unity 編譯成功，Console 當前 0 Error；Editor 場景引用檢查為 6 個抓取物件、5 個吸附槽、12 個模型插槽、6 個固定抓取點、0 遺失腳本，且沒有關卡相機／AudioListener／EventSystem。原版圖片 prefab 已指定三件文物。

依使用者安排，本次未跑完整自動測試或 PlayMode，也未驗證頭盔。更新了放空失誤與新版 UI／場景的測試，但尚未執行；以下歷史通過數不代表本次結果。抓取切換、吸附、UI 可讀性、三頁長文、完整遊玩／重試、不同形狀模型的操作相容性仍須人工驗證。正式模型與正式共用面板尚未交付，不宣稱已完全相容。

## 自動驗證與待驗收

以下為 12/2 已完成的驗證紀錄；12/8 續作結果另列於下節，不將舊紀錄視為本次重新測試結果。

- Unity 6000.6.5f1 編譯成功；全專案 EditMode 154/154 通過，其中 Strata 新增 27 項純規則、場景與教育內容一致性測試。
- Strata PlayMode 10/10 通過：介紹／暫停停表及音樂、完整成功與知識／來源／得分、錯誤彈回與失誤、逾時重試、暫停離開、紋飾展示中暫停及換題重用、正式面板替換、正式 Session 限時與回呼保留、舊 Session 防護，以及 PhysX 觸發區自動吸附文物和紋飾片。
- 全專案 PlayMode 58/59 通過。唯一失敗為 `XunJiYiDa.Levels.Finale.Tests.FinaleGameplayTests.MismatchGivesSpecificComparisonCuesWithoutChangingTheWaitOrRules`，錯配提示未同時包含測試期待的比較線索；為前階段已記錄的同一項外部測試，需由 Teatarossa 確認。未修改 Finale，不宣稱全專案測試全綠。
- 在實際 Play Mode 逐一檢查介紹、兩階段 HUD、觀察題、暫停、結算、得分、三張知識卡與示意圖來源首頁的 TMP 排版，均未溢出；已檢視 Game View 擷取畫面。這不代表人工可及範圍、射線操作或抓取手感已驗收。
- 人工模擬器操作與 Quest 3 實機驗收依安排集中進行，不以自動化插槽事件測試代替人工操作。尚待驗證：抓取／放開、錯誤彈回、吸附範圍、可讀性、震動、音量、桌面移動、跨場景重試視角與效能。未製作 Quest APK，未在實機驗證。
- 正式共用面板交付後再接入，正式模型交付後替換並核對碰撞範圍。GOD.md 的 Strata 定稿段落已於 12/8 同步；根目錄文件只更新自己負責的內容。
- 全專案既有測試及 Unity 可能寫回共用字型、材質與其他關卡資產。本次完成後以執行前備份還原這些副作用；自動產生的 IDE 設定另留 Temp，不納入 Strata 交付。

開發參考為序章的 asmdef／場景生成方式、Common/XR 元件原始碼，以及專案內 Pipeline 的 scripts、capture、editor-lifecycle-and-observability 文件與 uGUI 的 UICanvas、UIBasicLayout 文件。

共用模擬器跨場景重試後 HMD 相機高度歸零的既知問題由 Anton 處理，本關不修改共用程式；暫時可停止 Play 再開始，或 H 選頭部後用 E 抬高視角。

## 12/8 續作檢查

- 確認分支為 `feature/xr-strata`。上次已完成核心規則、兩階段互動、UI／音效／知識卡、共用 Session 整合、模型／面板替換接口及測試，本次保留這些實作，沒有另建一套框架。
- 使用 Unity 6000.6.5f1 成功重建 `L_Strata_XR`；編譯確認為 `up_to_date`，全專案 EditMode 重新通過 154/154。場景資產引用及 `.meta` 檢查通過，XR 編譯條件與序章一致。
- 全專案 PlayMode 重新驗證為 58/59 通過，其中 Strata 10/10 通過。唯一失敗仍為上述 Finale 錯配提示測試；未修改 Finale。啟動期間曾有 Editor 主迴圈及 Hub IPC 逾時，恢復後測試已完整結束，不以逾時期間的狀態判定測試通過。
- 已同步 GOD.md 中自己的 Strata 定稿段落。共用程式、Build Settings、原版 2D 與其他關卡均不納入功能變更；既存的 NIU 字型與 `.vscode` 本機變更另行保留。
- 本次測試結果保存於忽略的 `Logs/StrataResume20261208/`，包含 EditMode 與 PlayMode JSON；避免依賴 Unity 啟動時可能清除的 Temp。人工模擬器、Quest 3、正式模型／共用面板與 Boot 完整流程驗收仍待後續進行。
- Console 中的 Report 前禁止 Exit 訊息來自已通過的共用負向測試。其餘回歸警告包括既有測試的加載場景名稱、Editor 備援 SceneLoader、模擬器缺少 AR 子系統／震動能力、Editor 帳號與套件連線逾時，以及 Train 缺字／Finale 字型匯入警告；未發現 Strata 缺少資產引用或文字缺字警告，亦未擅自修改相關共用設定或其他關卡。這些日誌已另存，不宣稱 Console 完全沒有警告。

## 12/14：原圖衍生3D模型與共用素材套用

三件操作文物已替換為真正的Mesh Prefab：磚瓦殘片、穿孔雙色玻璃珠、印紋陶片。原版圖片作表面紋理／色彩參考，未改原始圖片；不再以SpriteRenderer平面圖作操作文物。完整建模方式、面數及限制見 GeneratedModels/README.md。Chun的地層斷面、卡片底板使用原始Art3D引用，三張紋飾及完成紋樣都有3D底板並保留原紋飾網格、UV與材質。

兩關新增模型都不含碰撞或遊戲腳本。既有碰撞、剛體及非模型腳本序列化設定比對未變；Dig刷毛對位誤差約3e-8公尺。兩關編譯與基本PlayMode載入確認0 Error；不是完整自動測試或人工通關驗證。Quest外觀／辨識度／手感待人工確認，不宣稱單張照片可精確還原背面。

本機保持feature/xr-strata；Dig成果另存具名stash「Dig completed 3D models and Chun assets application」，切至feature/xr-dig後才可套回，避免兩關未提交成果混在一起。未Commit、Push或Merge。原有共用字型與.vscode變更保留；Art3D副本來自組員分支，組長整合時須保留原GUID與LFS依賴。
