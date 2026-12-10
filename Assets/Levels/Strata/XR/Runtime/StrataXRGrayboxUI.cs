using System;
using TrackingNIU.XR;
using UnityEngine;
using UnityEngine.UI;
namespace XunJiYiDa.Levels.Strata.XR
{
    /// <summary>本關暫用WorldPanel；正式面板可接Controller，不改規則。</summary>
    [DefaultExecutionOrder(200)]
    public sealed class StrataXRGrayboxUI : MonoBehaviour
    {
        [SerializeField] private StrataXRController controller;
        [SerializeField] private StrataXRKnowledgeIllustration illustration;
        [SerializeField] private Vector3 panelPosition = new Vector3(.46f, .08f, .10f);
        [SerializeField] private Vector3 patternPanelPosition = new Vector3(0, .16f, .30f);
        [SerializeField, Range(.3f, 1)] private float hudScale = .70f;
        [SerializeField, Range(.4f, 1.2f)] private float menuDistance = .58f;
        [SerializeField, Range(.5f, 1)] private float menuScale = .8f;
        // 進入遊玩階段時，以水平視線定位一次；之後固定，不追頭遮擋操作。
        [SerializeField] private Vector3 hudViewOffset = new Vector3(.32f, .06f, .65f);
        bool hudPlaced;
        Vector3 hudCenter;
        Quaternion hudRotation;
        RectTransform pauseButton;
        WorldPanel panel;
        StrataPhase? shown, placedMenu;
        bool auxiliary, layerHint, correctNotice;
        string notice = "", lastTitle, lastBody;
        float noticeLeft;
        Vector3 baseScale, menuCenter;
        Quaternion menuRotation;
        public WorldPanel Panel => panel;
        void OnEnable() { controller.Updated += Refresh; controller.Feedback += OnFeedback; }
        void OnDisable() { controller.Updated -= Refresh; controller.Feedback -= OnFeedback; }
        void Start()
        {
            panel = WorldPanel.Create(transform, panelPosition);
            if (panel != null) { panel.FaceHead = false; baseScale = panel.transform.localScale; }
            Refresh();
        }
        void Update()
        {
            if (controller.Rule == null || !controller.Rule.IsRunning || noticeLeft <= 0) return;
            noticeLeft = Mathf.Max(0, noticeLeft - Time.unscaledDeltaTime);
            if (noticeLeft <= 0) { notice = ""; Refresh(); }
        }
        void LateUpdate()
        {
            if (panel == null || controller.Rule == null) return;
            if (controller.Rule.Phase == StrataPhase.Observation && pauseButton != null)
            {
                var row = (RectTransform)pauseButton.parent;
                LayoutRebuilder.ForceRebuildLayoutImmediate(row);
                var position = pauseButton.anchoredPosition;
                position.x = row.rect.width * .5f;
                pauseButton.anchoredPosition = position;
            }
            var phase = controller.Rule.Phase;
            bool layers = phase == StrataPhase.Layers;
            bool patterns = phase == StrataPhase.Patterns || phase == StrataPhase.PatternReveal;
            if (layers || patterns)
            {
                placedMenu = null;
                var hudCore = MRCore.Instance;
                if (hudCore == null || hudCore.Head == null || hudCore.Table == null ||
                    hudCore.Head.position.y <= hudCore.Table.transform.position.y + .15f)
                { panel.Hide(); return; }
                if (!hudPlaced)
                {
                    var forward = Vector3.ProjectOnPlane(hudCore.Head.forward, Vector3.up);
                    if (forward.sqrMagnitude < .001f) forward = hudCore.Table.transform.forward;
                    forward.Normalize();
                    var right = Vector3.Cross(Vector3.up, forward);
                    hudCenter = hudCore.Head.position + forward * hudViewOffset.z + right * hudViewOffset.x + Vector3.up * hudViewOffset.y;
                    hudRotation = Quaternion.LookRotation((hudCenter - hudCore.Head.position).normalized, Vector3.up);
                    hudPlaced = true;
                }
                panel.Show();
                panel.transform.localScale = baseScale * hudScale;
                panel.transform.rotation = hudRotation;
                panel.transform.position = hudCenter - panel.transform.up * (((RectTransform)panel.transform).rect.height * panel.transform.lossyScale.y * .5f);
                return;
            }
            hudPlaced = false;
            var core = MRCore.Instance;
            if (core == null || core.Head == null || core.Table == null || core.Head.position.y <= core.Table.transform.position.y + .15f)
            { panel.Hide(); return; }
            if (placedMenu != phase)
            {
                var forward = Vector3.ProjectOnPlane(core.Head.forward, Vector3.up);
                if (forward.sqrMagnitude < .001f) forward = core.Table.transform.forward;
                forward.Normalize();
                menuCenter = core.Head.position + forward * menuDistance - Vector3.up * .03f;
                menuRotation = Quaternion.LookRotation(forward, Vector3.up);
                placedMenu = phase;
            }
            panel.Show(); panel.transform.localScale = baseScale * menuScale;
            panel.transform.rotation = menuRotation;
            panel.transform.position = menuCenter - panel.transform.up * (((RectTransform)panel.transform).rect.height * panel.transform.lossyScale.y * .5f);
            if (illustration != null) illustration.AlignTo((RectTransform)panel.transform);
        }
        void OnFeedback(StrataAnswer answer, Vector3 position)
        { notice = controller.FeedbackMessage; correctNotice = answer == StrataAnswer.Correct; noticeLeft = controller.FeedbackDuration; }
        void Text(string title, string body)
        {
            if (illustration != null) illustration.Show(null);
            if (title == lastTitle && body == lastBody) return;
            lastTitle = title; lastBody = body; panel.SetText(title, body);
        }
        void Action(string label, Action callback)
        {
            var button = panel.AddButton(label, callback);
            if (label == "暫停") pauseButton = (RectTransform)button.transform;
        }
        void Navigate(string label, Action callback) => Action(label, () => { controller.NotifyPanelAction(); callback(); });
        public void ShowKnowledge(int index)
        {
            if (panel == null || controller.Result == null || !controller.Result.Cleared || controller.HasExited || index < 0 || index >= 3) return;
            var card = controller.Content.Card(index);
            auxiliary = true; panel.ClearButtons();
            string body = card.Body;
            if (index == 2 && !string.IsNullOrEmpty(controller.Content.PatternNotice) && !body.Contains(controller.Content.PatternNotice)) body += "\n" + controller.Content.PatternNotice;
            Text($"{card.Title}｜{index + 1}/3", body);
            if (illustration != null) illustration.Show(card.Image);
            if (index > 0) Navigate("上一頁", () => ShowKnowledge(index - 1));
            if (index < 2) Navigate("下一頁", () => ShowKnowledge(index + 1));
            else Action("完成關卡", () => controller.Continue());
        }
        void ToggleHint() { layerHint = !layerHint; shown = null; Refresh(); }
        void Refresh()
        {
            if (panel == null || controller.Rule == null) return;
            var r = controller.Rule;
            if (controller.HasExited)
            { panel.ClearButtons(); Text(controller.Result.IsTestRun ? "單關測試結束" : "返回地圖", "本關已完成。\n單關測試可停止 Play 後重新開始。"); return; }
            if (auxiliary) return;
            if (shown != r.Phase)
            {
                shown = r.Phase; panel.ClearButtons();
                if (r.Phase != StrataPhase.Layers) layerHint = false;
                if (r.Phase == StrataPhase.Ready) Action("開始解碼", () => controller.BeginPlay());
                else if (r.Phase == StrataPhase.Succeeded) { ShowKnowledge(0); return; }
                else if (r.Phase == StrataPhase.Paused)
                { Action("繼續解碼", () => controller.SetPaused(false)); Action("重試", () => controller.Retry()); Action("離開本關", () => controller.AbandonAndContinue()); }
                else if (r.HasEnded)
                { Action("再試一次", () => controller.Retry()); Action("繼續", () => controller.Continue()); }
                else
                {
                    if (r.Phase == StrataPhase.Observation)
                    { Action("缺乏明顯人類活動痕跡", () => controller.AnswerObservation(true)); Action("絕對不可能有文物", () => controller.AnswerObservation(false)); }
                    if (r.Phase == StrataPhase.Layers) Navigate(layerHint ? "收起提示" : "地層提示", ToggleHint);
                    Action("暫停", () => controller.SetPaused(true));
                }
            }
            string status = $"剩餘 {Math.Ceiling(r.RemainingTime)} 秒　失誤 {r.Mistakes}";
            string title = notice.Length > 0 ? "<b><color=" + (correctNotice ? "#18364B" : "#A4372E") + ">" + notice + "</color></b>" : "地層解碼";
            if (r.Phase == StrataPhase.Ready)
                Text("地層解碼", $"{Math.Ceiling(r.RemainingTime)} 秒內完成地層與紋飾解碼。\n側邊握把按一下拿起，再按一下放下。\n先將三件文物歸層，再回答生土層觀察題。\n接著配對三種紋飾；左手選單可暫停。");
            else if (r.Phase == StrataPhase.Paused) Text("解碼暫停", "挑戰已暫停，時間不會減少。\n按「繼續解碼」，再拿起物件繼續挑戰。\n離開本關會以未通關結果繼續旅程。");
            else if (r.HasEnded)
                Text(r.Phase == StrataPhase.TimedOut ? "時間到，解碼未完成" : "本關已結束", $"文物歸層 {r.LayerCount}/3　紋飾配對 {r.PatternCount}/3\n失誤 {r.Mistakes}\n可以再試一次，或繼續旅程。\n成績將於最後統一結算。");
            else if (r.Phase == StrataPhase.Layers)
            {
                string body = status;
                if (layerHint)
                    for (int i = 0; i < 3; i++) body += "\n" + controller.Content.Card(i).Title + " → " + new[] { "表土層", "堆積土層", "舊社文化層" }[i];
                Text(layerHint ? "地層提示｜倒數繼續" : title + "｜文物歸位", body);
            }
            else if (r.Phase == StrataPhase.Observation) Text(title + "｜生土層觀察", status + "\n生土層未發現文物，可能代表什麼？\n請選擇下方的觀察解釋。");
            else if (r.Phase == StrataPhase.PatternReveal) Text("配對正確｜觀察完成紋樣", status + $"\n紋飾配對 {r.PatternCount}/3\n{controller.Content.PatternName(r.LastPattern)}\n稍後自動進入下一題，倒數繼續。");
            else Text(title + "｜紋飾配對", status + $"\n題目 {r.PatternCount + 1}/3：{controller.Content.PatternName(r.Question)}\n{controller.Content.Hint(r.Question)}\n拿起符合的紋飾片，放到配對槽。");
        }
    }
}
