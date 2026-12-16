# Common/XR｜MR 共用元件

負責人：Anton927OWO。其他人只使用、不修改；需要新功能請開 issue。
架構說明見根目錄 `ARCHITECTURE.md`。

## 第一次設定（Anton927OWO 執行一次）

> 2026/11/30 已在 Unity 6000.6.5f1 跑完第 0～3 步與序章：編譯無錯誤、EditMode 127 個測試全過、三個確認場景在模擬器正常。**尚未在 Quest 3 實機測試。**
>
> 組員 pull 後請先執行 `git lfs pull`，否則圖片、字型、音效會是空的指標檔。

前置：Unity **6000.6.5f1**（Unity 6.6）已安裝 **Android Build Support**（含 OpenJDK、Android SDK & NDK）。版本號以 `ProjectSettings/ProjectVersion.txt` 為準，全組安裝完全相同的版本。

### 第 0 步：升級到 Unity 6.6（只做一次）

專案原本是 6000.3.19f1。先單獨完成升級並 commit，再開始 XR 設定，出問題時比較好分辨原因。

1. 用 Unity 6.6 打開專案，確認升級提示後等匯入完成。
2. 看 Console：只處理**錯誤**（紅色），過時 API 的黃色警告先記下來即可。
3. 跑 **Test Runner → EditMode 與 PlayMode**，確認既有 2D 關卡的測試還是通過。
4. 單獨 commit：`chore: 升級 Unity 6.6`（包含 `ProjectSettings/`、`Packages/`、被升級的資產與 `.meta`）。
5. 在群組公布確切版本號（`ProjectSettings/ProjectVersion.txt` 的 `m_EditorVersion`），請大家安裝同一版。

目前專案版本：`m_EditorVersion: 6000.6.5f1`（revision `3ff58d469c8a`）。

### 第 1～3 步：XR 設定與序章

第 0 步的 commit 完成後，依序執行下面的選單，最後跑 EditMode 測試。

1. **尋跡宜大 → MR 原型 → 1. 安裝 XR 套件**
   安裝 XR Interaction Toolkit、OpenXR、Meta OpenXR、AR Foundation、XR Plug-in Management。等編譯結束。
2. **尋跡宜大 → MR 原型 → 2. 匯入範例並設定專案**
   匯入 XR Interaction Toolkit 的 Starter Assets 與模擬器範例；設定 OpenXR（Meta Quest、Quest 手把、Passthrough、平面偵測）；URP 關閉 HDR、MSAA 4x；切到 Android。
   完成後打開 **Project Settings → XR Plug-in Management → Project Validation**，按 **Fix All**。
3. **尋跡宜大 → MR 原型 → 3. 建立 MRCore 與 MR 場景**
   產生 `Resources/TrackingNIU/MRCore.prefab`、`WorldPanel.prefab`、範本場景、元件示範場景、`Assets/Scenes/Map_XR.unity`，並在 Boot 的 GameManager 勾選 Mixed Reality。
4. **尋跡宜大 → MR 原型 → 關卡 → 序章（L_Prologue_XR）**
5. **Window → General → Test Runner → EditMode** 全部執行。
6. 把產生的檔案（含 `.meta`）commit。

### 確認方式

| 打開 | 按 Play 應該看到 |
|---|---|
| `Common/XR/Samples/XR_Components_Demo` | 面前出現木色桌面；模擬器可以抓方塊放進綠色插槽，紅色方塊會彈回 |
| `Levels/Prologue/XR/L_Prologue_XR` | 介紹面板 → 開始 → 依紅藍黃把書放進書箱 → 通關面板 → 繼續後 Console 印出測試結果 |
| `Scenes/Boot` | 自動進入 Map_XR 標題 → 開始遊戲 → 序章 → 地圖 → 還沒有 MR 版的關卡顯示「模擬通關」 |

模擬器操作：參考畫面左下角的說明（XR Interaction Toolkit 模擬器）。鍵盤 **Esc** = 選單鍵，按住 **R** = 重新擺放桌面。

### 在 Quest 3 上測試

- 頭盔開啟開發者模式，USB 連接電腦，**File → Build Profiles → Android → Run Device** 選頭盔，按 **Build And Run**。
- 想在編輯器直接用頭盔（Quest Link）：XR Plug-in Management 的 **Windows** 分頁勾選 OpenXR，並加入 Oculus Touch 手把設定。不勾的話編輯器會使用模擬器。

## 各關怎麼使用

**座標約定**：關卡內容放在 `XRLevelRoot` 底下，原點是桌面中心、`y = 0` 是桌面表面；玩家站在 **-Z** 那一側，面向 **+Z**。預設桌面範圍 1.0 × 0.6 公尺。

### 建立關卡場景

參考 `Assets/Levels/Prologue/XR/`：

```
<關卡>/XR/
├─ Runtime/   複製序章的 asmdef 改名（保留 defineConstraints、versionDefines）
├─ Editor/    場景建置腳本，使用 XRSceneBuildUtility
└─ Tests/Editor/
```

建置腳本常用的函式（`TrackingNIU.XR.Editor.XRSceneBuildUtility`）：

```csharp
if (!TryNewScene(out var scene)) return;
var root = CreateLevelRoot(new Vector2(1f, 0.6f));      // XRLevelRoot
AddTestLauncher(root.transform, LevelId.Dig);           // 單獨測試用
var mat = GetOrCreateMaterial(".../Soil.mat", Hex("#7A5A3A"));
var box = CreateBox("Soil", root.transform, pos, size, mat);
var item = MakeGrabbable(box, "artifact-01");          // 可以抓
var socket = MakeSocket(go, 0.07f, new[] { "artifact-01" }, lockOnAccept: true, singleUse: true);
SaveScene(scene, "Assets/Levels/Dig/XR/L_Dig_XR.unity"); // 存檔＋加入 Build Settings
```

### 執行時元件

```csharp
// 插槽：放對／放錯
socket.Accepted += (s, item) => Haptics.Play(item.LastHolder, HapticPreset.Correct);
socket.Rejected += (s, item) => { mistakes++; Haptics.Play(item.LastHolder, HapticPreset.Wrong); };
socket.Validator = item => rule.IsNext(item.ItemId);   // 需要自訂規則時

// 可抓物件
item.SetGrabEnabled(false);   // 介紹面板顯示時禁止抓
item.ResetToHome();           // 重試

// 刷子：在被刷的物件上實作 IBrushSurface
public void OnBrush(in BrushContact c) { /* c.Point、c.Speed、c.Depth */ }

// 面板（共用面板完成前可以先用）
var panel = WorldPanel.Create(transform, new Vector3(0f, 0.02f, 0.22f), "標題", "內文");
panel.AddButton("開始", BeginPlay);

// 選單鍵（暫停）
MRCore.MenuPressed += OnMenu;
```

結果回報照舊使用 `LevelSession.Report()`／`Exit()`／`Retry()`。

## 檔案

| 路徑 | 內容 |
|---|---|
| `Setup/Editor/` | 選單 1：安裝套件（不依賴 XR 套件，任何時候都能編譯） |
| `Runtime/` | `TrackingNIU.XR`：MRCore、TableAnchor、XRLevelRoot、XRGrabbable、XRSnapSocket、BrushTool、XRPokeTarget、Haptics、WorldPanel、MapXRController |
| `Runtime/Samples/` | 示範場景用的腳本 |
| `Editor/` | 選單 2、3 與 `XRSceneBuildUtility` |
| `Tests/Editor/` | EditMode 測試 |
| `Resources/TrackingNIU/` | 選單 3 產生的 prefab |

## 共用文物模型（`Artifacts/`）

多個關卡都會展示的文物放在 `Assets/Common/XR/Artifacts/`，關卡之間不用互相引用。模型的 +Y 是正面、+Z 是上方。

| 檔案 | 產生工具 | 使用的關卡 |
|---|---|---|
| `GoldenCarpWeave` | `Junting/XR/Editor/GoldenCarpBuilder` | 草澤擋鹿、終章 |
| `DigGoldFoil3D`、`DigAgateBead3D`、`DigPotteryFragment3D` | `Dig/XR/Editor/DigArtifactArtBuilder` | 考古小隊、終章 |
| `WoodenDiscCarved` | `Finale/XR/Editor/WoodenDiscBuilder` | 終章 |

文物背面沒有插圖可以參考，是推定外觀。
