using System;
using System.Collections.Generic;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;
using XunJiYiDa.Levels.Shared.XR;
namespace XunJiYiDa.Levels.Strata.XR
{
    /// <summary>共用插槽、規則與 Session 的轉接；正式面板可直接訂閱，不依賴灰盒 UI。</summary>
    [DefaultExecutionOrder(100)]
    public sealed class StrataXRController : MonoBehaviour
    {
        /// <summary>托盤上三個物件的間距（公尺）。</summary>
        public const float TraySpacing = .27f;
        static readonly string[] LayerNames = { "表土層", "堆積土層", "舊社文化層", "生土層" };

        [SerializeField] private StrataXRContent content;
        [SerializeField] private XRGrabbable[] artifacts;
        [SerializeField] private XRGrabbable[] patterns;
        [SerializeField] private XRSnapSocket[] layers;
        [SerializeField] private XRSnapSocket patternSocket;
        [SerializeField, Tooltip("第一階段的探坑與文物")] private GameObject layerRoot;
        [SerializeField, Tooltip("第二階段的待修陶片與碎片")] private GameObject patternRoot;
        [SerializeField, Tooltip("兩個階段共用的托盤")] private GameObject tray;
        [SerializeField, Tooltip("托盤上的文物名稱，順序和文物相同")] private Transform[] artifactLabels;
        [SerializeField, Tooltip("缺了一段的陶片，順序和紋飾相同")] private GameObject[] patternDisplays;
        [SerializeField, Tooltip("正式面板接管選單鍵時關閉。")] private bool listenForMenu = true;
        LevelContext context;
        TableAnchor table;
        bool initialized, wired, transitioning, ownsPause, pendingGate;
        float oldScale;
        double lastTick;
        int boundQuestion = -1;
        /// <summary>最近一次作答的說明，留到下一次作答或換階段。</summary>
        public string FeedbackMessage { get; private set; } = "";
        public StrataChallengeRule Rule { get; private set; }
        public StrataXRContent Content => content;
        public StrataXRResult Result { get; private set; }
        public bool HasExited { get; private set; }
        /// <summary>三塊陶片都修好，只剩按「完成修復」。</summary>
        public bool IsRepaired => Rule != null && Rule.Phase == StrataPhase.PatternReveal && Rule.PatternCount == 3;
        public IReadOnlyList<XRGrabbable> Artifacts => artifacts;
        public IReadOnlyList<XRGrabbable> Patterns => patterns;
        public IReadOnlyList<XRSnapSocket> Layers => layers;
        public XRSnapSocket PatternSocket => patternSocket;
        bool OwnsSession => initialized && !HasExited && context != null && ReferenceEquals(LevelSession.Current, context);
        public bool CanRetry => OwnsSession && !transitioning && (Rule.HasEnded || Rule.Phase == StrataPhase.Paused);
        public bool CanContinue => OwnsSession && !transitioning && Result != null && LevelSession.HasReported;
        public event Action Updated;
        public event Action<StrataAnswer, Vector3> Feedback;
        public event Action ActionInvoked;
        void Start() => Initialize(Environment.TickCount);
        public void Initialize(int seed)
        {
            if (initialized) return;
            if (content == null || artifacts == null || artifacts.Length != 3 || patterns == null || patterns.Length != 3 ||
                layers == null || layers.Length != 4 || patternSocket == null || layerRoot == null || patternRoot == null || tray == null ||
                artifactLabels == null || artifactLabels.Length != 3 || patternDisplays == null || patternDisplays.Length != 3)
                throw new InvalidOperationException("Strata 場景引用不完整。");
            var unique = new HashSet<XRGrabbable>();
            foreach (var list in new[] { artifacts, patterns })
                foreach (var item in list) if (item == null || !unique.Add(item)) throw new InvalidOperationException("Strata 物件遺失或重複。");
            context = LevelSession.Current;
            if (context != null && context.LevelId != LevelId.Strata) throw new InvalidOperationException("目前 Session 不是 Strata。");
            Rule = new StrataChallengeRule(context != null ? context.TimeLimit : LevelCatalog.Get(LevelId.Strata).TimeLimit, seed);
            initialized = true; lastTick = Time.unscaledTimeAsDouble;
            // 打亂托盤位置並重新記錄原位；名稱跟著文物換位置。
            int[] order = { 0, 1, 2 }; var random = new System.Random(seed);
            for (int i = 2; i > 0; i--) { int j = random.Next(i + 1); int saved = order[i]; order[i] = order[j]; order[j] = saved; }
            for (int i = 0; i < 3; i++)
            {
                var shift = Vector3.right * ((order[i] - i) * TraySpacing);
                artifacts[i].transform.localPosition += shift; artifacts[i].RecordHome();
                artifactLabels[i].localPosition += shift;
            }
            Wire(); Publish();
        }
        void OnEnable() { if (initialized) { lastTick = Time.unscaledTimeAsDouble; Wire(); Publish(); } }
        void Wire()
        {
            if (wired) return; wired = true;
            foreach (var layer in layers)
            {
                layer.Validator = item => ValidateLayer(layer, item);
                layer.Accepted += OnLayerAccepted; layer.Rejected += OnRejected;
            }
            patternSocket.Validator = ValidatePattern;
            patternSocket.Accepted += OnPatternAccepted; patternSocket.Rejected += OnRejected;
            foreach (var list in new[] { artifacts, patterns }) foreach (var item in list) item.Grabbed += OnGrabbed;
            if (listenForMenu) MRCore.MenuPressed += TogglePause;
            table = TableAnchor.Current; if (table != null) table.Moved += PauseForTable;
        }
        void OnDisable()
        {
            RestoreScale();
            if (!wired) return; wired = false;
            foreach (var layer in layers) { layer.Accepted -= OnLayerAccepted; layer.Rejected -= OnRejected; }
            patternSocket.Accepted -= OnPatternAccepted; patternSocket.Rejected -= OnRejected;
            foreach (var list in new[] { artifacts, patterns }) foreach (var item in list) item.Grabbed -= OnGrabbed;
            MRCore.MenuPressed -= TogglePause; if (table != null) table.Moved -= PauseForTable;
            Rule.SetPaused(true); GateInteractions();
        }
        void Update() { if (!initialized) return; AdvanceClock(); Publish(); }
        void LateUpdate()
        {
            if (pendingGate) { pendingGate = false; GateInteractions(); }
            StrataLayerZone.Highlight(HeldArtifact());
        }
        XRGrabbable HeldArtifact()
        {
            if (Rule == null || Rule.Phase != StrataPhase.Layers) return null;
            foreach (var item in artifacts) if (item.IsHeld) return item;
            return null;
        }
        void AdvanceClock()
        {
            double now = Time.unscaledTimeAsDouble;
            Rule.Step(Math.Max(0, now - lastTick)); lastTick = now;
        }
        internal void AdvanceForTests(double seconds) { Rule.Step(seconds); Publish(); }
        bool InputReady(StrataPhase phase)
        {
            if (!initialized || !isActiveAndEnabled || HasExited || transitioning || (context != null && !OwnsSession)) return false;
            AdvanceClock();
            if (Rule.Phase != phase) { Publish(); return false; }
            return true;
        }
        int ArtifactIndex(XRGrabbable item) => Array.IndexOf(artifacts, item);
        int PatternIndex(XRGrabbable item) => Array.IndexOf(patterns, item);
        bool ValidateLayer(XRSnapSocket socket, XRGrabbable item)
        {
            int index = ArtifactIndex(item), layer = Array.IndexOf(layers, socket) + 1;
            return InputReady(StrataPhase.Layers) && index >= 0 && !Rule.IsPlaced(index) && index + 1 == layer;
        }
        bool ValidatePattern(XRGrabbable item)
            => InputReady(StrataPhase.Patterns) && PatternIndex(item) == Rule.Question;
        void OnLayerAccepted(XRSnapSocket socket, XRGrabbable item)
        {
            if (!InputReady(StrataPhase.Layers)) return;
            int index = ArtifactIndex(item);
            var answer = Rule.Place(index, Array.IndexOf(layers, socket) + 1);
            if (answer != StrataAnswer.Correct) return;
            item.LockAt(socket.Socket.attachTransform);
            Respond(answer, item, Rule.LayerCount == 3 ? XRText.Correct("三件文物都放對了！")
                : XRText.Correct($"放對了，是{LayerNames[index]}！"));
        }
        void OnPatternAccepted(XRSnapSocket socket, XRGrabbable item)
        {
            if (!InputReady(StrataPhase.Patterns)) return;
            int index = PatternIndex(item);
            var answer = Rule.Match(index);
            if (answer != StrataAnswer.Correct) return;
            item.LockAt(socket.Socket.attachTransform);
            Respond(answer, item, $"{XRText.Correct($"接上了，這是{content.PatternName(index)}！")}\n{content.Hint(index)}。");
        }
        void OnRejected(XRSnapSocket socket, XRGrabbable item)
        {
            if (socket == patternSocket)
            {
                if (!InputReady(StrataPhase.Patterns)) return;
                int pattern = PatternIndex(item);
                Respond(Rule.Match(pattern), item, XRText.Wrong("紋路接不起來") + "\n看缺口兩邊的線條，再換一塊。");
                return;
            }
            if (!InputReady(StrataPhase.Layers)) return;
            int index = ArtifactIndex(item), layer = Array.IndexOf(layers, socket);
            string direction = layer < index ? "下面" : "上面";
            Respond(Rule.Place(index, layer + 1), item,
                XRText.Wrong($"「{content.Card(index).Title}」要放到更{direction}的土層") + "\n" + content.LayerClue(index));
        }
        void OnGrabbed(XRGrabbable item) => Haptics.Play(item.LastHolder, HapticPreset.Tick);
        void Respond(StrataAnswer answer, XRGrabbable item, string message)
        {
            if (answer == StrataAnswer.Ignored) return;
            FeedbackMessage = message;
            if (item != null) Haptics.Play(item.LastHolder, answer == StrataAnswer.Correct ? HapticPreset.Correct : HapticPreset.Wrong);
            Feedback?.Invoke(answer, item != null ? item.transform.position : transform.position);
            Publish();
        }
        public bool BeginPlay()
        {
            if (!initialized || !isActiveAndEnabled || HasExited || transitioning || (context != null && !OwnsSession)) return false;
            if (!Rule.Begin()) return false;
            XRLevelRoot.ShowCurrentContent();
            GetComponent<StrataXRSimulatorControls>()?.FinishStartup();
            lastTick = Time.unscaledTimeAsDouble; ActionInvoked?.Invoke(); Publish(); return true;
        }
        public StrataAnswer AnswerObservation(bool correct)
        {
            if (!InputReady(StrataPhase.Observation)) return StrataAnswer.Ignored;
            var answer = Rule.Observe(correct);
            Respond(answer, null, answer == StrataAnswer.Correct
                ? XRText.Correct("答對了！") + "\n沒有發現文物，\n可能代表缺乏明顯的人類活動。"
                : XRText.Wrong("再想想看") + "\n沒有發現，不代表絕對沒有。");
            return answer;
        }
        /// <summary>玩家看完說明後往下走。</summary>
        public bool Next()
        {
            if (!initialized || !isActiveAndEnabled || HasExited || transitioning || (context != null && !OwnsSession)) return false;
            AdvanceClock();
            if (!Rule.Next()) return false;
            FeedbackMessage = "";
            ActionInvoked?.Invoke(); Publish(); return true;
        }
        public void TogglePause()
        {
            if (Rule == null || IsRepaired) return;
            if (Rule.Phase == StrataPhase.Paused) SetPaused(false); else SetPaused(true);
        }
        void PauseForTable() => SetPaused(true);
        void OnApplicationPause(bool paused) { if (paused) SetPaused(true); }
        void OnApplicationFocus(bool focused) { if (!focused) SetPaused(true); }
        public void NotifyPanelAction() => ActionInvoked?.Invoke();
        public bool SetPaused(bool paused)
        {
            if (!initialized || !isActiveAndEnabled || HasExited || transitioning || (context != null && !OwnsSession)) return false;
            AdvanceClock();
            if (!Rule.SetPaused(paused)) { Publish(); return false; }
            if (paused) { oldScale = Time.timeScale; ownsPause = true; Time.timeScale = 0; }
            else RestoreScale();
            lastTick = Time.unscaledTimeAsDouble; ActionInvoked?.Invoke(); Publish(); return true;
        }
        void RestoreScale() { if (ownsPause) { Time.timeScale = oldScale; ownsPause = false; } }
        public bool Retry()
        {
            if (!CanRetry) return false;
            transitioning = true; RestoreScale(); ActionInvoked?.Invoke(); GateInteractions();
            StrataXRSimulatorControls.PrepareRetry(); LevelSession.Retry(); return true;
        }
        public bool Continue()
        {
            if (!CanContinue) return false;
            HasExited = true; RestoreScale(); ActionInvoked?.Invoke(); GateInteractions(); Updated?.Invoke();
            // Exit 可能卸載本場景；之後不再存取場景物件。
            LevelSession.Exit(); return true;
        }
        public bool AbandonAndContinue()
        {
            if (!OwnsSession || transitioning || Rule.Phase != StrataPhase.Paused) return false;
            Rule.Abandon(); Publish(); return Continue();
        }
        void Publish()
        {
            if (Rule.HasEnded && Result == null)
            {
                var score = ScoreBreakdown.NotScored;
                if (OwnsSession)
                    score = LevelSession.HasReported ? LevelSession.Score : LevelSession.Report(new LevelResult {
                        Cleared = Rule.Phase == StrataPhase.Succeeded, RemainingTime = (float)Rule.RemainingTime, Mistakes = Rule.Mistakes });
                Result = new StrataXRResult(Rule, score, context);
            }
            if (Rule.Phase == StrataPhase.Patterns && boundQuestion != Rule.PatternCount)
            {
                boundQuestion = Rule.PatternCount;
                ShowStage(false, true);
                for (int i = 0; i < 3; i++) patternDisplays[i].SetActive(i == Rule.Question);
                for (int slot = 0; slot < 3; slot++)
                {
                    var item = patterns[Rule.OptionAt(slot)]; item.ResetToHome();
                    var pos = item.transform.localPosition; pos.x = (slot - 1) * TraySpacing;
                    item.transform.localPosition = pos; item.RecordHome();
                }
                patternSocket.ResetSocket();
            }
            pendingGate = true; Updated?.Invoke();
        }
        void ShowStage(bool first, bool second)
        {
            if (layerRoot.activeSelf != first) layerRoot.SetActive(first);
            if (patternRoot.activeSelf != second) patternRoot.SetActive(second);
            if (tray.activeSelf != (first || second)) tray.SetActive(first || second);
        }
        void GateInteractions()
        {
            bool active = isActiveAndEnabled && !HasExited && !transitioning;
            bool first = active && Rule.Phase == StrataPhase.Layers;
            bool second = active && Rule.Phase == StrataPhase.Patterns;
            foreach (var item in artifacts) item.SetGrabEnabled(first);
            foreach (var item in patterns) item.SetGrabEnabled(second);
            for (int i = 0; i < layers.Length; i++) layers[i].Socket.enabled = first && (i == 3 || !Rule.IsPlaced(i));
            patternSocket.Socket.enabled = second;
            // 觀察題、結算與文物展示時桌面清空，面板才不會被擋住。
            var stage = Rule.ActivePhase;
            ShowStage(stage == StrataPhase.Ready || stage == StrataPhase.Layers || stage == StrataPhase.LayerReveal,
                stage == StrataPhase.Patterns || stage == StrataPhase.PatternReveal);
        }
    }
}
