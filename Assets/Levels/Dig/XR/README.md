# 考古小隊｜MR 規則與刷子轉接

依2026/12/9負責人最新指示，撤回三區淺盤，改為期中版的**單一連續土層、六個安全位置隨機選三處**。原版2D不變。完整對照及驗收見 [DigMRParityAudit.md](DigMRParityAudit.md)。

目前操作以本節及文末「不需快刷鍵、固定側邊HUD」為準；開發紀錄中的「1＋方向鍵」與跟隨HUD已撤回。頭盔始終只依實際刷動速度判定損傷，不需額外按鈕。

## 開啟與操作

- 場景：`Assets/Levels/Dig/XR/L_Dig_XR.unity`，直接Play；沿用XRLevelRoot、MRCore、TableAnchor、LevelTestLauncher，不需Boot。
- 點Game視窗取得焦點，介紹自動在眼前；以T射線按「開始清理」，按住滑鼠右鍵往下看，放開後回到手把，不需H／R。靠近刷柄或以射線對準，G按一下拿起、再按一下放下；遠抓採Near附著，會拿到手上。持刷以W/A/S/D平移、Q降／E升，WASD速度0.25m/s；滑鼠直接控制土面平移，快慢依實際刷頭速度判定，不需按1或其他快刷鍵。Tab切換裝置、[／]選左右手，實際鍵位以模擬器提示為準。
- 用**刷毛底部**在土面來回刷。Editor持握時由DigXRSimulatorBrushMode暫停Point-and-click滑鼠自動瞄準，以W/A/S/D平移、Q/E調高度；持刷時滑鼠用於土面平移，移得越快刷頭越快；按住右鍵則只轉頭，不清刷。放開或暫停時還原原模式以操作面板；不修改共用Prefab或Quest追蹤。三件文物每次重載隨機排列，各達70%成功；60秒到或損傷三次失敗。空白土也可刷，停止、懸空、放開及越界不清土。
- Esc暫停；按住R重擺桌面，調整後繼續並重新抓刷子。重試走LevelSession.Retry，繼續走Exit。單關退出後停留測試結束面板。
- 共用模擬器重試後HMD高度歸零仍待Anton處理；暫時停止Play再開始，或以頭部模式升高視角。不從Dig修改共用程式。
- 選單「尋跡宜大 → MR 原型 → 關卡 → 考古小隊（L_Dig_XR）」：不存在時生成、舊三區首次遷移；已含DigContinuousLayout時只開啟，**不覆蓋素材與Inspector設定**。有未儲存場景時拒絕執行。維持addToBuild: false。

## 土層與判定

- 一個ContinuousSoil、一個穩定BoxCollider trigger、一張128×74土網格。0.9×0.51923m對應原1300×750 UI單位，每格約7mm。三件共用土量陣列，各有輪廓及面積權重；每物理步只清一次，不乘三。
- DigContinuousLayout沿用六個安全位置(−420/0/420, ±220)，洗牌選三處，再加X±35、Y±30偏移，按0.9/1300換成公尺。文物160×160 UI單位約11.08cm。seed=0每次抽籤，非零可重現。
- 原插圖非透明像素按面積權重聚合至格子；覆土≤20%的面積各達70%完成。首次發現保留原1024×576土圖不同有效採樣至少12個，不把12個粗格當12像素。格狀視覺仍有約7mm空間量化，並非原透明土圖逐像素渲染。
- 連續掃線清土：正常每秒8；進入快刷且瞬間達高門檻時，未完成文物輪廓內效率30%，其他土正常。每步每格一次，不按行進距離增強清土。
- 0.25秒平均窗；950／700／450 UI單位/s等比轉成0.658／0.485／0.312m/s。首次露出保護0.3秒、危險衰退0.5/s、0.08警告、0.2損傷、冷卻1秒、完成免傷。深壓只提醒。
- 本次依回歸原版的指示取消舊MR自動清空：70%後保留未刷到的覆土，仍可刷該處及周圍，不再傷及已完成文物。
- 刷毛底部相對土盤高度−15至52mm有效；不隨土格下降收緊。超高、中心越界、失聯、換工具、暫停或瞬移會中斷筆劃；首次接觸與靜止不清土。當地土高只供視覺與深壓估計。
- 土盤及父層維持單位縮放，以盤內XZ判定；不以手把原點、模型Bounds或ClosestPoint代替Tip。

## 診斷

Play中查看DigController的DigBrushDiagnostics：localTip、reason、持握步數與「範圍內卻無BrushTool回呼」次數。元件選單「輸出刷土診斷快照」列出世界／局部位置及接觸計數；DigXRBrushSurface的「顯示刷土接觸診斷」另列高度／範圍拒絕、掃線拒絕與變更格次。不逐幀洗Console，不參與規則。

遷移前舊三區27個實際輸入採樣點全都收到接觸並清土，未重現人工所述整個左側／上半部失效，因此不宣稱已證實其單一根因。若再出現，保持當下握姿輸出快照，區分Tip實際高度／越界、失去抓取、候選回呼缺失與規則不連續，不能只看刷柄位置推測。已另量測遠抓40cm偏移及Point-and-click自動旋轉造成的工具落點偏差，分別以刷子Near／GripPoint與Editor持握模式轉接處理；仍需人工核對原症狀。

## 正式素材替換

沿用ARCHITECTURE規格：Chun管理Assets/Art3D/Artifacts、Props、Environment及來源授權表；FBX／GLB或包裝Prefab、1unit=1m、底部中心、單件≤5k三角面、URP材質1–2張、貼圖≤1024、簡單碰撞體、不使用MeshCollider，模型／貼圖／音檔走Git LFS。套件清單未列GLB導入器，優先交付可直接匯入的FBX或Unity Prefab；若要用GLB，需由Anton確認匯入方式，本次不安裝套件。本分支未提供Art3D，**未取得正式素材，不能宣稱已完成正式素材相容性驗收**。

| 物件 | 外觀替換位置 | 保留的判定／設定 |
|---|---|---|
| 金箔／瑪瑙／陶片 | ContinuousSoil/ArtifactModelSlot_0..2 的DigModelSlot.modelPrefab | DigContinuousLayout.sizes、heights、rotations、outlineMasks及各自進度 |
| 刷子 | DigBrush/BrushModelSlot 的DigModelSlot.modelPrefab | 外層抓取Collider、XRI、BrushTool、獨立Tip及抓取點 |
| 土盤 | TrayModelSlot 的DigModelSlot.modelPrefab | ContinuousSoil原點、寬深、trigger與土網格 |
| 桌面裝飾 | TableDecorationModelSlot 的DigModelSlot.modelPrefab | TableAnchor定位；共用虛擬桌由Anton管理 |
| 土材質／貼圖 | GridSoilMesh的MeshRenderer材質（網格具UV） | 不替換執行時土網格與判定 |
| 模型材質 | 指定Prefab的Renderer | 邏輯不依賴材質名稱；紅閃／持握色使用PropertyBlock |
| 知識圖片 | Data/DigXRKnowledge.asset 各卡illustration | 原教育原文與來源；輪廓另設，避免換圖片意外改規則 |
| 正式面板 | DigXRFlow事件／方法 | 停用整個DigGrayboxUI；面板接管選單時關閉listenForMenu |

停止Play後指定純靜態美術Prefab。灰盒以原版插圖平放呈現正確輪廓，避免方塊在遮罩外先露出；正式模型指定後隱藏該插圖。autoFit量測所有子Renderer並適配fitSize，可處理不同原點、尺寸與巢狀階層；modelRotation、modelOffset、modelScale修正朝向與造型。模型Collider停用、Rigidbody設kinematic且不偵測碰撞，判定留在外層；不要提供帶相機、燈、AudioListener或遊戲腳本的Prefab。不要求模型匯入開Read/Write。

文物占地由Layout.sizes設定，高度由heights設定（須≤4cm埋入淺盤），旋轉由rotations設定；土格覆蓋高度同步適配，避免較高模型過早露出。正式外形不同時，提供正上方投影、透明背景、可讀取且不打包的Alpha Texture2D至outlineMasks，整張圖對應物件占地；未指定時沿用期中插圖非透明輪廓。這是Inspector資料設定，無需改C#或重建關卡；模型與遮罩需由素材提供者對照，本版沒有自動猜測未知模型精確輪廓的保證。超出安全土盤時明確拒絕，請調整占地，不默默裁切。

刷子以插槽偏移／旋轉使刷毛底部對齊獨立Tip，核對BrushTool.Radius（預設15/1024×0.9=13.18mm，灰盒刷毛寬26.4mm）；可於Inspector調整Tip及XRI的獨立GripPoint抓取點，不移動土盤來補償。土盤／桌面以模型插槽適配，不把判定物件掛到美術模型底下。正式土盤須是開口淺盤，盤底上緣應在桌面18mm以下、盤緣不侵入0.9×0.51923m清刷矩形；桌面裝飾上緣不高於桌面原點。可用modelOffset修正，避免實心替代幾何遮住文物；替代Prefab自動測試驗證互動獨立性，不代表任意形狀都具備正確盤底／刷毛造型。儲存後重跑生成器保留既有模型、材質、遮罩及偏移。

## 流程與整合

DigXRFlow提供Rule、Knowledge、Result、Updated、Feedback；面板呼叫BeginPlay、SetPaused、Retry、Continue、AbandonAndContinue。保留60秒、3損傷失敗、暫停凍結與重新起筆、重試完整重載。終局只Report一次，共用ScoreBreakdown計分；繼續才Exit，重試才Retry。

知識卡保留原圖片、完整介紹與來源，四行分頁。沿用原版七個音檔引用、發現音、紅閃、持握變色與Haptics。Shared/XR尚未交付，以WorldPanel暫代；正式面板透過Flow替換。Boot場景登錄、全流程與模擬器重試視角由Anton整合；不以單關測試代替頭盔交付。

## 測試與驗收

本輪最終數字、完整差異與task核對見 [DigMRParityAudit.md](DigMRParityAudit.md)。忽略的Logs/DigContinuousMigration20261209保存開工快照、原版Inspector量測與測試輸出，不提交。

輸入測試使用Input System虛擬鍵盤G／A／D與實際XRInteractionSimulator裝置追蹤事件，經XRI抓取、工具移動、共用BrushTool及trigger清土，不直接餵規則資料。InputSettings僅使用記憶體副本，暫停Unity內原鍵鼠／Gamepad以免背景操作干擾，結束完整還原；不修改專案或Windows設定。原生方向鍵測試固定記憶體中的Time.captureDeltaTime為物理步長，避免全套測試匯入卡頓把按鍵位移變成瞬移；結束還原，不改遊戲參數。另有規則注入的流程測試，兩者分開認定。

人工模擬器不同握姿／遠抓、Game焦點、整盤可及範圍、正式素材、Quest震動／真實手速／72fps、Boot完整旅程仍待驗收。全專案既有Finale提示測試失敗另列，不修改其他組員內容或降低其判準。

## 12/10交人工驗證

依最新指示不再追加操作自動測試。最後Unity編譯與L_Dig_XR獨立啟動無新ERROR，Console當下Errors=0；停在Ready／60秒，模擬器正常，已停止Play供人工接手。最新EditMode為181/181（Dig 54/54）。

Dig PlayMode曾18/18通過，全盤9472格均有清土；最近全套重跑仍有Dig快刷測試及Finale測試失敗，未宣稱全綠。詳細數字、當次失敗及未重跑項目見DigMRParityAudit.md。接下來請人工確認固定高度往返、快刷致損、左右上下四角、暫停重試及正式素材；未在Quest 3實機驗證。

12/10人工續測修正：拿起刷子會自動選取實際持握的單一手把，退出FPS整組移動；Q只降低該手，E升高，WASD平移，放開還原原操控模式。這可避免調高度時連視角一起移動。HUD同步列出升降鍵。未重新執行操作自動測試，請人工驗證。

12/10進場視角：Editor無頭盔模擬時，Dig會在追蹤初始化後自動將虛擬桌面置於前方，並透過模擬器公開旋轉輸入低頭看向桌心，不需另外按H／R。只在進場執行一次，完成後還原原輸入來源與控制模式；不鎖定後續視角，不介入Quest頭部追蹤或真實桌面。未修改共用元件、刷土規則或場景。Unity編譯通過，短暫Play Mode量測視線對桌心誤差0.25°、輸入已還原，Console Errors=0；未追加操作測試，操作手感由人工驗證。

12/10操作續修：依負責人指定，握把鍵改為按一下拿起、再按一下放下（模擬器G同理），不必持續按住。只在持握Dig刷子時借用該手的XRI Toggle選取模式，放下、暫停、結束或卸載時還原，不修改共用手把Prefab。WASD平移、Q／E升降照舊。操作說明補上「文物已露出、未完成時，在同一件上持續快刷才累積損傷」，Editor HUD顯示平均速度。保留2D場景950／700／450速度門檻的公尺轉換、警告0.08秒、致損0.2秒、保護0.3秒與冷卻1秒，不調低門檻。

「再試一次」已量測確有重載，但套件sceneLoaded會將模擬器相機的追蹤空間位置歸零，使視角落到桌下。Dig現在只在Editor模擬重試前暫存頭部世界位置，重載初始化後補回同一MRCore的追蹤空間位移；雙手同步，不修改共用程式、資產或Quest追蹤。文物插圖紅閃改用SpriteRenderer頂點色，與2D一致為RGB(255,90,90)、0.3秒實際時間，結束恢復原色。

本次僅執行三個針對性PlayMode檢查：單按握把保持／二次按放下、WASD先警告再三次損傷、連續重試兩次且保留高度與清空進度，最終各1/1通過。另於Play Mode直接觸發呈現事件確認插圖紅色及恢復，這項不代表完整損傷輸入驗證；實際輸入致損由前述WASD檢查驗證。未重跑全專案套件，人工操作感及Quest仍由負責人驗收。

## 土盤底部與刷頭防穿透（12/10）

ContinuousSoil下的TrayBottomPhysics為非Trigger底板，頂面對齊灰盒土盤底板（關卡根座標Y=0.018m）；DigBrush/Tip/BrushHeadPhysics為獨立非Trigger刷頭盒，與刷毛視覺範圍對齊。兩者不放在美術替換插槽內。正式刷子形狀不同時，以Inspector調整Tip與BrushHeadPhysics的Center／Size；正式土盤不同時調整TrayBottomPhysics的Center／Size，不需要修改規則程式。

DigBrushFloorConstraint排在XRI原本的XRGeneralGrabTransformer之後，使用刷頭盒八角判斷傾斜後最低點，只在刷頭水平範圍與底板重疊且低於底板時向上修正抓取目標，預留1mm間隙。阻擋固定盤底而非正在降低的土面，不修改手把／視角、水平移動、有效清刷高度、懸空／靜止／放開／越界限制、深壓提醒與2D規則。不依賴運動學剛體被物理引擎推回，也不在LateUpdate覆寫XRI追蹤。

原場景生成選單再次執行會只替尚無防穿透元件的Dig場景補上以上物件與Transformer設定；已存在時保留Inspector設定與正式素材，仍為addToBuild:false。此輪Unity編譯通過、場景補建完成、Console Errors=0；依負責人要求未執行操作自動測試，尚待人工確認盤底按壓、斜拿、盤邊進出、連續刷土及暫停／重試，未在Quest實機驗證。

12/10開始前後續修：模擬器置中完成後直接選取手把，不再恢復FPS＋右手，避免拿到刷子前的方向鍵連頭部一起移動。開始清理時結束尚在進行的Editor進場置中，只保留目前視角與桌面，不重擺桌；不鎖定Quest頭部追蹤。遊戲內介紹及HUD統一使用頭盔手把文字，移除Esc／WASD／Q／E及速度診斷；模擬器鍵位只保留在開發文件。負責人人工確認目前刷頭停在盤底、手把抬回後重新對齊的手感可保留，此輪未修改盤底限制。這是虛擬工具姿態限制，無法阻擋實體手把的實際移動。

本次編譯通過；短暫Play量測開始清理前後Head／Table位置差與角度差均為0，操控目標前後均RightDevice。首次啟動曾出現XRI Affordance HandleTween與停止時TrackedDeviceGraphicRaycaster例外，已停止並重新進入Play，重新啟動後未重現；原因未確定，未改共用程式或設定。人工長時間操作及Quest仍待驗證。

12/10初始引導與自由視角續修：進場定位改為等待模擬頭部位置穩定0.25秒（最長等3秒），再執行一次桌面與視線對準，不需先按R。開始按鈕不再強制切回手把；已選HMD時保留自由視角，只移除會同時移動頭與手的FPS組合。初始化完成後還原套件原本旋轉輸入，不持續鎖定視角；初始化旋轉期間收到頭部切換或滑鼠轉向會提早交還控制。頭盔追蹤、盤底、抓取及2D規則未修改。

模擬器自由視角：Game視窗取得焦點後，H切頭部、按住滑鼠右鍵拖曳轉向，再按H返回先前手把；R不是自由視角開關（套件將R用於裝置Reset，共用核心長按R則重擺桌）。遊戲內說明仍維持頭盔操作，不顯示鍵盤鍵位。短暫Play以Input System虛擬鍵盤送H確認RightDevice→HMD→按開始仍HMD→H返回RightDevice；開始前後Head位置／轉角與Table位移均0，未按R時視線與土盤中心夾角0.25°。編譯通過，人工滑鼠轉向、長時間操作及Quest仍待確認。

## 目前模擬器操作：免H切換（12/10，取代前述H操作流程）

進入Play後自動面向土盤，不需R。按住滑鼠右鍵並拖曳可直接看四周；放開右鍵自動回到手把，不需H。右鍵看四周期間只旋轉、不平移視角，WASD／Q／E暫停位移，放開右鍵後恢復控制手把；不修改或持續覆寫攝影機Transform。G按一下抓起已對準的刷子、再按一下放下，拿到刷子後以WASD刷土、Q降／E升。遊戲內介紹仍使用頭盔手把文字。

只在Dig且Editor模擬時借用套件公開輸入接口，放開右鍵／放下刷子／卸載關卡時還原原輸入來源與模式；Quest直接轉頭，不啟用本轉接。短暫Play透過Input System虛擬滑鼠右鍵及移動、同時按D檢查：未送H即轉視角25°、頭部位移0，放開右鍵回RightDevice、位移輸入來源已還原。編譯通過；未重跑全套操作測試，持刷連續操作及Quest仍待人工驗收。刷土、損傷、紅閃、計分與盤底規則未修改。

## 目前呈現：等高考古探坑與期中圖片（12/10）

依負責人選定的方向，保留原本伸手可及高度，以本關土質地表剖面、四角測量樁與細標線取代木桌土盤觀感。TrayModelSlot改用ExcavationPlaceholder；TableDecorationModelSlot加入ExcavationGroundPlaceholder覆蓋共用木桌外觀，未修改或停用Common的VirtualTable、TableAnchor或其碰撞。新增裝飾均無碰撞、不參與清土，不移動ContinuousSoil、文物、刷子原位、GripPoint、Tip及盤底限制。GOD第6節只更新Dig呈現描述，玩法與操作高度不變。

沿用原版Assets/Levels/Dig/Art/的Soil.png作為現有土層網格與地表材質；三件文物Gold.png／Agate.png／Pottery.png及知識卡持續使用原圖。新增Prefabs/Original2DBrush.prefab引用ArchaeologyBrush.png，以平面Sprite暫代刷子，沒有製作正式3D美術，也不更動原始圖片、匯入設定或2D場景。Original2DBrush內ArtFit可調整圖片角度／大小／位置；碰撞及刷頭接觸點獨立於圖片。插圖為平面暫代，不代表正式3D模型已交付或實機手感已驗收。

正式刷子交付時，替換BrushModelSlot的Model Prefab，重新啟用Auto Fit並依Inspector調整Model Offset／Rotation；TrayModelSlot與TableDecorationModelSlot同樣可替換。生成器只升級已知灰盒及空插槽，不覆寫既有非空Model Prefab、未知自訂Placeholder或已生成Original2DBrush的設定。土壤若已指定自訂Base Map則保留。

UI底邊由桌面上20cm降到3.5cm、移至探坑後緣Z=31cm，傾斜60°、使用共用面板原比例的60%；只調整Dig建立的面板實例，不修改共用Prefab。位置、角度、比例均可由DigXRGrayboxUI Inspector調整。預設模擬視角量測介紹／HUD面板上緣為畫面高度91.4%，結算／知識卡為95.2%，下緣約71.5%，四角均在畫面內；知識卡完整內容與來源分頁保留。原30°方案在結算時上緣超出畫面，已修正為60°，不以只看介紹頁代替檢查。

本次執行編譯與短暫Play的資產引用／面板範圍檢查，未重跑完整EditMode或操作PlayMode套件。尚待人工確認文字可讀性、按鈕射線點擊、平面刷子握姿與刷土、探坑外觀及Quest實機表現。

## 12/10前一輪人工續修：眼前UI、正常刷速與整支刷子防穿底（輸入與HUD以下節為準）

本節取代前述低面板及WASD快刷操作描述。介紹在眼前，開始後自行低頭，不需H／R；HUD在視線與探坑之間隨俯角部分調整，暫停、結算及知識卡回到眼前。右鍵拖曳看四周，放開後WASD控制持握手，Q降／E升；射線對準或手靠近刷柄，G單按拿起、再按放下。刷子置於前方中央工具墊，不是按G無條件召喚。

普通方向鍵原為套件0.2×5=1m/s，超過2D換算快刷門檻約0.658m/s，因此會誤進快刷：文物上清土效率只剩30%，持續快刷也會致損。Dig自有Editor轉接改普通平移0.25m/s；測試刻意快刷可持「1」加方向鍵，1m/s。1沿用模擬器主按鈕輸入，不用T扳機以免誤點面板。結束本關還原原速度，不改共用模擬器Prefab或Quest實際手速；遊戲內維持頭盔說明，不加入鍵盤教學。原2D高／低／安全門檻、8/s清土、30%快刷效率、危險／保護／冷卻均不為手感調低或提高。

原盤底限制只有刷頭，傾斜時刷柄仍能穿底，已用−90°案例重現最低點低於盤底64mm。現以獨立刷柄盒與刷頭盒共同限制XRI目標姿態，正常水平刷土仍採原高度／半徑／效率，不封住土面，不修改控制器追蹤。手把本身穿過虛擬物不等於刷子可以穿底，不能阻擋實體手的位置。

原2D刷幅、損傷、紅閃、計時、計分及流程的逐項比對與必要MR差異見[DigMRParityAudit.md](DigMRParityAudit.md)最新節。原2D土圖1024×576與MR128×74格、物理步與拖曳事件採樣仍有離散差異，不能宣稱像素或邊界幀完全相同。正式素材尚未交付，僅灰盒與原圖適配，仍需模型交付後驗收。

外觀現在是周圍地表加向下土質剖面、樁線及工具墊，不是大方塊覆蓋桌面。本關的DigExcavationPresentation只在執行時暫隱共用桌面Renderer及把手，離關還原；未修改Common檔案。正式模型仍指定各DigModelSlot的Model Prefab；刷子調Tip／GripPoint及獨立碰撞盒，土盤調TrayBottomPhysics，不靠模型名稱、材質或階層判定。生成器只升級已知灰盒，不覆寫既有正式Prefab與自訂適配設定。

本輪最終驗證：Unity 6000.6.5f1編譯成功（compilationFailed=false）；Dig專屬EditMode 57/57、Dig PlayMode完整套件23/23通過。涵蓋實際Input System／模擬器／XRI／BrushTool的全盤9472格掃描、正常WASD連刷、1＋A/D快刷三次損傷、未按R的平拿及±60°下壓、單按拿放、素材替換、暫停／重試／成功知識卡與HUD視野檢查。全盤測試曾把抓取靠攏時62.57mm懸空的正確拒絕算入清刷期，已定位並改從刷毛到達48mm作業起點後計數，保留逐列零高度拒絕及全部格子清刷要求。曾有一輪背景測試暫停未結束，已取消並重新執行；最終23/23為完整一次執行，沒有合併不同輪次充數。

測試期間Console groundTruth為0 ERROR；仍有Editor沒有AR Session／Plane／Camera子系統、XR模擬器無法查詢震動能力，以及Unity帳號API逾時警告，不宣稱0 WARNING。未修改共用元件、安裝檔案或安全設定；本輪未重跑全專案套件，不覆蓋舊有其他關卡測試結果。人工握姿、HUD可讀性／射線點擊、刷柄與正式外觀對齊、實際快刷手感、Quest 3震動與效能仍待驗收。

本輪修改範圍（不含先前已存在的其他本機變更）：Dig自有Runtime的DigBrushSettings／DigBrushMotion／DigChallengeRule／DigXRController／DigXRFlow／DigXRNotice／DigXRAudio／DigXRGrayboxUI／DigXRSimulatorBrushMode／DigBrushFloorConstraint與新增DigExcavationPresentation；DigXRSceneBuilder與L_Dig_XR場景；DigChallengeRuleTests／DigMRParityTests／DigXRSceneTests及其Editor asmdef、DigXRInputTests／DigXRGameplayTests；本README、DigMRParityAudit、GOD第6節Dig與task本人進度。2D、Strata、Common／Shared程式、Build Settings均未修改；原有Common字型／材質與.vscode本機變更保留。

## 12/10續修：不需快刷鍵、固定側邊HUD

移除Editor的「1」快移分支。持刷後，滑鼠像素位移按0.9/1300m等比轉成模擬器平移輸入，經Input System／XRI移動實際刷頭，再由BrushTool回報速度；慢移與快移使用同一條原版判定鏈，不由按鈕決定危險或損傷。WASD保持0.25m/s定位／刷土，Q降／E升；滑鼠慢慢移是慢刷，快速來回移是快刷。按住右鍵只看四周，放開回刷土；放下刷子、暫停、卸載時還原借用的模擬器輸入。Quest不啟用此Editor轉接，直接採手把追蹤後的刷頭速度。未修改DigChallengeRule、DigBrushMotion、DigBrushSettings、2D或共用元件。

遊玩HUD固定在本關座標(0.80,0.18,0.08)m、旋轉(20,35,0)度，整張面板位於探坑右側，轉頭時位置與朝向不跟隨；不再將HUD擺在眼前與刷頭之間。可在DigXRGrayboxUI的Hud Position／Hud Rotation／Panel Scale調整，不需改核心規則或共用面板Prefab。介紹、暫停、結算及知識卡保留眼前顯示。

驗證紀錄：首次完整Dig PlayMode為23/24，唯一失敗是HUD測試只送一幀旋轉、尚未等到模擬器追蹤套用；改為等待實際頭部轉角大於5°（最長2秒），仍檢查HUD整張位於土層外及位置／旋轉完全固定。第二輪HUD測試通過，之後完成16項後，在下一個輸入測試的準備階段停於Paused／timeScale=0，已取消；暫停原因未確定，未擅自關閉焦點／桌面移動暫停或宣稱完整24/24通過。慢滑鼠安全清土與快滑鼠三次致損在首次套件均通過，規則門檻沒有為測試調整。本輪未重跑EditMode，前輪57/57僅為前輪結果。

本次最終針對性PlayMode：DigMouseHud **3/3通過**（同一輪），包含慢滑鼠安全清土、無額外按鍵的快速滑鼠警告／三次損傷，以及實際模擬器轉頭後HUD整張仍在土層外且姿態固定。Unity編譯成功；完整24項連跑的暫停中斷仍按前段如實記錄，不將分次通過充作完整單輪全綠。滑鼠手感、側邊HUD可讀性／射線點擊與Quest 3尚待人工驗證。

12/10 UI位置續調：依人工回報「太右邊」，遊玩HUD由右側移至土層後緣上方中央，Hud Position=(0,0.16,0.36)m、Hud Rotation=(20,0,0)度；保持固定、不隨頭部移動。已透過Editor更新Dig場景及C#預設值，不改操作、規則、計時、損傷或共用面板。既有HUD佈局測試的範圍條件同步改為土層後緣外，但依負責人指示不執行自動測試；前述右側HUD的3/3是前一版結果，這次新位置的可讀性與遮擋交人工確認。

12/10 UI可讀性續調：眼前面板距離由0.85m調近至0.65m、比例0.8；固定HUD向前移6cm至Z=0.30m、比例由0.6放大至0.75。文物達70%後，該列永久以綠色粗體顯示「已完成發掘（70%達成）」，一般標題顯示已發掘件數；完成提示、介紹及結算文字參考期中2D的「找出文物／完成發掘／考古完成」敘述。未修改刷土、損傷、保護／冷卻、計時或計分；既有佈局檢查同步新位置但不執行測試。僅做編譯及Console檢查，距離、文字與達標回饋交人工確認。

12/10文物本體完成提示：各件收到既有70% Completed事件時，文物本身呈綠色0.8秒後恢復原色；Sprite及支援_BaseColor／_Color的模型材質沿用同一呈現元件。損傷仍為原版紅色0.3秒，不改規則、事件時機或完成免傷。僅編譯／ERROR檢查，不執行操作測試，實際顯示交人工確認。

本次編譯通過，但Console有1則Unity AI Assistant套件錯誤「Failed to delete domain‐reload token.」，來源DomainReloadUtilities.RemoveToken（套件第64行），非Dig編譯錯誤；未修改套件或專案設定，不能宣稱0 ERROR。完成綠閃仍待人工驗證。

12/10完成UI提示續調：保留文物本體綠閃及進度列永久完成標記，完成時HUD標題以綠色粗體顯示「文物名發掘完成！」；完成提示優先於發現提示，同件完成後不補播過時的首次發現文字。損傷、快刷及深壓警告仍優先，原提示秒數與暫停凍結保留。倒數列持續顯示發掘件數，即使標題正在警告也能確認進度。這是負責人授權的呈現調整，不改核心判定；既有提示測試同步新呈現規格，但不執行自動測試。

12/10完成提示改為UI亮一下：依人工回報移除文物本體綠閃及UI綠色文字；達70%的對應進度列以淡暖色底光亮0.8秒，之後保留原色粗體「已完成發掘（70%達成）」。文物只保留原版損傷紅閃；最後一件完成仍接原有成功結算，不延長流程。玩法及警告優先序不變，不跑自動測試，效果交人工確認。

12/10知識卡／流程續調：成功後保留0.5秒過渡，直接進入三頁知識卡，每頁完整顯示一件文物，不再按文字分段換頁；僅上一頁／下一頁，第三頁按「完成關卡」。移除資料來源、單關結算及得分明細入口；原知識全文、來源資料與LevelSession成績回報保留，供旅程最後統一結算。失敗保留原因、重試及繼續。圖片改至知識面板左側上方，隨面板定位，不再平放探坑下方。

為便於辨認哪件已達70%，完成文物上方持續顯示淺暖色勾選線條；標記無碰撞、獨立於模型，不染色文物、不加入額外Canvas。重設後依既有完成旗標隱藏，離關釋放材質。保留UI短暫底光與完成文字，70%／損傷等核心規則不變。只做編譯及ERROR確認；既有知識卡測試同步三頁流程，但依指示不執行，圖片位置、全文可讀性、勾選可見性與完整操作待人工驗證。

### 清刷視覺與範圍微調
依使用者要求改善刷痕及土壁呈現：場景刷頭半徑改為11mm，清土效率沿用原2D場景每秒8，快刷文物效率仍為30%。僅縮小覆蓋範圍，未修改損傷、70%、計時或計分。已清土處顯示細紋底土及內部高低切面，無外圍長條底板。可由DigBrushPresentationBuilder重新套用；操作感受待人工測試，未在Quest 3實機驗證。

### 清刷視覺微調（不改規則）
土格落差邊緣增加最多4mm的視覺斜面，文物覆土高度及20%露出閘維持原設定。底土仍依原土量顯示，不擴大清刷面積。BrushDustVisual只在共用刷子接觸、持有、移動且土量實際減少時發出少量土屑；暫停／結束清除粒子，最多48顆，不新增碰撞體。土屑貼圖及底土細紋由專案Editor程式產生，無外部素材。使用既有土色，不修改燈光、共用材質或模型。速度每秒8、半徑11mm及所有損傷／完成／時間／計分規則不變。需人工及Quest 3確認視覺和效能。

### 依2D場景還原操作換算（2026/12/14）
原2D CanvasScaler為1920×1080、寬高比權重0.5；SoilBrush先以Canvas.scaleFactor正規化滑鼠位移。MR Editor滑鼠轉接現在採同樣換算，修正2560×1440時位移／速度被放大約33%的差異。Quest實際手把路徑不套用螢幕縮放。依最新指示取消11mm微調，刷圈還原15個土圖像素對應15/1023×0.9m（約13.2mm）；每秒8、快刷文物30%沿用2D。警告0.08秒、危險0.2秒、保護0.3秒、冷卻1秒、衰退0.5/s、高低安全速度950/700/450 UI單位每秒均未變更。文物上方停止揚塵以保留辨識與紅閃；覆土與70%判定不改。此項取代先前11mm記錄，仍需人工及Quest驗證。
