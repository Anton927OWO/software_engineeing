using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrackingNIU
{
    /// <summary>
    /// 管理一局遊戲的流程：抽關、進入關卡、記錄結果與文物、切換地圖與結算。
    /// 放在 Boot 場景，跨場景保留。地圖與結算畫面透過 GameManager.Instance.Run 讀取狀態。
    /// 流程：序章 → 圖資館樓層地圖（館內 2 關）→ 無圍牆博物館地圖（戶外 1 關）→ 圖資館樓層地圖（終章）→ 結算。
    /// </summary>
    [DefaultExecutionOrder(-2000)]
    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] string libraryMapScene = "Map_Library";
        [SerializeField] string campusMapScene = "Map_Campus";
        [SerializeField] string resultsScene = "Results";

        [SerializeField, Tooltip("MR 原型：載入 L_<關卡>_XR，地圖與結算都使用 MR 地圖場景，只抽已經有 MR 版的關卡。" +
            "預設關閉以維持 2D 流程與既有測試；MR 建置選單會在 Boot 場景勾選。")]
        bool mixedReality;

        [SerializeField, Tooltip("MR 模式下的地圖（含標題與結算）場景")]
        string mixedRealityMapScene = "Map_XR";

        [SerializeField, Tooltip("期末加入黃春明關後勾選，館內改為 5 抽 2")]
        bool includeFinalsLevels;

        [SerializeField, Tooltip("固定亂數種子，方便重現同一組抽關；0 代表每局不同")]
        int randomSeed;

        string _bootScene;
        bool _stayInScene;
        bool _redrawOnTitle;
        float _startTime;
        float? _finishTime;
        System.Random _random;

        const string BootSceneName = "Boot";

        public static GameManager Instance { get; private set; }

        /// <summary>目前這一局；還沒開始時為 null。</summary>
        public GameRun Run { get; private set; }

        /// <summary>本局遊玩秒數。用 Time.time 計算，暫停（timeScale = 0）時不計。</summary>
        public float PlayTime => Run == null ? 0f : (_finishTime ?? Time.time) - _startTime;

        /// <summary>抽關、完成關卡或開新局時觸發，地圖可以藉此更新標記。</summary>
        public event Action RunChanged;

        /// <summary>是否為 MR 模式。</summary>
        public bool IsMixedReality => mixedReality;

        /// <summary>
        /// 切換 2D／MR 模式，只能在開新局之前呼叫。
        /// 直接打開 2D 地圖測試時用來維持 2D 流程。
        /// </summary>
        public void SetMixedReality(bool value)
        {
            if (Run != null)
            {
                Debug.LogWarning("[GameManager] 已經開始一局，不能切換 2D／MR 模式。");
                return;
            }
            mixedReality = value;
        }

        /// <summary>
        /// 從程式建立 MR 模式的 GameManager（直接打開 MR 地圖場景按 Play 時）。已經有的話直接回傳現有的。
        /// </summary>
        public static GameManager EnsureMixedReality()
        {
            if (Instance != null)
                return Instance;
            var manager = new GameObject("GameManager（MR）").AddComponent<GameManager>();
            manager.mixedReality = true;
            return manager;
        }

        /// <summary>這個關卡實際要載入的 Scene 名稱：MR 模式為 L_<關卡>_XR。</summary>
        public string GetLevelScene(LevelId levelId)
        {
            var definition = LevelCatalog.Get(levelId);
            return mixedReality ? definition.XRSceneName : definition.SceneName;
        }

        /// <summary>這個關卡目前能不能真的載入（MR 模式下要有 MR 版 Scene）。</summary>
        public bool HasLevelScene(LevelId levelId) => SceneLoader.Exists(GetLevelScene(levelId));

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            _bootScene = SceneManager.GetActiveScene().name;
            _random = randomSeed != 0 ? new System.Random(randomSeed) : new System.Random();
        }

        void Start()
        {
            // MR 模式下 Boot 只負責建立 GameManager，標題畫面在 MR 地圖場景裡。
            if (Instance == this && mixedReality && SceneManager.GetActiveScene().name == BootSceneName)
                LoadScene(mixedRealityMapScene);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>重新抽關並從序章開始。</summary>
        /// <param name="skipPrologue">測試用：直接把序章記為完成，進入圖資館樓層地圖。</param>
        public void StartNewGame(bool skipPrologue = false)
        {
            DrawNewRun();
            BeginRun(skipPrologue);
        }

        /// <summary>只抽關、不切換場景。標題畫面先抽關並翻牌顯示路線，玩家按「出發」再呼叫 BeginRun。</summary>
        public void DrawNewRun()
        {
            if (LevelSession.IsActive)
                LevelSession.Abort();

            // 指定亂數種子是為了重現同一局，預覽局也不是真的在玩，兩者都不受上一局影響。
            bool rotates = randomSeed == 0 && !_stayInScene;
            Func<LevelId, bool> isPlayable = null;
            if (mixedReality)
                isPlayable = HasLevelScene;
            Run = new GameRun(includeFinalsLevels, _random, isPlayable, rotates ? LastRunLevels.Load() : null);
            if (rotates)
                LastRunLevels.Save(Run);
            _startTime = Time.time;
            _finishTime = null;
            Debug.Log($"[GameManager] 新的一局｜館內：{Names(Run.IndoorLevels)}｜戶外：{Names(Run.OutdoorLevels)}");
            RunChanged?.Invoke();
        }

        /// <summary>從序章開始已抽好的這一局，計時也從這裡開始。還沒抽關時會先抽。</summary>
        public void BeginRun(bool skipPrologue = false)
        {
            if (Run == null)
                DrawNewRun();
            _startTime = Time.time;

            if (skipPrologue)
                SimulateClear(LevelId.Prologue);
            else
                EnterLevel(LevelId.Prologue);
        }

        /// <summary>
        /// 直接打開地圖場景按 Play 時使用：開新局並模擬到這張地圖的階段，過程中不切換場景。
        /// 校園地圖會先把館內關卡記為通關。
        /// </summary>
        public void StartPreviewRun(MapKind map)
        {
            _stayInScene = true;
            try
            {
                StartNewGame(skipPrologue: true);
                if (map == MapKind.Campus)
                {
                    foreach (var level in Run.IndoorLevels)
                        SimulateClear(level);
                }
            }
            finally
            {
                _stayInScene = false;
            }
        }

        /// <summary>直接打開結算場景按 Play 時使用：開新局並把所有關卡模擬通關，過程中不切換場景。</summary>
        public void StartPreviewResults()
        {
            _stayInScene = true;
            try
            {
                StartNewGame(skipPrologue: true);
                foreach (var level in Run.IndoorLevels)
                    SimulateClear(level);
                foreach (var level in Run.OutdoorLevels)
                    SimulateClear(level);
                SimulateClear(LevelId.Finale);
            }
            finally
            {
                _stayInScene = false;
            }
        }

        /// <summary>地圖上的「前往」按鈕呼叫這個。關卡目前不能進入時回傳 false。</summary>
        public bool EnterLevel(LevelId levelId)
        {
            if (!CanStartLevel(levelId))
                return false;

            var definition = LevelCatalog.Get(levelId);
            LevelSession.Begin(new LevelContext(definition, Run.CollectedArtifacts), OnLevelExit);
            if (SceneLoader.Load(GetLevelScene(levelId)))
                return true;

            LevelSession.Abort();
            return false;
        }

        /// <summary>
        /// 測試用：不載入關卡 Scene，直接以「通關、剩一半時間、零失誤」記錄結果。
        /// 其他人的關卡還沒做好時，可以用它走完整個流程。
        /// </summary>
        public void SimulateClear(LevelId levelId)
        {
            if (!CanStartLevel(levelId))
                return;

            var definition = LevelCatalog.Get(levelId);
            LevelSession.Begin(new LevelContext(definition, Run.CollectedArtifacts), OnLevelExit);
            LevelSession.Report(new LevelResult
            {
                Cleared = true,
                RemainingTime = definition.TimeLimit / 2f,
                MatchedPairs = ScoreCalculator.FinalePairs,
            });
            LevelSession.Exit();
        }

        /// <summary>前往目前階段該去的地圖或結算畫面，地圖上的「前往校園地圖」「返回圖資館」按鈕呼叫這個。</summary>
        public void ReturnToMap() => LoadScene(GetSceneForPhase());

        /// <summary>
        /// 回到標題畫面（Boot 場景）。由 TitleScreen 呼叫 ConsumeRedrawRequest 決定要不要直接開始抽關。
        /// </summary>
        /// <param name="redraw">結算畫面的「重新遊玩」用：回到標題後直接抽關翻牌。</param>
        public void ReturnToTitle(bool redraw = false)
        {
            if (LevelSession.IsActive)
                LevelSession.Abort();
            _redrawOnTitle = redraw;
            Run = null;
            RunChanged?.Invoke();
            LoadScene(mixedReality ? mixedRealityMapScene : _bootScene);
        }

        /// <summary>回傳上一次 ReturnToTitle 是否要求重新抽關，讀取後清除。</summary>
        public bool ConsumeRedrawRequest()
        {
            bool redraw = _redrawOnTitle;
            _redrawOnTitle = false;
            return redraw;
        }

        bool CanStartLevel(LevelId levelId)
        {
            if (Run == null)
            {
                Debug.LogWarning("[GameManager] 還沒開始遊戲，請先呼叫 StartNewGame()。");
                return false;
            }
            if (LevelSession.IsActive)
            {
                Debug.LogWarning($"[GameManager] {LevelSession.Current.LevelId} 還在進行中，不能進入 {levelId}。");
                return false;
            }
            if (!Run.CanEnter(levelId))
            {
                Debug.LogWarning($"[GameManager] {levelId} 目前的狀態是 {Run.GetStatus(levelId)}，不能進入。");
                return false;
            }
            return true;
        }

        void OnLevelExit(LevelResult result, ScoreBreakdown score)
        {
            Run.Complete(result, score);
            if (Run.Phase == RunPhase.Finished)
                _finishTime = Time.time;

            // 取得文物就寫進跨局圖鑑；直接打開地圖或結算場景的預覽局不算。
            if (result.Artifact != ArtifactId.None && !_stayInScene)
                ArtifactCollection.Add(new[] { result.Artifact });

            Debug.Log($"[GameManager] 完成 {result}｜{score}｜目前總分 {Run.TotalScore}｜階段 {Run.Phase}");
            RunChanged?.Invoke();

            // 先回到這一關所在的地圖，再由地圖指引下一站。
            // 例如完成戶外關卡後回到校園地圖，畫面上顯示返回圖資館的路線。
            LoadScene(Run.Phase == RunPhase.Finished ? GetResultsScene() : GetMapScene(GameRun.GetMap(result.LevelId)));
        }

        string GetSceneForPhase()
        {
            if (Run == null)
                return mixedReality ? mixedRealityMapScene : _bootScene;
            if (Run.Phase == RunPhase.Finished)
                return GetResultsScene();
            return Run.CurrentMap.HasValue ? GetMapScene(Run.CurrentMap.Value) : _bootScene;
        }

        string GetMapScene(MapKind map)
        {
            if (mixedReality)
                return mixedRealityMapScene;
            return map == MapKind.Campus ? campusMapScene : libraryMapScene;
        }

        string GetResultsScene() => mixedReality ? mixedRealityMapScene : resultsScene;

        void LoadScene(string sceneName)
        {
            if (_stayInScene)
                return;

            // 地圖與結算畫面還沒做好之前，先回到 Boot 場景，用流程測試面板操作。
            if (!SceneLoader.Exists(sceneName))
            {
                Debug.LogWarning($"[GameManager] 還沒有 {sceneName} 場景，先回到 {_bootScene}。");
                sceneName = _bootScene;
            }

            if (SceneManager.GetActiveScene().name != sceneName)
                SceneLoader.Load(sceneName);
        }

        static string Names(IReadOnlyList<LevelId> levels)
        {
            var names = new List<string>(levels.Count);
            foreach (var level in levels)
                names.Add(LevelCatalog.Get(level).DisplayName);
            return string.Join("、", names);
        }
    }
}
