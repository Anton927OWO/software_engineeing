# 考古小隊｜MR 規則與刷子轉接

已提供完整單關流程、共用刷子轉接、灰盒場景、局部清土視覺、計時／進度 HUD、暫停、知識卡與結算。2D 版保持不變；正式 Shared/XR 面板與美術素材交付後再替換。

## 開啟與操作

- 場景：`Assets/Levels/Dig/XR/L_Dig_XR.unity`。直接開啟並按 Play，`XRLevelRoot` 會沿用／建立 MRCore，`LevelTestLauncher` 會開始 Dig 測試 Session，不需要 Boot。
- 重新產生：停止 Play，先自行儲存或關閉未儲存的場景，再選「尋跡宜大 → MR 原型 → 關卡 → 考古小隊（L_Dig_XR）」。此選單會重建 Dig 灰盒，覆蓋該灰盒場景的手動配置。
- 使用目前 MRCore 指定的 **XR Interaction Simulator**：點 Game 視窗取得焦點；`Tab` 切換裝置、`[`／`]` 選左右手；`W/A/S/D` 平移、`Q/E` 升降。用 `H` 切換頭部操作，向下看桌面；滑鼠操作模式以模擬器提示為準。
- 選好控制器後，以 `T` 模擬扳機，射線按「開始清理」；靠近前方刷子，按住 `G` 模擬握把拿起刷子，再移動刷毛來回清土。放開握把後刷子會回原位。上述鍵位對應此專案的 XR Interaction Simulator，不是舊 XR Device Simulator；左下角操作提示為準。
- `Esc` 或面板「暫停」可停表；按住 `R` 約一秒重新擺放桌面。調整桌面後按「繼續清理」。
- 三件文物由左至右是金箔片、瑪瑙珠、幾何印紋陶片；HUD 顯示各自進度，三件各達 70% 成功。超時或損傷三次失敗；結算提供知識卡、重試與繼續。
- 重試使用 `LevelSession.Retry()`，會重新載入場景並回到介紹；規則與土層可正確重設，但目前共用模擬器的相機高度歸零問題仍需組長處理（見下方注意事項）。因場景依規定未加入 Build Settings，編輯器重試會有共用 `SceneLoader` 的預期警告；實際載入仍可完成。由組長登錄場景後才可驗證輸出版本。
- 單關測試按「繼續」會呼叫 `LevelSession.Exit()`，Console 印出結果，停留在測試結束面板；重新測試可停止 Play 後再開始。

## 規則

- `DigSoilGrid`：每區一份等面積格子，以 `row * Columns + column` 排列。土量 1 表示完整、0 表示清除；文物輪廓為獨立的 bool 遮罩。刷頭沿連續接觸線段掃過格心，按移動距離清土，每步每格只清一次；停著不動不清土。
- 輪廓內任一格覆土剩餘不超過 50% 即首次發現；覆土不超過 20% 的格子列入露出面積。每件文物獨立達到 70% 才完成，完成後清除該區剩餘覆土，並停止受損。
- `DigChallengeRule`：固定三區，共用一個倒數；`Begin()` 才開始。`Step(deltaTime, samples)` 每物理步驟只呼叫一次，樣本索引對應三區，default 或 null 表示無接觸。超時優先於同一步驟的清土／成功；成功、超時或三次損傷後狀態凍結。
- 速度使用土區平面的連續位移／步長；法向深壓、靜止、首次接觸不當成刷動。失去接觸、暫停、換工具或單步位移過大時重新起筆，不連線清除中間的土。各區危險值獨立，損傷冷卻全關共用。
- 已發現且未完成的文物輪廓被持續快刷時累積危險；首次露出保護期、冷卻期間及非危險接觸使危險衰退。先達警告門檻，至少經過一個警告步驟後才可損傷。損傷後清空危險，避免接續連扣；深壓只提醒。
- `SetPaused` 凍結倒數、保護期、冷卻、清土與危險值，並清除筆劃連續性；`Reset` 還原全部土量與規則，回到等待開始。

## 灰盒場景與面板串接

1. 所有內容放在既有 `XRLevelRoot` 底下，沿用 `TableAnchor`；不新增玩家、Camera 或 EventSystem。土區中心為 XZ 原點，transform 和父層使用單位縮放，實際尺寸由 width／depth 設定。
2. 三個土區各掛 `DigXRBrushSurface`，配簡單水平碰撞體；建議只用一個穩定的接觸面，視覺土層另外依 `Grid.GetSoil(index)` 更新。輪廓遮罩需隨文物俯視外形設定；空遮罩只提供灰盒橢圓，並非正式文物輪廓。
3. 刷子沿用 `XRGrabbable`、`BrushTool`，不用另寫抓取或接觸偵測。`DigXRController` 在共用刷子之後執行 FixedUpdate，收集每區第一個接觸樣本，避免重複清土。單位縮放不符的土區不接受接觸。
4. 把三區指定給 `DigXRController`。`DigXRFlow` 統一處理開始、暫停、重試、離開及繼續；灰盒 UI 只呈現狀態。`Updated`、`Feedback(zone, flags)` 提供畫面與提示更新，`Result` 保存不再變動的結算資料。控制器已透過共用 `Haptics` 提供完成、警告及損傷震動，深壓／快刷只在進入狀態時回饋。
5. 暫停面板呼叫 `DigXRFlow.SetPaused(bool)`；此方法同時停住規則及 `Time.timeScale`，避免 GameManager 的遊玩時間繼續增加。重試、離開、場景卸載會還原原先時間倍率。移動桌面或系統暫停時也會暫停，並清除連續筆劃，避免位移被當成清土。
6. 控制器從目前 Dig Session 讀取限時；成功、逾時、三次損傷或暫停離開後只回報一次 `LevelSession.Report()`。計分直接顯示 `LevelSession.Score`，不另算分。`DigXRFlow.Continue()` 呼叫 `LevelSession.Exit()`，`Retry()` 呼叫 `LevelSession.Retry()`；保留 Session 身分與重入防護，舊控制器不能回報到新 Session。暫停離開以未通關結果回報，再交回主流程。

## 共用面板、知識卡與模型替換

- `DigXRFlow` 為正式面板的接入點：讀取 `Rule`、`Knowledge`、`Result`，訂閱 `Updated`／`Feedback`；按鈕呼叫 `BeginPlay()`、`SetPaused(bool)`、`Retry()`、`Continue()`、`AbandonAndContinue()`。不直接操作土層、計分或自行切場景。
- 正式面板交付後停用整個 `DigGrayboxUI` 物件，避免留下執行時建立的 WorldPanel。由正式暫停面板接管選單鍵時，再於 Inspector 關閉 Flow 的 `listenForMenu`；只由一處接收選單鍵，暫停仍透過 Flow，避免重複切換或時間倍率無法還原。Shared/XR API 尚未交付，因此目前沒有加入不存在的組件引用。
- `Data/DigXRKnowledge.asset` 保存原版三件文物的 ID、名稱、完整介紹、來源與插圖引用；不改動原版目錄。灰盒文字每頁最多四行，提供翻頁、切換文物、資料來源與返回結算；插圖留待正式知識面板呈現。生成腳本只在資產不存在時複製內容，重建灰盒不覆蓋已編輯的知識卡。
- 得分明細使用共用 `ScoreBreakdown` 的通關基礎、時間獎勵、失誤扣分與總分。依既有規則，失敗沒有通關／時間獎勵；每次損傷計一次失誤，沒有額外的深壓或快刷扣分。清出三件文物仍只由共用系統處理本關一件金箔片獎勵，保留失敗也給本關文物的原有契約。
- `DigXRAudio` 沿用原版 Dig 的按鈕、清刷、文物發現、損傷、成功、失敗與背景音樂引用，不複製音檔。來回清刷才播放刷聲，暫停停刷聲並暫停音樂，結束停止音樂；不新增 AudioListener。
- 各區 `ArtifactModelSlot` 的 `DigArtifactView.ModelPrefab` 保留正式模型接口；指定靜態美術 prefab 後，在局部原點生成、停用模型碰撞體並隱藏 Placeholder。三區保留獨立土面碰撞體。換模型時須同步核對尺寸、朝向與 `artifactMask` 的俯視輪廓；目前的遮罩僅對應灰盒形狀。

## Boot 整合接口

- `LevelCatalog` 的 `Dig` 名稱為 `L_Dig_XR`，場景已可被 Editor 的 `SceneLoader` 找到；`XRLevelRoot` 讓內容沿用現有 MRCore／TableAnchor，不新增關卡相機或玩家。
- `LevelTestLauncher` 僅於沒有 Session 時建立測試 Session；從 Boot 進入時保留 GameManager 傳入的 Context、限時、回報與退出回呼。自動測試已用正式 `GameRun` 回呼驗證結果只在繼續時入帳、文物只收集一次，並驗證場景名稱與載入器接口。
- 未修改 Boot、LevelCatalog 或 Build Settings。場景生成維持 `addToBuild: false`；Anton 仍須登錄 `L_Dig_XR` 並從 Boot 驗證抽關、返回 Map_XR 及 Quest 輸出。接口測試通過不代表已完成 Boot／頭盔全流程驗收。

## 測試與範圍

Unity Test Runner → EditMode，篩選 `XunJiYiDa.Levels.Dig.XR.Tests`。Runtime 與測試 asmdef 沿用序章的 XR 套件編譯條件；尚未交付的 Shared/XR 面板不作為此階段編譯依賴。

`DigBrushSettings` 提供可驗證的調整值，控制器 Inspector 可設定；目前門檻是灰盒起點，需在 Quest 3 調整刷動速度、保護期、深壓提醒與清土效率。`BrushTool.Depth` 是幾何插入估計，不是真實施力，不參與損傷計算。

灰盒使用 Unity 內建幾何、關卡內自建材質與土層網格，不使用外部素材。場景、材質與網格均由 `Editor/DigXRSceneBuilder.cs` 產生並附帶 `.meta`；建置明確使用 `addToBuild: false`，不變更共用 Build Settings、套件、共用元件與其他關卡。

## 本階段驗證紀錄

- Unity 6000.6.5f1 編譯成功；全專案 EditMode 166/166 通過。Dig 包含原有 27 項規則／轉接測試，以及場景、網格、知識卡、共用計分、主流程回呼與 Session 防護等測試。
- Dig PlayMode 6/6 通過：介紹與暫停停表／刷子／音樂、成功與完整知識分頁／得分／繼續、三次損傷失敗與重新載入、逾時失敗、暫停離開、停用灰盒 UI 後仍可由 Flow 完成流程。這些測試透過按鈕事件與規則驅動，不代表人工控制器操作已驗收。
- 全專案 PlayMode 54/55 通過，Dig 6/6 通過。唯一失敗為 Finale 的 `MismatchGivesSpecificComparisonCuesWithoutChangingTheWaitOrRules`，期待提示包含「魚形輪廓／罐身」，實際為「兩張都是知識卡」提示；獨立重跑 1/1 仍失敗。Finale 程式、場景及測試保持原樣，需由 Teatarossa 確認；不能宣稱全專案測試全綠。
- 前階段已在獨立 Dig 場景以暫時 XRI interactor 持握刷子，透過實際 BrushTool 物理接觸驗證局部清刷、三件成功、快刷三次損傷失敗；本階段將可重跑的流程驗證加入正式 PlayMode 測試組件。
- 已在 Unity 執行時逐一檢查介紹、HUD、暫停、結算、得分與三件文物知識首頁的 TMP 排版，文字均未溢出；知識卡執行畫面已擷取檢視。
- 人工模擬器操作依安排延後，需確認射線按鈕、抓取、可及範圍、文字閱讀與刷動手感；未在 Quest 3 實機驗證震動、深壓門檻、音量與效能。兩關完成後集中測試。

### 編輯器驗證注意事項

- 全專案負向測試會故意輸出 `LevelSession.Exit` 在 Report 前被拒絕的 Error，屬於測試預期日誌。重試因場景未登錄 Build Settings 產生的 SceneLoader 警告也屬既有 Editor 備援路徑，不能據此視為輸出版本已可載入。
- 測試可能更新 Timeline 場景、Train 字型及共用 TMP 字形快取。本次執行前保存原始位元組，完成後只還原本次測試造成的共用檔案副作用，保留執行前既有的本機內容。
- 已重現共用模擬器的重試視角問題：`LevelSession.Retry()` 後 Dig 狀態為 Ready、60 秒、三區 0%、損傷 0，且根物件仍對齊桌面，但 MRCore 相機高度由約 1.36 公尺變成 0。未修改 Anton 負責的 MRCore／模擬器；需協調修正跨場景 HMD 姿態保留。暫時可停止 Play 後重新開始，或用模擬器 `H` 選頭部、`E` 升高視角，再調整桌面。
