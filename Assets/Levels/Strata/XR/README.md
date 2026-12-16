# 地層解碼｜MR 版

場景：`Assets/Levels/Strata/XR/L_Strata_XR.unity`。可以直接開啟場景按 Play 單關測試，正式流程由 Boot 進入。

## 玩法（12/17 改版）

1. **階梯探坑**：四層土做成階梯，由前往後是生土層、舊社文化層、堆積土層、表土層。按住側鍵拿起托盤上的文物，在對應的那一階放開，文物會滑進凹坑。離哪一層的土面最近就放進那一層，拿著時那一層的名牌與繩圈會亮起來。
2. **觀察題**：三件都放對後收起探坑，只留題目。
3. **修復陶片**：陶片缺了一段，從三塊輪廓相同的碎片中找出紋路接得起來的補上，共三塊。
4. **結算**：「解碼成功！」後逐件展示 3D 文物，最後顯示本關得分。

規則：

- 限時 90 秒（`LevelCatalog`），只在作答時倒數；看說明、展示成果與暫停都不計時。2D 版仍使用自己的 60 秒。
- 放錯土層、觀察題答錯、碎片接錯各算一次失誤。放在空中只會回到托盤，不算失誤。
- 放錯時提示往上或往下並給線索，會留到下一次放置。

## 程式

| 檔案 | 內容 |
|---|---|
| `StrataChallengeRule` | 階段、倒數、失誤；不依賴 Unity |
| `StrataXRController` | 插槽與規則的轉接、提示文字、各階段要顯示的內容 |
| `StrataXRGrayboxUI` | 面板流程；固定在探坑後上方，不跟著頭轉 |
| `ArtifactExhibit`（Common） | 過關後的文物展示，與考古小隊共用 |
| `StrataLayerZone` | 文物離哪一層土面最近就放進哪一層；拿著時點亮那一層 |

正式面板可停用 `StrataGrayboxUI`，訂閱 Controller 的 `Updated`／`Feedback`，呼叫 `BeginPlay`、`AnswerObservation`、`Next`、`SetPaused`、`Retry`、`Continue`、`AbandonAndContinue`。

## 重新產生場景與模型

停止 Play 後選「尋跡宜大 → MR 原型 → 關卡 → 地層解碼（L_Strata_XR）」。**會覆蓋整個場景**，手動調整請改 `Editor/StrataXRSceneBuilder.cs`。模型說明見 [GeneratedModels/README.md](GeneratedModels/README.md)。

展示用的短文與放錯的線索在 `Data/StrataXRContent.asset`；完整教育內容與來源仍與 2D 版一致，由測試檢查。
