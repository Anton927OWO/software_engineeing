using System;
using System.Collections.Generic;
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
        readonly List<RectTransform> actionButtons = new List<RectTransform>();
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
            if (actionButtons.Count == 3 && actionButtons[2] != null)
            {
                var lastButton = actionButtons[2];
                var row = (RectTransform)lastButton.parent;
                LayoutRebuilder.ForceRebuildLayoutImmediate(row);
                var position = lastButton.anchoredPosition;
                position.x = row.rect.width * .5f;
                lastButton.anchoredPosition = position;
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
            lastTitle = title; lastBody = body;
            // 沿用2D的森林綠標題、木褐內文與米色底；僅作用於本關面板實例。
            bool pattern = controller.Rule != null && (controller.Rule.Phase == StrataPhase.Patterns || controller.Rule.Phase == StrataPhase.PatternReveal);
            string heading = pattern
                ? "<mark=#315D46><color=#FFF4D8><b>" + title + "</b></color></mark>"
                : "<color=#203D32><b>" + title + "</b></color>";
            panel.SetText(heading, "<color=#59412E>" + body + "</color>");
        }
        void Action(string label, Action callback)
        {
            var button = panel.AddButton(label, callback);
            actionButtons.Add((RectTransform)button.transform);
        }
        void ClearActions()
        {
            actionButtons.Clear();
            panel.ClearButtons();
        }
        void Navigate(string label, Action callback) => Action(label, () => { controller.NotifyPanelAction(); callback(); });
        public void ShowKnowledge(int index)
        {
            if (panel == null || controller.Result == null || !controller.Result.Cleared || controller.HasExited || index < 0 || index >= 3) return;
            var card = controller.Content.Card(index);
            auxiliary = true; ClearActions();
            string body = card.Body;
            if (index == 2 && !string.IsNullOrEmpty(controller.Content.PatternNotice) && !body.Contains(controller.Content.PatternNotice)) body += "\n紋樣僅供教學示意，非官方文物照片或特定文物的精確復刻，亦非文化歸屬依據。";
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
            { ClearActions(); Text(controller.Result.IsTestRun ? "單關測試結束" : "返回地圖", controller.Result.IsTestRun ? "測試已結束，可停止 Play。" : "本關已結束，返回地圖。"); return; }
            if (auxiliary) return;
            if (shown != r.Phase)
            {
                shown = r.Phase; ClearActions();
                if (r.Phase != StrataPhase.Layers) layerHint = false;
                if (r.Phase == StrataPhase.Ready) Action("開始挑戰", () => controller.BeginPlay());
                else if (r.Phase == StrataPhase.Succeeded) { ShowKnowledge(0); return; }
                else if (r.Phase == StrataPhase.Paused)
                { Action("繼續遊戲", () => controller.SetPaused(false)); Action("再試一次", () => controller.Retry()); Action("離開本關", () => controller.AbandonAndContinue()); }
                else if (r.HasEnded)
                { Action("再試一次", () => controller.Retry()); Action("繼續", () => controller.Continue()); }
                else
                {
                    if (r.Phase == StrataPhase.Observation)
                    { Action("缺乏明顯的人類活動痕跡", () => controller.AnswerObservation(true)); Action("絕對不可能有文物", () => controller.AnswerObservation(false)); }
                    if (r.Phase == StrataPhase.Layers) Navigate(layerHint ? "收起提示" : "地層提示", ToggleHint);
                    Action("暫停", () => controller.SetPaused(true));
                }
            }
            string status = $"<b><color=#203D32>剩餘 {Math.Ceiling(r.RemainingTime)} 秒</color></b>　失誤 {r.Mistakes}";
            string title = notice.Length > 0 ? "<b><color=" + (correctNotice ? "#315D46" : "#A4372E") + ">" + notice + "</color></b>" : "地層解碼";
            if (r.Phase == StrataPhase.Ready)
                Text("地層解碼", $"將文物放入對應地層，完成觀察題。\n再依名稱與提示，配對三種紋飾。\n兩階段共用 {Math.Ceiling(r.RemainingTime)} 秒，放錯會記錄失誤。\n握把按一下拿起，再按一下放下。");
            else if (r.Phase == StrataPhase.Paused) Text("遊戲暫停", "準備好後，繼續挑戰吧！\n離開本關將以未通關結束。");
            else if (r.HasEnded)
                Text(r.Phase == StrataPhase.TimedOut ? "時間到" : "本關已結束", $"文物歸層 {r.LayerCount}/3　紋飾配對 {r.PatternCount}/3\n失誤 {r.Mistakes}\n再挑戰一次，或繼續旅程。");
            else if (r.Phase == StrataPhase.Layers)
            {
                string body = status;
                if (layerHint)
                    for (int i = 0; i < 3; i++) body += "\n" + controller.Content.Card(i).Title + " → " + new[] { "表土層", "堆積土層", "舊社文化層" }[i];
                Text(layerHint ? "地層提示" : notice.Length > 0 ? title : "文物歸層", body);
            }
            else if (r.Phase == StrataPhase.Observation) Text(notice.Length > 0 ? title : "生土層觀察", status + "\n生土層未發現文物，可能代表什麼？");
            else if (r.Phase == StrataPhase.PatternReveal) Text(controller.Content.PatternName(r.LastPattern) + "｜配對正確", status + $"\n完成 {r.PatternCount}/3\n接著觀察下一題。");
            else Text(controller.Content.PatternName(r.Question), status + $"\n題目 {r.PatternCount + 1}/3\n<b><color=#785538>{controller.Content.Hint(r.Question)}</color></b>\n" + (notice.Length > 0 ? title : "將相同紋飾放入配對槽。"));
        }
    }
}
