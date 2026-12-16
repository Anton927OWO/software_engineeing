# 考古小隊｜2D 與 MR 交付核對（2026/12/9–12/10）

## 12/10最新核對與人工續修（以下優先於歷次紀錄）

本輪依負責人「可以修改、玩法照搬」重新對照期中程式與實際場景參數，修正先前MR的行為差異，沒有調低損傷門檻或提高清土倍率。原2D、Strata、Common／Shared程式、Build Settings保持不動。

| 判定 | 期中2D依據 | 本輪MR結果／必要差異 |
|---|---|---|
| 刷幅、清土 | SoilBrush半徑15紋理像素、8/s | 15/1024×0.9=13.18mm、8/s不變；MR為128×74格高，2D為1024×576 Alpha，不宣稱逐像素完全相同 |
| 快刷效率 | 未完成文物輪廓內30%，其他土正常 | 規則不變；先前模擬器普通WASD預設0.2×5=1m/s，已超過快刷門檻，會同時造成清得慢、容易受損；Dig Editor的WASD維持0.25m/s，滑鼠像素位移等比轉為真實刷頭平移，由實際速度判定，不設快刷模式／按鍵，離關還原原值，不改Quest真實速度 |
| 速度平均 | 0.25s事件距離窗、嚴格大於窗長才移除舊事件 | 修正舊MR邊界及靜止時清空歷史的差異；無新移動不加入零樣本，超過0.05s才退出快刷，放開立即清掉持刷接觸 |
| 遲滯、安全閘 | 高950／低700／安全450 UI單位/s | 等比換算0.65769／0.48462／0.31154m/s，不降門檻 |
| 首見、完成 | 覆土≤20%、12個有效土像素首見；三件各70%，完成免傷 | 獨立源圖面積權重與安全位置隨機排列保留，剩餘覆土不自動清空；粗格及物理步採樣不是2D拖曳逐事件的位元相等重播 |
| 危險、損傷 | 每次拖曳選第一件符合的文物；危險0.08警告、0.2損傷、0.5/s衰退 | 修正舊MR同一筆劃可同時計算多件、強制上一幀已警告才可損傷的差異；跨長步可在同一步越過兩門檻，與2D一致 |
| 保護與冷卻 | 首見0.3s、損傷冷卻1s | 原值保留；冷卻端點採2D的嚴格小於比較，保護期跨步排除受保護時間 |
| 紅閃 | RGB(255,90,90)、0.3s實時、恢復原色 | 文物Sprite沿用相同顏色與非縮放時間；不是把整個畫面染紅 |
| 提示與音效 | 損傷2.5s、發現2s、完成1.5s；顯示首幀不扣時間 | 修正提示首幀／實時差異；移除額外警告／深壓嗶聲及每件完成時重播發現音效，刷土音效保留0.12s尾段、放開立即停；震動為MR手把回饋 |
| 計時 | 開始才扣60s，暫停／介紹／知識卡不扣 | 保留；補回失去應用程式焦點自動暫停；三次損傷或超時失敗 |
| 計分 | 共用ScoreCalculator與LevelSession | 未改公式：成功1000＋剩餘時間比例×500四捨五入，損傷每次扣50，下限0；失敗無通關／時間獎勵。MR在結束時Report、2D於交接時回報，凍結結果值相同 |
| 結算與知識卡 | 成功後0.5s展開結算、閱讀原知識卡後繼續 | 修正MR立即開結算與UI可跳過知識卡；保留全文、來源、原圖。Flow公共Continue接口仍供主流程調用，閱讀順序由本關UI控制 |
| 重試 | 2D本地重設 | MR走LevelSession.Retry重載及Editor高度補償，回Ready／60秒／零進度／零損傷；重新隨機排列。暫停／結算的重試與繼續入口沿用既有MR整合流程 |
| 空間限制 | 2D無高度、追蹤跳點或實體底面 | 保留MR必要的固定作業高度、15cm追蹤跳點中斷、深壓只提醒及盤底限制，不跨越懸空／放開／越界連線 |

**穿底證據**：未按R的平拿Q下降輸入檢查通過，但原限制器只量測刷頭，未量測刷柄。新增傾角測試在−90°重現刷柄最低點−0.046m、底面0.018m，穿底約64mm。限制器現在依獨立刷柄盒與刷頭盒分別計算八角，再修正同一個XRI目標姿態；不移動手把追蹤、不封住泥土表面、不依賴美術網格。未取得人工當下姿態，不能宣稱此缺漏是該次症狀的唯一原因。

**呈現與拿取**：介紹先在眼前，開始後自行低頭，免H／R；遊玩HUD固定於土層後緣上方中央，整張面板位於清刷範圍之外，位置與旋轉不跟隨頭部，暫停／結算／知識卡回到眼前，不改攝影機。已知灰盒刷子原位移到前方中央工具墊，單按握把拿起、再按放下；射線須先對準刷柄，G不是無目標召喚。獨立抓取測試通過，但未重現人工當次「拿不到」的完整姿態。

**考古外觀與素材**：以周圍土質地表、向下剖面、四角測量樁線呈現探坑，保持可及高度；DigExcavationPresentation僅在本關執行時暫隱共用桌面Renderer與把手，離關還原，不修改共用資產。這是依[Illinois State Museum發掘介紹](https://www.museum.state.il.us/muslink/behind/htmls/cr_an_flxcav.html)的探方標線與細部清理概念所做灰盒呈現，未下載外部美術。模型、材質、圖片替換仍用現有DigModelSlot、Tip／GripPoint及獨立碰撞盒；生成器只升級已知灰盒，保留正式素材與自訂設定。正式3D素材尚未交付，不能宣稱已完全相容。

本輪最終測試數與未驗證項目見README最新段落；歷次「規則未改」「HUD已降低」等文字僅描述當次範圍，不能覆蓋本節的實際差異與續修。

依據AGENTS.md、ARCHITECTURE.md、task.md、GOD.md，以及Dig/Scripts全部十份期中程式、L_Dig.unity的實際Inspector參數。原版場景參數優先於欄位初始值；原2D全部保留。**本輪由負責人明確撤回三區淺盤，要求完整回歸原2D設計**，GOD第6節只更新Dig三行，不調整其他關卡。

## 根因與證據

1. 已證實的設計偏差：原2D是一張1300×750的完整土圖；舊MR是三個獨立土陣列、各自的局部原點與穩定trigger，中間有未定義土的空隙，文物固定、沒有六安全位置隨機排列。跨區筆劃各自重新起筆，不能等同一張連續畫布。這是架構／玩法偏差，但**尚不能據此斷言人工遇到的整個左側及上半部失效就是同一根因**。
2. 本輪先保存未提交成果，再以原三區場景測27點（各區左中右×上下中）實際模擬器輸入。27/27均收到BrushTool回呼，每點18/18接受且土量下降；因此沒有重現人工位置失效，不捏造格子索引錯誤或任意放寬高度／損傷參數。
3. 上一輪已量測的連續性問題仍保留修正：每步8/s令土高單步降7.2mm，超過舊4mm逐格接觸容差，造成401回報僅40接受。固定作業高度後401/401接受。本輪沒有退回追逐逐格土高的判定。
4. 新增DigBrushDiagnostics，即使沒有OnBrush回呼也量測實際Tip世界／盤內座標、抓取狀態、高度／越界、範圍內無回呼次數；surface另計接受與拒絕、掃線與土量變更。診斷不改遊戲結果、不逐幀洗Console。人工若再失效，須保留當下快照以追查握姿、追蹤與回呼鏈。
5. 全盤輸入回歸先發現兩個端點格未被測試軌跡掃到，以及盤外軌跡在XRI尚未完成移動時仍處於盤內；不降低「所有格都必須刷到／盤外完全不清土」標準，改以實際Tip端點與越界位置核對輸入已到位，並保留原失敗紀錄。最終結果另列。

6. 遠抓另已實際重現：Input System的G由40cm外選中刷子後，刷柄仍離手40cm，farAttachMode=DeferToInteractor、InteractionAttachController.hasOffset=true。此時工具保持遠端附著，位移還受距離倍率／動量影響；手把所在平面不等於刷毛所在平面。舊測試只把手把移到刷子旁選取，未明確驗證遠抓附著，漏了此路徑。本輪僅把Dig刷子的XRGrabInteractable設為Near，讓遠抓後拿到手上，不修改共用Interactor。這是已證實的互動問題，但沒有使用者當下姿態紀錄，不能宣稱已完全重現同一組左側／上半部死角。
7. 測試本身也發現真實誤差來源：抓取Attach Ease In為0.15秒，舊fixture約0.04秒就快取Tip相對偏移，導致約8mm水平及數mm高度誤差。先等待靠攏完成再校正，不放寬懸空或越界門檻；8秒／6秒長刷回歸恢復零高度拒絕。全盤逐格掃描沿邊緣格心走，並核對實際端點誤差<1mm；快速單遍避免慢速重疊提前完成三件而在覆蓋掃描結束前停用刷子，正常長刷另測。

8. 座標探針進一步定位套件Point-and-click：沒有改變旋轉輸入，控制器仍依滑鼠世界命中點自動LookRotation，實測控制器Yaw約44–47度，工具偏移隨位置改變，刷毛實際高度與位置偏離設定；固定手把高度不代表固定刷毛高度。套件ProcessPointAndClick／AimDeviceAtWorldPoint每幀覆寫deviceRotation，舊測試以固定世界偏移換算，無法涵蓋這條互動鏈。本輪在Dig自有的DigXRSimulatorBrushMode以公開usePointAndClick接口，持握期間停止自動瞄準、放開／暫停／停用還原原值；只在Editor生效，不修改共用程式、Prefabs或HMD姿態。刷子另採明確GripPoint及Near附著，避免任意動態握點。實際人體操作是否完全符合原症狀，仍需相同握姿重測。

## 完整玩法對照

| 項目 | 原2D實際程式／配置 | 本輪MR處理 |
|---|---|---|
| 土層／範圍 | 一張完整1300×750土圖，匯入1024×576 | 0.9×0.51923m單盤、128×74格；包含無文物的土 |
| 排列 | 六安全位置，洗牌取三，加X±35／Y±30 | 相同安全位置／偏移等比換算；重載重新抽籤，可指定seed重現 |
| 文物尺寸 | 三件Rect均160×160，Image保留比例 | 預設11.08cm占地；尺寸、旋轉、輪廓可在Inspector設定 |
| 座標／邊界 | 螢幕轉土圖局部座標，越界中斷 | 世界Tip轉單盤局部XZ；Tip中心盤外拒絕，不用ClosestPoint夾回盤內 |
| 接觸 | 按下首觸不擦，持續拖曳才擦 | 首觸／失聯後重新起筆；靜止、放開、懸空、越界不清土 |
| 刷毛／刷幅 | 半徑15個土圖像素 | 15/1024×0.9=13.18mm；灰盒刷毛寬26.4mm，Tip在底部，相差約0.5mm |
| 高度 | 2D無高度 | 保留已修正固定−15至52mm作業區間；不要求逐格降低，深壓另算 |
| 連續軌跡 | 每事件線段插補，同像素只扣一次 | 單盤掃線、每物理步每格一次；跨原三區位置不切筆劃 |
| 清土強度 | 連續移動接觸時間×8/s | 相同；不以距離增加效率、不重複扣三次 |
| 快刷效率 | fast且瞬間≥high時，未完成輪廓效率0.3，外部正常 | 相同；輪廓聯集只供效率，不合併三件進度 |
| 局部視覺 | 原土像素Alpha降低，20%算露出 | 格高降低，文物上方土不低於文物頂部，≤20%開缺口；約7mm量化是MR渲染差異 |
| 文物輪廓 | 非透明源像素面積聚合至土像素 | 同樣累積非透明源像素權重至格子，不用長方形平均或灰盒名稱判斷 |
| 首次露出 | 覆土≤20%，至少12不同有效土像素 | 保留原1024×576採樣權重，避免12粗格造成晚發現 |
| 獨立70% | 三件各自面積比達標 | 三張輪廓共享土量、各自權重／比例，不平均、不共用進度 |
| 完成後覆土 | 標記完成，不自動擦掉剩餘土 | 恢復原版；取消舊MR整區自動清空，可繼續刷周圍，完成免傷 |
| 持續事件／逾時 | UI拖曳事件中斷超過0.05s退出快刷，放開立即清除 | MR每物理步明確回報接觸，失聯／靜止即重新起筆；這是事件輸入轉追蹤輸入的必要差異，不跨懸空連線 |
| 平均速度 | 0.25s距離窗 | 相同，採XZ移動／時間，法向深壓不當刷速 |
| 高／低／安全閘 | 950／700／450 UI單位/s | 等比0.658／0.485／0.312m/s；遲滯、瞬間慢刷安全保留 |
| 首見保護 | 0.3s | 相同，暫停不消耗，跨保護期步長只累積未受保護部分 |
| 危險 | 每件獨立，快速接觸累積；其他時衰退0.5/s | 相同，不跨文物轉移；共享土盤不共享危險 |
| 接觸損傷範圍 | 筆刷掃線與非透明輪廓相交，文物Rect內縮90% | 預先以文物自身座標建立內縮hitMask；支援位置／旋轉，不以盤中心縮放 |
| 警告／損傷 | 0.08／0.2，限已見未完成文物 | 保留，先有警告步再能損傷，不為測試降低門檻 |
| 冷卻／保護 | 全關1s冷卻，已完成免傷 | 保留；單把工具事件走共用Haptics，不新增損傷來源 |
| 紅閃／聲音 | 紅閃0.3s、受損音、發現音；介紹即播BGM | 保留，介紹BGM開始後不在按開始時重播；模型換後重讀Renderer，兼容URP BaseColor及Sprite Color；共用震動待實機 |
| 深壓 | 無此輸入 | 先前定稿明確新增，只提醒，不損傷／扣分 |
| 抓放 | 滑鼠／觸控游標 | 既有XRGrabbable、BrushTool；明確GripPoint、遠抓Near；Editor持握時暫停滑鼠自動瞄準、放開還原，Quest不介入；持握色／HUD／拿放音／Tick保留 |
| 計時／成功 | 開始後60s，三件達標成功 | 相同，介紹／知識卡不計時，終局凍結 |
| 失敗 | 超時、損傷3次 | 相同；到期優先，不以深壓或普通警告判失誤 |
| 暫停 | 本地規則、聲音凍結 | Flow同時凍結規則與時間倍率、清除筆劃；恢復重新抓取 |
| 重試 | 土圖、危險、冷卻、紅閃、倒數全重設 | Session.Retry重載、回介紹、重新隨機排列；共用HMD歸零另交Anton |
| 計分／流程 | 原handoff接主流程 | 架構規定改Report／Retry／Exit；共用ScoreBreakdown，不自計分或換場景 |
| 知識與圖片 | 三件原介紹、圖片、來源，成功後閱覽 | 原全文／圖片／來源保留，四行翻頁；灰盒結算、知識、得分與繼續接Flow |

## 美術分離與驗證範圍

DigModelSlot只負責外觀：可指定Prefab、旋轉／偏移／比例、依全部子Renderer自動適配目標尺寸與原點；停用模型Collider及Rigidbody碰撞。外層保留土盤trigger、土量、文物輪廓、刷子抓取Collider、Tip與XRI抓取點。模型名稱、材質、Mesh及巢狀階層不參與規則。土網格具完整UV供正式土材質／貼圖替換。

文物由DigContinuousLayout的sizes／heights／rotations／outlineMasks適配（高度≤4cm以埋入淺盤），土格覆蓋高度同步適配；不同正式輪廓用可讀取、不打包的俯視Alpha圖，沒有自動猜輪廓的暗中假設。材質／貼圖改Renderer／Prefab；知識圖改DigXRKnowledge資產，不影響判定輪廓。完整物件對照表、素材規格及Inspector操作見README「正式素材替換」。生成器對已遷移場景只開啟，保留素材與設定，不需重建。已將六個插槽都指定實際測試Prefab及自訂偏移、儲存後再執行生成器；檔案位元組與所有指定保持不變，測後恢復原設定。

套件清單未列GLB導入器，正式素材優先使用FBX或Unity Prefab；GLB匯入需Anton確認，沒有自行安裝套件。正式土盤須提供開口盤底、盤緣不侵入刷土區，桌面／盤底高度及刷毛底部由README的接口對齊；任意實心幾何的視覺遮擋不宣稱自動解決。

本分支不存在Assets/Art3D及Levels/Shared/XR，沒有正式模型的格式／尺寸／Prefab可量測。替代模型測試只能證明已知接口及不同尺寸形狀的工作方式：Tests/PlayMode/Fixtures的WideSphere與TallCube為巢狀偏心模型，尺寸分別3×0.2×2m及0.05×2×0.12m，包含Collider及Rigidbody。測試載入Prefab替換六個插槽，檢查核心Tip／抓取Collider不移動、視覺Collider停用、剛體不參與碰撞、持握色仍存在，並用真實刷子接觸繼續清土；正式模型輪廓、材質紅閃、抓取點對齊、授權與實機效能仍須收到素材後驗收。不得將替代測試宣稱為所有未知素材完全相容。

## 自動測試與人工邊界

輸入鏈：虛擬Keyboard的G經Input System與XRInteractionSimulator握住刷子，追蹤姿態經模擬器產生裝置事件，XRI移動Kinematic刷子，共用BrushTool物理查詢回報，不預先清土、不直接注入RecordContact。A／D另走模擬器原生方向鍵速度驗證快刷。測試使用暫時InputSettings記憶體副本並完整還原，原設定資產不變。另暫停Unity內既有Keyboard／Mouse／Gamepad輸入，使用自己的虛擬鍵鼠，結束還原原本啟用的裝置；不改Windows輸入或安全設定。持刷模式由遊戲自身轉接元件切換，不在測試偷偷關掉自動瞄準；測試檢查持握停用與放開還原。原生方向鍵位移以固定測試render delta取樣，避免背景匯入的長幀被誤當0.2m追蹤瞬移；Time.captureDeltaTime只在fixture中暫設並還原，不調低遊戲速度、危險或最大筆劃門檻。首段掃盤另先核對Tip已接觸起點，再開始移動，保留首觸不清土規則。

區域測試包含九採樣點與逐列全盤掃線（檢查9472格逐格有變化），固定高度長時間往返、±2mm高度晃動／換刷帶、跨區、隨機位置正常成功、快刷警告／三損傷、懸空／靜止／放開／越界、不同模型、暫停／重試／知識／結算。另有流程測試直接注入規則，不能混稱真實輸入。最終數字見文件末尾。

人工待驗：舊問題在實際使用者握姿／遠抓及Game焦點下重測，保存診斷；整盤伸手範圍、材質與圖卡閱讀；Quest 3震動、真實手速、72fps與Boot完整流程。未在Quest實機驗證。

## task.md交付核對

| 交付要求 | 狀態／證據與剩餘 |
|---|---|
| 自己資料夾、保留2D | Dig/XR與根目錄自己的Dig段落；原2D／Strata／Common／設定不改 |
| 純規則與EditMode | 既有回歸加單盤、權重、隨機安全位、輪廓旋轉測試 |
| Simulator刷出三件並成功 | 實際輸入鏈測試；人工不同握姿及範圍仍待重測，不標交付完成 |
| 損傷／震動／知識／Session | 功能框架、共用接口與測試；實體震動仍待Quest |
| 共用介紹／HUD／暫停／結算 | WorldPanel暫代、Flow接口；待Teatarossa正式Shared/XR |
| 正式模型與授權 | 灰盒與替換接口；待Chun的Art3D模型、俯視輪廓、來源授權 |
| Boot與輸出場景登錄 | addToBuild:false；Anton登錄並驗證Boot→Map→Dig→Map |
| Console無新錯誤警告 | 編譯與新遊戲錯誤須為零；記錄既有AR provider、模擬器及負向測試預期日誌 |
| 功能凍結與實機 | 12/14前仍需人工操作、正式素材、Quest效能驗收 |
| 重試HMD高度 | 共用待Anton，不修改MRCore／Windows／Unity安裝檔 |

## 本機證據及修改範圍

忽略的Logs/DigContinuousMigration20261209保存1699份開工雜湊／位元組快照、原2D Inspector量測、遷移前27點、全盤測試的失敗與修正後結果；不列入提交。既有未提交Dig成果及.vscode保留，測試造成的範圍外資產副作用依開工位元組還原。

本輪增改檔案清單與最終測試數字列於下方。未使用Computer Use、未改Unity安裝／安全設定、未執行Git寫入操作。

## 12/10收尾與驗證結果

依負責人最後指示「人工驗證即可、先確認沒有ERROR」，停止追加模擬器及全套PlayMode測試，不再為自動通關調整遊戲參數。

| 檢查 | 實際結果與邊界 |
|---|---|
| Unity 6000.6.5f1 C#編譯 | 成功，compilationFailed=false |
| 最新全專案EditMode | 181/181通過，其中Dig 54/54；含15cm模型安全範圍驗證 |
| Dig完整PlayMode曾通過 | 18/18，詳dig-play-final.json／xml；不可當成最新全套全部通過 |
| 最近一次全專案PlayMode | 62/67；Dig快刷輸入測試1項及Finale4項失敗，未修改Finale程式／測試 |
| 其後處理 | 快刷測試加入固定的測試輸入取樣步長；依最後指示未再重跑PlayMode，不宣稱已驗證修復這項測試不穩定 |
| 最後獨立場景啟動 | L_Dig_XR：Ready、60秒、XR模擬器啟用；沒有新增ERROR，當下Console Errors=0 |
| 已知Warning | Editor模擬器沒有AR Session／Plane／Camera provider的3則警告；未修改共用設定隱藏它們 |
| 最後狀態 | 已停止Play，Time.timeScale=1、Time.captureDeltaTime=0；Dig場景保持開啟且無未儲存變更 |

18項通過的Dig PlayMode中，實際輸入紀錄為：

- 全盤9472格，未刷到0格，794/794接觸接受，損傷0；包含左中右、上下與四角。先到實際起點再移動的掃描補強已加入，後續全套亦未再出現此項失敗。
- 原土面48mm固定高度往返8秒：401/401接觸接受、397/401步有效清刷、快刷誤判0、高度及逐格排除0、局部土量至0；不是只測最後通關。
- 高度±2mm晃動及換刷帶6秒：297/301步清刷，高度拒絕0、快刷0；露出43.9%→62.1%。
- 遠抓：刷柄與手的距離由40cm變為0，Near模式、hasOffset=false；四個座標探針的實際Tip與目標一致。
- 保留成功、三損傷失敗、超時、暫停／恢復、重試、繼續、知識卡、計分、懸空／靜止／放開／越界限制與替代Prefab接口測試。最新全套的快刷失敗仍列入待人工核對，不以歷史通過掩蓋。

最近全套失敗為Dig的SustainedFastTrackedMotion_WarnsThenDamagesThreeTimes_WithoutPrimingSoil，以及Finale的AssignedCollectedArtifactsDriveTheHintAndReportedResult、IntroductionAllKnowledgeCardsAndResultsFitTheirTextAreas、MismatchGivesSpecificComparisonCuesWithoutChangingTheWaitOrRules、StandaloneHintAndInventoryClearlyMarkTestData。Finale包含提示內容與動畫等待超時，需Teatarossa檢查；本次不處理其內容。

正式素材尚未取得，只驗證兩份灰盒測試Prefab的尺寸／階層適配、互動碰撞分離、持握回饋與清土，以及Inspector輪廓、旋轉、高度和15cm占地設定。正式盤底、刷毛／握點對齊、圖片、材質及Quest效能仍待實際交付驗收。生成器保留六個插槽指定與自訂偏移的檢查已通過，沒有聲稱未知素材完全相容。

本次測試造成的8份共用材質、字型及其他關卡序列化副作用已依開工快照還原，保留先前所有未提交成果與.vscode。不使用Computer Use，不執行Commit／Push／Merge或分支切換。GOD僅改Dig兩行，task僅更新自己的Dig兩項進度。

## 本輪修改檔案

相較本輪開工快照，共34份（修改19、新增15，包含新增資產的.meta）；未列入先前已存在但本輪未動的未提交成果。Logs為忽略的本機驗證資料，不提交。
- 修改 `Assets/Levels/Dig/XR/DigMRParityAudit.md`
- 修改 `Assets/Levels/Dig/XR/Editor/DigXRSceneBuilder.cs`
- 修改 `Assets/Levels/Dig/XR/L_Dig_XR.unity`
- 修改 `Assets/Levels/Dig/XR/Meshes/SoilGrid.asset`
- 修改 `Assets/Levels/Dig/XR/README.md`
- 修改 `Assets/Levels/Dig/XR/Runtime/DigArtifactView.cs`
- 新增 `Assets/Levels/Dig/XR/Runtime/DigBrushDiagnostics.cs`
- 新增 `Assets/Levels/Dig/XR/Runtime/DigBrushDiagnostics.cs.meta`
- 修改 `Assets/Levels/Dig/XR/Runtime/DigChallengeRule.cs`
- 新增 `Assets/Levels/Dig/XR/Runtime/DigContinuousLayout.cs`
- 新增 `Assets/Levels/Dig/XR/Runtime/DigContinuousLayout.cs.meta`
- 新增 `Assets/Levels/Dig/XR/Runtime/DigModelSlot.cs`
- 新增 `Assets/Levels/Dig/XR/Runtime/DigModelSlot.cs.meta`
- 修改 `Assets/Levels/Dig/XR/Runtime/DigSoilGrid.cs`
- 修改 `Assets/Levels/Dig/XR/Runtime/DigSoilMeshView.cs`
- 修改 `Assets/Levels/Dig/XR/Runtime/DigXRAudio.cs`
- 修改 `Assets/Levels/Dig/XR/Runtime/DigXRBrushFeedback.cs`
- 修改 `Assets/Levels/Dig/XR/Runtime/DigXRBrushSurface.cs`
- 修改 `Assets/Levels/Dig/XR/Runtime/DigXRController.cs`
- 新增 `Assets/Levels/Dig/XR/Runtime/DigXRSimulatorBrushMode.cs`
- 新增 `Assets/Levels/Dig/XR/Runtime/DigXRSimulatorBrushMode.cs.meta`
- 修改 `Assets/Levels/Dig/XR/Tests/Editor/DigChallengeRuleTests.cs`
- 新增 `Assets/Levels/Dig/XR/Tests/Editor/DigContinuousTests.cs`
- 新增 `Assets/Levels/Dig/XR/Tests/Editor/DigContinuousTests.cs.meta`
- 修改 `Assets/Levels/Dig/XR/Tests/Editor/DigXRSceneTests.cs`
- 修改 `Assets/Levels/Dig/XR/Tests/PlayMode/DigXRGameplayTests.cs`
- 修改 `Assets/Levels/Dig/XR/Tests/PlayMode/DigXRInputTests.cs`
- 新增 `Assets/Levels/Dig/XR/Tests/PlayMode/Fixtures.meta`
- 新增 `Assets/Levels/Dig/XR/Tests/PlayMode/Fixtures/TallCube.prefab`
- 新增 `Assets/Levels/Dig/XR/Tests/PlayMode/Fixtures/TallCube.prefab.meta`
- 新增 `Assets/Levels/Dig/XR/Tests/PlayMode/Fixtures/WideSphere.prefab`
- 新增 `Assets/Levels/Dig/XR/Tests/PlayMode/Fixtures/WideSphere.prefab.meta`
- 修改 `GOD.md`
- 修改 `task.md`

最後範圍核對：1596份範圍外快照檔案全部一致（含原2D、Strata、共用資產、ProjectSettings、Packages及既有.vscode）；GOD其他關卡段落與task其他成員／Strata項目均未變動。已關閉本次使用的auto tick，保留Dig場景供人工開Play。最後Console compilationFailed=false、Errors=0；保留歷史驗證紀錄，沒有清除Console來掩蓋錯誤。

## 12/10人工續測：拿起後浮在土上方

人工回報刷子浮空、難以下降。查到模擬器預設操控目標為FPS＋RightDevice；先前Dig持握轉接只停用滑鼠自動瞄準，沒有退出FPS，因此方向／升降鍵會同時帶動HMD與手把。舊輸入測試在抓取前已自行指定RightDevice，漏掉人工的預設模式。

DigXRSimulatorBrushMode現在於Grabbed依共用Interactor.handedness選擇單一持握手，退出FPS；放開或停用時還原原模式與原操控目標。使用者若已自行切換頭部／另一隻手則保留其選擇。僅Editor生效，不改共用程式／Prefab、不移動相機、不調整土面或損傷判定。HUD補上「WASD移動，Q降／E升」。按最新偏好只檢查編譯，不再追加大型測試，刷土操作仍待人工確認。

此續測修正另移除DigXRInputTests在抓取前強制指定右手的前置步驟，改檢查遊戲本身退出FPS及放開還原；僅編譯檢查，未執行這份變更後的PlayMode測試。最新編譯成功、Console Errors=0；土面高度、刷土與損傷規則均未修改，實際觸土仍交人工重驗。

## 12/10人工續測：抓取、損傷與重試

- 玩法依據仍為期中2D實際程式及L_Dig Inspector；未修改DigChallengeRule、DigBrushMotion、DigBrushSettings與2D檔案，未調低快刷或損傷門檻。只依負責人明確指示，抓取改成按一下拿起／再按一下放下，沿用XRI Toggle並於釋放還原原模式。
- 修正前與修正後的原生WASD針對性輸入檢查均可先警告再累積三次損傷；沒有取得人工當下刷動軌跡，因此不宣稱已證明該次零損傷的唯一原因。維持首次露出保護、完成免傷、同件危險累積及衰退，說明與Editor速度顯示協助後續人工對照。
- 再試一次直接按鈕回呼量測：Flow實例確實更換、Ready／60秒／零進度，但重載後HMD原為(0,1.36,0)變成(0,0,0)。Dig自有Editor重試轉接補回同MRCore追蹤空間的位置；未改共用程式或Prefab，不介入Quest。
- 文物SpriteRenderer明確使用原版RGB(255,90,90)紅閃0.3秒實際時間，再恢復原色；Play中獨立呈現事件檢查顏色與還原通過，未以此冒充XR損傷驗證。
- 最終三個定向PlayMode各1/1通過：TapGrip_KeepsBrushHeldUntilSecondTap_ThenRestoresInputMode、SustainedFastTrackedMotion_WarnsThenDamagesThreeTimes_WithoutPrimingSoil、TimeoutRetry_RestoresSimulatorHeightAndCleanAttemptTwice。未重跑全專案；先前全套結果仍適用其當次範圍。
- 重試新增檢查曾抓到初始化協程在測試卸載時存取已銷毀TableAnchor，已加入生命週期防護；另等待重載後的實際初始化完成，仍維持原位置誤差小於2mm、60秒與零進度判準，最後通過。人工射線點擊、放下手感與Quest待驗收。

## 12/10呈現續修：降低面板、期中圖片與等高探坑

負責人選定保留目前方便伸手的高度，僅把外觀改成考古探坑。新增Dig自有土質剖面及無碰撞的探方樁線，不改共用桌面。土層材質沿用Art/Soil.png；刷子沿用Art/ArchaeologyBrush.png，新增Original2DBrush平面Prefab，碰撞／GripPoint／Tip未動。文物及知識卡原本已用期中三件插圖，持續保留。未修改2D程式、場景、圖片或匯入設定，未修改Strata。正式3D素材未交付，不宣稱平面暫代等同正式模型相容性驗收。

面板改為底邊Y=0.035m、Z=0.31m、傾斜60°及原尺寸60%；30°初版在結算仍超出畫面，已以四種狀態量測修正。最終預設視角下介紹／HUD上緣0.914，結算／知識卡0.952，下緣0.715，均在畫面內。這是呈現診斷，不是刷土操作或通關測試；原版規則完全未改。具體外觀替換與人工待驗事項見README最新段落。

本次輸入／HUD續修只修改DigXRSimulatorBrushMode、DigXRGrayboxUI及對應PlayMode測試與本關文件。已撤回前輪Editor的1快移操作與HUD俯角跟隨；期中2D及MR純規則類別均未改動。新增慢滑鼠清土、快滑鼠三次致損（全程不按快刷鍵）及透過模擬器轉頭仍保持側邊HUD固定的回歸檢查。

### 清刷視覺與範圍微調
依使用者要求改善刷痕及土壁呈現：場景刷頭半徑改為11mm，清土效率沿用原2D場景每秒8，快刷文物效率仍為30%。僅縮小覆蓋範圍，未修改損傷、70%、計時或計分。已清土處顯示細紋底土及內部高低切面，無外圍長條底板。可由DigBrushPresentationBuilder重新套用；操作感受待人工測試，未在Quest 3實機驗證。

### 清刷視覺微調（不改規則）
土格落差邊緣增加最多4mm的視覺斜面，文物覆土高度及20%露出閘維持原設定。底土仍依原土量顯示，不擴大清刷面積。BrushDustVisual只在共用刷子接觸、持有、移動且土量實際減少時發出少量土屑；暫停／結束清除粒子，最多48顆，不新增碰撞體。土屑貼圖及底土細紋由專案Editor程式產生，無外部素材。使用既有土色，不修改燈光、共用材質或模型。速度每秒8、半徑11mm及所有損傷／完成／時間／計分規則不變。需人工及Quest 3確認視覺和效能。

### 依2D場景還原操作換算（2026/12/14）
原2D CanvasScaler為1920×1080、寬高比權重0.5；SoilBrush先以Canvas.scaleFactor正規化滑鼠位移。MR Editor滑鼠轉接現在採同樣換算，修正2560×1440時位移／速度被放大約33%的差異。Quest實際手把路徑不套用螢幕縮放。依最新指示取消11mm微調，刷圈還原15個土圖像素對應15/1023×0.9m（約13.2mm）；每秒8、快刷文物30%沿用2D。警告0.08秒、危險0.2秒、保護0.3秒、冷卻1秒、衰退0.5/s、高低安全速度950/700/450 UI單位每秒均未變更。文物上方停止揚塵以保留辨識與紅閃；覆土與70%判定不改。此項取代先前11mm記錄，仍需人工及Quest驗證。
