using System;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR
{
    /// <summary>暫用 WorldPanel 呈現 DigXRFlow；正式共用面板可取代此元件，不需重寫規則或 Session 接口。</summary>
    [DefaultExecutionOrder(200)]
    public sealed class DigXRGrayboxUI : MonoBehaviour
    {
        [SerializeField] private DigXRFlow flow;
        [SerializeField] private DigXRKnowledgeIllustration illustration;
        [SerializeField] private Vector3 panelPosition = new Vector3(0, .035f, .31f);
        [SerializeField] private Vector3 panelRotation = new Vector3(60, 0, 0);
        [SerializeField, Range(.3f, 1)] private float panelScale = .75f;
        [SerializeField] private Vector3 hudPosition = new Vector3(0, .16f, .30f);
        [SerializeField] private Vector3 hudRotation = new Vector3(20, 0, 0);
        [SerializeField, Range(.6f, 1.5f)] private float introductionDistance = .65f;
        [SerializeField, Range(.6f, 1.2f)] private float introductionScale = .8f;
        WorldPanel panel;
        Vector3 basePanelScale, introductionCenter;
        Quaternion introductionRotation;
        bool introductionPlaced;
        DigChallengeState? shownState;
        string lastTitle, lastBody;
        readonly DigXRNotice notices = new DigXRNotice();
        readonly float[] completionFlashUntil = new float[3];
        bool auxiliaryPage;
        float successPanelAt = float.NaN;

        public WorldPanel Panel => panel;
        public DigXRFlow Flow => flow;

        void OnEnable()
        {
            if (flow == null) return;
            flow.Updated += Refresh;
            flow.Feedback += OnFeedback;
            if (panel != null) Refresh();
        }

        void Start()
        {
            panel = WorldPanel.Create(transform, panelPosition);
            if (panel != null)
            {
                panel.FaceHead = false;
                basePanelScale = panel.transform.localScale;
                panel.transform.localRotation = Quaternion.Euler(panelRotation);
                panel.transform.localScale *= panelScale;
            }
            Refresh();
        }

        void OnDisable()
        {
            if (flow == null) return;
            flow.Updated -= Refresh;
            flow.Feedback -= OnFeedback;
        }

        void Update()
        {
            if (flow.Rule == null) return;
            bool warning = false, deep = false;
            for (int i = 0; i < 3; i++) { warning |= flow.Rule.IsWarning(i); deep |= flow.Rule.IsDeep(i); }
            notices.Tick(Time.unscaledDeltaTime, flow.Rule.State == DigChallengeState.Playing, warning, deep);
            Refresh();
        }

        void LateUpdate()
        {
            if (panel == null || flow.Rule == null) return;
            if (flow.Rule.State == DigChallengeState.Ready)
            {
                var core = MRCore.Instance;
                if (!introductionPlaced)
                {
                    if (core == null || core.Head == null || core.Table == null ||
                        core.Head.position.y <= core.Table.transform.position.y + .15f) { panel.Hide(); return; }
                    var forward = core.Head.forward; forward.y = 0;
                    if (forward.sqrMagnitude < .001f) forward = core.Table.transform.forward;
                    forward.Normalize();
                    introductionCenter = core.Head.position + forward * introductionDistance - Vector3.up * .04f;
                    introductionRotation = Quaternion.LookRotation(forward, Vector3.up);
                    introductionPlaced = true;
                }
                panel.Show();
                panel.transform.localScale = basePanelScale * introductionScale;
                panel.transform.rotation = introductionRotation;
                float height = ((RectTransform)panel.transform).rect.height * panel.transform.lossyScale.y;
                panel.transform.position = introductionCenter - panel.transform.up * (height * .5f);
            }
            else
            {
                panel.Show();
                if (flow.Rule.State == DigChallengeState.Playing)
                {
                    // 固定在土層後緣上方中央，位置和朝向不跟隨頭部；整張面板在清刷區之外。
                    panel.transform.localPosition = hudPosition;
                    panel.transform.localRotation = Quaternion.Euler(hudRotation);
                    panel.transform.localScale = basePanelScale * panelScale;
                    return;
                }
                var core = MRCore.Instance;
                if (core == null || core.Head == null) return;
                var forward = Vector3.ProjectOnPlane(core.Head.forward, Vector3.up);
                if (forward.sqrMagnitude < .001f) forward = transform.forward;
                forward.Normalize();
                // 暫停、結算與知識卡回到眼前；這些頁面已停止刷土。
                float pitch = 3;
                var direction = Quaternion.AngleAxis(pitch, Vector3.Cross(Vector3.up, forward)) * forward;
                panel.transform.localScale = basePanelScale * introductionScale;
                panel.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
                float height = ((RectTransform)panel.transform).rect.height * panel.transform.lossyScale.y;
                panel.transform.position = core.Head.position + direction * introductionDistance - panel.transform.up * height * .5f;
            }
            if (illustration != null) illustration.AlignTo((RectTransform)panel.transform);
        }

        public void BeginPlay() => flow.BeginPlay();
        public void TogglePause() => flow.TogglePause();
        public void Retry() => flow.Retry();
        public void Continue() => flow.Continue();

        public void ShowKnowledge(int index) => ShowKnowledgePage(index);

        void ShowKnowledgePage(int index)
        {
            if (panel == null || flow.Result == null || flow.HasExited || index < 0 || index >= flow.Knowledge.Count) return;
            var card = flow.Knowledge.Get(index);
            auxiliaryPage = true;
            panel.ClearButtons();
            SetText($"{card.Title}｜{index + 1}/{flow.Knowledge.Count}", card.Body);
            if (illustration != null) illustration.Show(card.Illustration);
            if (index > 0) ViewButton("上一頁", () => ShowKnowledge(index - 1));
            if (index + 1 < flow.Knowledge.Count) ViewButton("下一頁", () => ShowKnowledge(index + 1));
            else panel.AddButton("完成關卡", Continue);
        }

        void OnFeedback(int zone, DigBrushFeedback feedback)
        {
            notices.Show(flow.Knowledge.Get(zone).Title, feedback);
            if ((feedback & DigBrushFeedback.Completed) != 0)
                completionFlashUntil[zone] = Time.unscaledTime + .8f;
        }

        void Refresh()
        {
            if (panel == null || flow.Rule == null) return;
            if (flow.HasExited)
            {
                panel.ClearButtons();
                SetText(flow.Result.IsTestRun ? "單關測試結束" : "返回地圖", "結果已交給共用系統。\n單關測試可停止 Play 後重新開始。");
                return;
            }
            if (auxiliaryPage) return;
            var rule = flow.Rule;
            if (rule.State == DigChallengeState.Succeeded && shownState != DigChallengeState.Succeeded)
            {
                if (float.IsNaN(successPanelAt))
                {
                    successPanelAt = Time.unscaledTime + .5f;
                    panel.ClearButtons();
                }
                // 保留原有0.5秒過渡，直接閱讀文物知識；得分交給最後統一結算。
                if (Time.unscaledTime < successPanelAt) return;
                shownState = DigChallengeState.Succeeded;
                ShowKnowledge(0);
                return;
            }
            if (shownState != rule.State)
            {
                shownState = rule.State;
                panel.ClearButtons();
                if (rule.State == DigChallengeState.Ready) panel.AddButton("開始清理", BeginPlay);
                else if (rule.State == DigChallengeState.Playing) panel.AddButton("暫停", TogglePause);
                else if (rule.State == DigChallengeState.Paused)
                {
                    panel.AddButton("繼續清理", TogglePause);
                    panel.AddButton("重試", Retry);
                    panel.AddButton("離開本關", () => flow.AbandonAndContinue());
                }
                else
                {
                    panel.AddButton("再試一次", Retry);
                    panel.AddButton("繼續", Continue);
                }
            }
            if (rule.State == DigChallengeState.Ready)
            {
                double limit = LevelSession.Current != null ? LevelSession.Current.TimeLimit : rule.RemainingTime;
                SetText("考古小隊", $"{Math.Ceiling(limit)} 秒內找出 3 件文物。\n輕刷泥土，文物露出 70% 即完成發掘。\n側邊握把按一下拿起刷子，再按一下放下。\n刷得太快會損傷文物；左手選單可暫停。");
            }
            else if (rule.State == DigChallengeState.Paused)
                SetText("考古暫停", "挑戰已暫停，時間不會減少。\n按「繼續清理」，再拿起刷子繼續發掘。\n離開本關會以未通關結果繼續旅程。");
            else if (rule.HasEnded)
            {
                var result = flow.Result;
                string title = rule.State == DigChallengeState.Succeeded ? "考古完成！"
                    : rule.State == DigChallengeState.TimedOut ? "時間到，清理未完成"
                    : rule.State == DigChallengeState.DamagedOut ? "文物損傷達到上限" : "本關已結束";
                SetText(title, $"已發掘 {result.FoundCount}/3 件　損傷 {result.DamageCount}/3\n可以再試一次，或繼續旅程。\n成績將於旅程最後統一結算。");
            }
            else
            {
                string fallback = flow.IsBrushHeld ? "小心清理，輕刷泥土"
                    : flow.IsBrushTargeted ? "已對準刷子｜按握把鍵拿起" : "將手靠近刷柄，或用射線對準刷子";
                bool anyWarning = false, anyDeep = false;
                for (int i = 0; i < 3; i++)
                { anyDeep |= rule.IsDeep(i); anyWarning |= rule.IsWarning(i); }
                string title = notices.Message(anyWarning, anyDeep, fallback);
                if (notices.HasDamage) title = "<color=#A34626>" + title + "</color>";
                else if (anyWarning) title = "<color=#A34A3B>" + title + "</color>";
                else if (!anyDeep && notices.HasCompletion) title = "<b>" + title + "</b>";
                string time = $"剩餘 {Math.Ceiling(rule.RemainingTime)} 秒";
                if (Math.Ceiling(rule.RemainingTime) <= 10) time = "<color=#A34A3B>" + time + "</color>";
                string body = time + $"　損傷 {rule.DamageCount}/3　發掘 {rule.FoundCount}/3";
                for (int i = 0; i < 3; i++)
                {
                    string name = flow.Knowledge.Get(i).Title;
                    if (rule.IsCompleted(i))
                    {
                        string row = $"<b>{name}　已完成發掘（70%達成）</b>";
                        // 只讓該件UI底色亮一下，不染色文物，不反覆閃爍。
                        if (Time.unscaledTime < completionFlashUntil[i]) row = "<mark=#E8CA7B88>" + row + "</mark>";
                        body += "\n" + row;
                    }
                    else body += $"\n{name}　已清理 {Math.Floor(rule.GetGrid(i).RevealedRatio * 100)}% / 70%";
                }
                SetText(title, body);
            }
        }

        void SetText(string title, string body)
        {
            if (illustration != null) illustration.Show(null);
            if (title == lastTitle && body == lastBody) return;
            lastTitle = title; lastBody = body;
            panel.SetText(title, body);
        }

        void ViewButton(string label, Action action) => panel.AddButton(label, () =>
        {
            flow.NotifyPanelAction();
            action();
        });
    }
}
