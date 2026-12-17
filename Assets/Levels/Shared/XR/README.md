# MR 關卡共用面板

把 `Prefabs/XRLevelUI.prefab` 拖到場景的 `XRLevelRoot` 下。Prefab 的 **Panel Position** 是面板下緣相對桌面的公尺座標。四個畫面共用 `TrackingNIU.XR.WorldPanel`，可用手把射線及扳機操作。

## API

| 呼叫 | 畫面與行為 |
|---|---|
| `ShowIntro(context, onStart, instructions)` | 關卡名稱、地點、操作說明及開始按鈕。 |
| `ShowHud(context, time, mistakes, progress, message, onPause, nextLabel, onNext)` | 倒數、失誤、關卡進度和提示。傳入 `nextLabel` 會多一個「下一步」按鈕。不限時關卡省略倒數。可持續呼叫更新文字。 |
| `ShowPause(onResume, onRetry, onExit)` | 繼續遊戲、重試、離開關卡。 |
| `ShowResult(result, score, onContinue, onRetry, knowledge)` | 成功或失敗、配對數（終章）、本關總分與知識卡。 |
| `ShowPage(header, message, position, buttons)` | 自訂內容與按鈕的頁面，例如過關後的文物展示。 |
| `Hide()` | 隱藏面板並停用既有按鈕回呼。 |

### 共用關卡流程

新關卡可繼承 `XRLevelController` 並綁定 prefab。實作關卡 ID、說明、進度、提示、知識卡以及 `Prepare` 和 `SetPlayControls`。在 `Advance` 推進關卡專屬動畫和規則。只有進入遊玩後才計時，手把選單鍵和 HUD 的暫停按鈕共用同一流程。用 `IsPlaying` 擋住非遊玩中的互動，用 `RecordMistake()` 和 `CompleteLevel()` 記錄結果；有部分配對時覆寫 `MatchedPairs`。要讓玩家看完解說再繼續時，覆寫 `NextLabel` 與 `OnNext`，並用 `IsClockRunning` 停住倒數。關卡目標達成、只剩看說明時讓 `IsFinished` 傳回 true，HUD 就不再顯示暫停。過關後要展示獎勵文物時，用 `ArtifactExhibitBuilder` 建立展示台、連到控制器的 `exhibit`，並覆寫 `RewardText`。過關順序一律是先看文物，再看分數，得分頁可以按「再看文物」回去；沒過關時則是「再玩一次」。

背景音樂用場景裡的 `SceneMusic` 指定，從介紹開始播，暫停時一起停，沒過關時淡出。

共用控制器會呼叫團隊的 `LevelSession.Report`，並在按繼續時呼叫 `Exit`。重試使用 `LevelSession.Retry` 重新載入關卡。暫停時選擇離開會以未通關回報本次進度。需自行管理流程的關卡也可只呼叫面板 API。

### 單關與整合

用 Unity Hub 的專案指定版本開啟任一場景並按 Play。場景根物件會建立 MRCore；`LevelTestLauncher` 會提供單關測試資料。

- `Assets/Levels/Timeline/XR/L_Timeline_XR.unity`
- `Assets/Levels/Finale/XR/L_Finale_XR.unity`
- `Assets/Levels/Train/XR/L_Train_XR.unity`

共用面板及各關可以從「尋跡宜大 → MR 原型 → 關卡」重新產生。關卡建置選單會覆蓋對應場景，請先儲存手動調整。整合正式輸出時，由主流程負責人把三個場景加入 Build Settings。Unity Editor 可依名稱直接找到場景。

### 桌面美術與素材來源

- 整體採用小型博物館展櫃風格，使用煙燻胡桃木、深藍織物與霧面黃銅，維持桌面文字對比。
- `Shared/XR/Art/SmokedWalnut.png`、`MidnightBookcloth.png` 使用 OpenAI ImageGen 為本專案生成。提示分別為俯拍平面掃描的煙燻胡桃木，以及均勻照明的深藍灰細織博物館布料。
- `Timeline/XR/Art/SchoolHistoryVignettes.png` 使用 OpenAI ImageGen 生成，提示為五個年代的臺灣農林、職業教育與大學校園情境，製成 3 × 2 圖集。圖集屬於 AI 示意圖。校史資料沿用既有 `TimelineHistory` 及其來源。
- 終章沿用既有文物圖卡，展臺使用 `Assets/Art3D/Artifacts/` 的六件共用 FBX。知識列車的車頭使用 `Assets/Art3D/Props/Locomotive.fbx`，車廂仍由 Unity 網格建置器製作。共用模型的來源與授權記載於 `Assets/Art3D/素材來源與授權.csv`。
