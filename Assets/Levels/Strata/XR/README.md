# 地層解碼｜MR 完整框架

場景：`Assets/Levels/Strata/XR/L_Strata_XR.unity`。直接開啟後按 Play，沿用 MRCore、XRLevelRoot、TableAnchor 與 LevelTestLauncher，不需要 Boot。原有 Strata 2D 版不變；此關不引用 Dig 或序章的程式／prefab。

## 定稿與原版內容

本分支從 main 建立，Dig MR 尚未合併。本實作依已確認的定稿：三件文物歸位、生土層觀察題、三題平面紋飾配對、兩階段共用 60 秒。12/8 續作時已將 GOD.md 第 6 節的 Strata 段落同步為此定稿，未修改 Dig 或其他關卡段落，也未將 Dig 程式帶入。

- 磚瓦殘片 → 表土層；玻璃珠 → 堆積土層；印紋陶片 → 舊社文化層。生土層不放文物，放入算一次失誤。
- 三件都歸位後才出現觀察題：「生土層未發現文物，可能代表什麼？」正確解釋為缺乏明顯的人類活動痕跡；「絕對不可能有文物」為錯誤。答錯可重試，答對自動進入紋飾配對。
- 菱形紋、折線紋、平行線紋各一題，沿用原版圖片、裁切範圍及繪圖提示。題序與每題選項位置打亂。配對前顯示名稱與提示；答對後鎖定紋飾片、展示完成圖樣，約 0.9 秒後進入下一題；最後一題立即成功。
- 介紹不計時。按開始後兩階段、觀察題與正確回饋共用倒數；不重設時間，超時優先於後續輸入。放錯地層、觀察答錯、紋飾配錯各算一次失誤，沒有失誤次數致敗條件。
- 三張知識卡的 ID、標題、原文、來源與插圖引用完整保留。文字分頁以四行內文為上限；插圖引用留給正式面板。紋飾是教學示意，不視為特定出土文物的精確復刻，結算可查看原版聲明與來源。

## 開啟與操作

1. 打開 `L_Strata_XR.unity`，按 Play；點 Game 視窗取得焦點。
2. 目前共用 XR Interaction Simulator：Tab 切換裝置、[／] 選左右手；W/A/S/D 平移、Q/E 升降，H 選頭部。其他滑鼠模式依左下角模擬器提示操作。
3. T 模擬扳機，用射線按「開始解碼」；G 模擬握把，抓起文物，靠近各層前方寬容吸附區再放開。放對鎖定，放錯彈回。未放到插槽的物件也會回托盤。
4. 射線回答觀察題後，從三張平面紋飾片中抓起符合提示的一張，放到陶片展示座前的配對槽。每題重新排列選項，答對的片在換題後可再次使用。
5. 手把選單鍵／Esc 或面板「暫停」停止計時與作答。按住 R 調整桌面會自動暫停，調整後按「繼續解碼」。
6. 結算可查看文物知識、資料來源、得分明細、重試或繼續。單關測試按繼續會回報結果並停留在測試結束面板，可停止 Play 再開始。

## 規則、共用系統與替換接口

- `StrataChallengeRule` 是不依賴 Unity 的純 C# 狀態機；處理計時、兩階段判定、亂序、回饋等待、暫停、終止與重設。
- `StrataXRController` 串接現有 XRGrabbable、XRSnapSocket、Haptics。判定輸入前再次同步倒數，避免同幀超時後仍接受答案；插槽不重寫共用抓取或彈回邏輯。物件身分使用場景指定引用，不接受其他工具冒充答案。
- 控制器在完成／逾時／暫停離開時只呼叫一次 `LevelSession.Report()`。分數直接使用共用 ScoreBreakdown；每次失誤交由共用規則扣分，不自行算分。繼續呼叫 Exit，重試呼叫 Retry；保留 Session 身分與重入防護。
- 暫停保存規則階段並停住 Time.timeScale，音樂暫停、抓取與插槽停用；恢復、重試、離開或卸載時還原原時間倍率。完成的文物維持鎖定。
- 正式共用面板可讀取 Controller 的 Rule、Content、Result、CanRetry／CanContinue，訂閱 Updated／Feedback，呼叫 BeginPlay、AnswerObservation、SetPaused、Retry、Continue、AbandonAndContinue。先停用整個 StrataGrayboxUI 物件；正式面板接管選單鍵時關閉 Controller 的 listenForMenu，避免切換兩次。
- `StrataXRContent.asset` 由 Editor 透過 SerializedObject 從原版目錄複製，避開 Assembly-CSharp 不可被 asmdef 引用的限制。重建時保留已有內容資產，不覆蓋人工調整。
- 六個 `StrataModelSlot` 可指定靜態美術 prefab；替換 Placeholder，保留外層 ID、抓取及簡單碰撞體。新模型碰撞體停用；須人工核對比例、朝向與外層碰撞範圍。
- `StrataXRAudio` 沿用原版按鈕、正確、錯誤、失敗、轉階段及 BGM 引用；物件回饋具有空間音效，介紹不播 BGM、開始播放、暫停暫停、結束停止。不新增 AudioListener。

## 重新產生與 Boot 整合

停止 Play，儲存或關閉未儲存場景，再選「尋跡宜大 → MR 原型 → 關卡 → 地層解碼（L_Strata_XR）」。生成器會覆蓋本關灰盒場景配置；請將正式模型配置納入生成器後再重建。

所有關卡物件都在 XRLevelRoot 下，沒有關卡相機、玩家或 EventSystem。生成腳本使用 `addToBuild: false`，不改 Build Settings、套件或專案設定。場景、材質、網格、資料及腳本均須連同 .meta 提交。暫代模型為內建幾何，紋飾與音效沿用專案既有資產，未新增外部素材。

LevelCatalog 已提供 `L_Strata_XR` 名稱，Editor SceneLoader 可找到場景。從 Boot 進入時 LevelTestLauncher 保留 GameManager 提供的 Session；單關啟動才建立測試 Session。Anton 仍須登錄場景並從 Boot 驗證戶外抽關、返回 Map_XR 與 Quest 輸出。編輯器未登錄 Build Settings 的重試會有 SceneLoader 備援警告。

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
