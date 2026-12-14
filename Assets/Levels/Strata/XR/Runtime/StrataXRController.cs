using System;
using System.Collections.Generic;
using System.Collections;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;
namespace XunJiYiDa.Levels.Strata.XR
{
    /// <summary>共用插槽、規則與 Session 的轉接；正式面板可直接訂閱，不依賴灰盒 UI。</summary>
    [DefaultExecutionOrder(100)]
    public sealed class StrataXRController : MonoBehaviour
    {
        [SerializeField] private StrataXRContent content;
        [SerializeField] private XRGrabbable[] artifacts;
        [SerializeField] private XRGrabbable[] patterns;
        [SerializeField] private XRSnapSocket[] layers;
        [SerializeField] private XRSnapSocket patternSocket;
        [SerializeField] private GameObject layerRoot;
        [SerializeField] private GameObject patternRoot;
        [SerializeField] private GameObject[] completedPatterns;
        [SerializeField, Tooltip("正式面板接管選單鍵時關閉。") ] private bool listenForMenu = true;
        LevelContext context;
        TableAnchor table;
        bool initialized, wired, transitioning, ownsPause, pendingGate;
        float oldScale;
        double lastTick;
        int boundQuestion = -1;
        readonly Dictionary<XRGrabbable, int> attempts = new Dictionary<XRGrabbable, int>();
        readonly HashSet<XRGrabbable> handled = new HashSet<XRGrabbable>();
        int nextAttempt;
        public string FeedbackMessage { get; private set; } = "";
        public float FeedbackDuration { get; private set; } = 1.5f;
        public StrataChallengeRule Rule { get; private set; }
        public StrataXRContent Content => content;
        public StrataXRResult Result { get; private set; }
        public bool HasExited { get; private set; }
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
                layers == null || layers.Length != 4 || patternSocket == null || layerRoot == null || patternRoot == null ||
                completedPatterns == null || completedPatterns.Length != 3)
                throw new InvalidOperationException("Strata 場景引用不完整。");
            var unique = new HashSet<XRGrabbable>();
            foreach (var list in new[] { artifacts, patterns })
                foreach (var item in list) if (item == null || !unique.Add(item)) throw new InvalidOperationException("Strata 物件遺失或重複。");
            context = LevelSession.Current;
            if (context != null && context.LevelId != LevelId.Strata) throw new InvalidOperationException("目前 Session 不是 Strata。");
            Rule = new StrataChallengeRule(context != null ? context.TimeLimit : LevelCatalog.Get(LevelId.Strata).TimeLimit, seed);
            initialized = true; lastTick = Time.unscaledTimeAsDouble;
            // 打亂托盤位置並重新記錄原位；外層縮放保持為一。
            int[] order = { 0, 1, 2 }; var random = new System.Random(seed);
            for (int i = 2; i > 0; i--) { int j = random.Next(i + 1); int saved = order[i]; order[i] = order[j]; order[j] = saved; }
            for (int i = 0; i < 3; i++)
            {
                var pos = artifacts[i].transform.localPosition; pos.x = (order[i] - 1) * .27f;
                artifacts[i].transform.localPosition = pos; artifacts[i].RecordHome();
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
            foreach (var list in new[] { artifacts, patterns }) foreach (var item in list)
            { item.Grabbed += OnGrabbed; item.Released += OnReleased; }
            if (listenForMenu) MRCore.MenuPressed += TogglePause;
            table = TableAnchor.Current; if (table != null) table.Moved += PauseForTable;
        }
        void OnDisable()
        {
            StopAllCoroutines(); attempts.Clear(); handled.Clear();
            RestoreScale();
            if (!wired) return; wired = false;
            foreach (var layer in layers) { layer.Accepted -= OnLayerAccepted; layer.Rejected -= OnRejected; }
            patternSocket.Accepted -= OnPatternAccepted; patternSocket.Rejected -= OnRejected;
            foreach (var list in new[] { artifacts, patterns }) foreach (var item in list)
            { item.Grabbed -= OnGrabbed; item.Released -= OnReleased; }
            MRCore.MenuPressed -= TogglePause; if (table != null) table.Moved -= PauseForTable;
            Rule.SetPaused(true); GateInteractions();
        }
        void Update() { if (!initialized) return; AdvanceClock(); Publish(); }
        void LateUpdate() { if (pendingGate) { pendingGate = false; GateInteractions(); } }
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
            handled.Add(item);
            var answer = Rule.Place(ArtifactIndex(item), Array.IndexOf(layers, socket) + 1);
            if (answer == StrataAnswer.Correct) item.LockAt(socket.Socket.attachTransform);
            Respond(answer, item); Publish();
        }
        void OnPatternAccepted(XRSnapSocket socket, XRGrabbable item)
        {
            if (!InputReady(StrataPhase.Patterns)) return;
            handled.Add(item);
            var answer = Rule.Match(PatternIndex(item));
            if (answer == StrataAnswer.Correct) item.LockAt(socket.Socket.attachTransform);
            Respond(answer, item); Publish();
        }
        void OnRejected(XRSnapSocket socket, XRGrabbable item)
        {
            if (attempts.ContainsKey(item) && handled.Contains(item)) return;
            StrataAnswer answer = StrataAnswer.Ignored;
            if (socket == patternSocket && InputReady(StrataPhase.Patterns)) answer = Rule.Match(PatternIndex(item));
            else if (socket != patternSocket && InputReady(StrataPhase.Layers)) answer = Rule.Place(ArtifactIndex(item), Array.IndexOf(layers, socket) + 1);
            if (answer != StrataAnswer.Ignored) handled.Add(item);
            Respond(answer, item); Publish();
        }
        void OnGrabbed(XRGrabbable item) { attempts[item] = ++nextAttempt; handled.Remove(item); }
        void OnReleased(XRGrabbable item)
        {
            if (!isActiveAndEnabled || transitioning || !Rule.IsRunning ||
                (Rule.Phase != StrataPhase.Layers && Rule.Phase != StrataPhase.Patterns) || !attempts.TryGetValue(item, out int attempt)) return;
            StartCoroutine(CheckUnplaced(item, attempt, Rule.Phase));
        }
        IEnumerator CheckUnplaced(XRGrabbable item, int attempt, StrataPhase phase)
        {
            // 畫面幀不等於物理幀：先等接觸更新，再讓XRI處理放開後的選取交接。
            // 交接窗須早於共用XRGrabbable的0.15秒自動回位，不移動或放寬吸附區。
            double releasedAt = Time.unscaledTimeAsDouble;
            yield return new WaitForFixedUpdate();
            do
            {
                yield return null;
                if (item == null || handled.Contains(item) || item.IsHeld || item.IsLocked ||
                    !attempts.TryGetValue(item, out int token) || token != attempt || Rule.Phase != phase) yield break;
            } while (Time.unscaledTimeAsDouble - releasedAt < .12);
            if (item == null || !attempts.TryGetValue(item, out int current) || current != attempt ||
                handled.Contains(item) || item.IsHeld || item.IsLocked || !InputReady(phase)) yield break;
            handled.Add(item);
            Respond(Rule.DropOutside(), item, "未放入框內，請再試一次。"); Publish();
        }
        void Respond(StrataAnswer answer, XRGrabbable item, string message = null)
        {
            if (answer == StrataAnswer.Ignored) return;
            int artifact = ArtifactIndex(item), pattern = PatternIndex(item);
            FeedbackDuration = artifact >= 0 && answer == StrataAnswer.Correct ? 2f
                : item == null && Rule.Phase == StrataPhase.Observation ? 4f
                : Rule.Phase == StrataPhase.PatternReveal ? .9f : 1.5f;
            FeedbackMessage = message ?? (answer == StrataAnswer.Wrong
                ? artifact >= 0 ? "地層不符，請再試一次。" : "答錯了，請再試一次。"
                : artifact >= 0 ? content.Card(artifact).Title + "已歸層！"
                : pattern >= 0 ? content.PatternName(pattern) + "配對正確！" : "回答正確！");
            if (item != null) Haptics.Play(item.LastHolder, answer == StrataAnswer.Correct ? HapticPreset.Correct : HapticPreset.Wrong);
            Feedback?.Invoke(answer, item != null ? item.transform.position : transform.position);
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
            var answer = Rule.Observe(correct); Respond(answer, null); Publish(); return answer;
        }
        public void TogglePause()
        {
            if (Rule == null) return;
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
                for (int slot = 0; slot < 3; slot++)
                {
                    var item = patterns[Rule.OptionAt(slot)]; item.ResetToHome();
                    var pos = item.transform.localPosition; pos.x = (slot - 1) * .27f;
                    item.transform.localPosition = pos; item.RecordHome();
                }
                patternSocket.ResetSocket();
            }
            if (Rule.LastPattern >= 0) completedPatterns[Rule.LastPattern].SetActive(true);
            pendingGate = true; Updated?.Invoke();
        }
        void GateInteractions()
        {
            bool active = isActiveAndEnabled && !HasExited && !transitioning;
            bool first = active && Rule.Phase == StrataPhase.Layers;
            bool second = active && Rule.Phase == StrataPhase.Patterns;
            foreach (var item in artifacts) item.SetGrabEnabled(first);
            foreach (var item in patterns) item.SetGrabEnabled(second);
            foreach (var socket in layers) socket.Socket.enabled = first && (Array.IndexOf(layers, socket) == 3 || !Rule.IsPlaced(Array.IndexOf(layers, socket)));
            patternSocket.Socket.enabled = second;
            bool showPatterns = Rule.PatternCount > 0 || boundQuestion >= 0;
            layerRoot.SetActive(!showPatterns);
            patternRoot.SetActive(showPatterns);
        }
    }
}
