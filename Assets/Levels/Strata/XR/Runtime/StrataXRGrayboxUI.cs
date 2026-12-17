using System;
using TrackingNIU.XR;
using UnityEngine;
namespace XunJiYiDa.Levels.Strata.XR
{
    /// <summary>本關的面板流程；正式面板可接 Controller，不改規則。面板固定在探坑後上方，不跟著頭轉。</summary>
    [DefaultExecutionOrder(200)]
    public sealed class StrataXRGrayboxUI : MonoBehaviour
    {
        const string Title = "地層解碼";
        [SerializeField] private StrataXRController controller;
        [SerializeField] private ArtifactExhibit exhibit;
        [SerializeField, Tooltip("面板下緣中心，相對桌面的公尺座標")] private Vector3 panelPosition = new Vector3(0, .165f, .30f);
        [SerializeField, Range(.4f, 1.2f)] private float panelScale = .8f;
        [SerializeField, Tooltip("過關後展示文物的位置")] private Vector3 exhibitPosition = new Vector3(0, .145f, 0);
        WorldPanel panel;
        StrataPhase? shown;
        int exhibitPage = -1;
        string lastTitle, lastBody;
        public WorldPanel Panel => panel;
        void OnEnable() => controller.Updated += Refresh;
        void OnDisable() => controller.Updated -= Refresh;
        void Start()
        {
            panel = WorldPanel.Create(transform, panelPosition);
            if (panel != null) { panel.FaceHead = false; panel.transform.localScale *= panelScale; }
            Refresh();
        }
        void Text(string title, string body)
        {
            if (title == lastTitle && body == lastBody) return;
            lastTitle = title; lastBody = body;
            panel.SetText(title, body);
        }
        void Navigate(string label, Action callback) => panel.AddButton(label, () => { controller.NotifyPanelAction(); callback(); });

        /// <summary>過關後逐件展示文物，文物與說明同時在正前方。</summary>
        public void ShowKnowledge(int index)
        {
            if (panel == null || controller.Result == null || !controller.Result.Cleared || controller.HasExited || index < 0 || index >= 3) return;
            exhibitPage = index;
            panel.ClearButtons();
            Text($"{controller.Content.Card(index).Title}　{index + 1}／3", controller.Content.ExhibitText(index));
            if (index > 0) Navigate("上一頁", () => ShowKnowledge(index - 1));
            if (index < 2) Navigate("下一頁", () => ShowKnowledge(index + 1));
            else Navigate("看分數", ShowScore);
            if (exhibit == null) return;
            var viewer = MRCore.Instance != null && MRCore.Instance.Head != null
                ? MRCore.Instance.Head.position : transform.TransformPoint(new Vector3(0, .4f, -.5f));
            exhibit.Show(index, transform.TransformPoint(exhibitPosition), viewer);
        }
        /// <summary>文物都看完後才顯示得分，再離開本關。</summary>
        void ShowScore()
        {
            if (exhibit != null) exhibit.Hide();
            panel.ClearButtons();
            Text("通關", $"本關得分 {controller.Result.Score.Total} 分");
            panel.AddButton("繼續", () => controller.Continue());
            Navigate("再看文物", () => ShowKnowledge(0));
        }
        void Refresh()
        {
            if (panel == null || controller.Rule == null) return;
            var rule = controller.Rule;
            // 正在載入下一個場景，面板先收起來；單關測試沒有下一個場景，所以留著說明。
            if (controller.HasExited && !controller.Result.IsTestRun) { panel.Hide(); return; }
            if (controller.HasExited)
            {
                panel.ClearButtons(); if (exhibit != null) exhibit.Hide();
                Text("單關測試結束", "可以停止 Play。");
                return;
            }
            if (exhibitPage >= 0) return;
            if (shown != rule.Phase) { shown = rule.Phase; panel.ClearButtons(); AddButtons(rule); }
            Text(Header(rule), Body(rule));
        }
        void AddButtons(StrataChallengeRule rule)
        {
            switch (rule.Phase)
            {
                case StrataPhase.Ready: panel.AddButton("開始", () => controller.BeginPlay()); return;
                case StrataPhase.Paused:
                    panel.AddButton("繼續遊戲", () => controller.SetPaused(false));
                    panel.AddButton("重試", () => controller.Retry());
                    panel.AddButton("離開關卡", () => controller.AbandonAndContinue());
                    return;
                case StrataPhase.Succeeded:
                    if (exhibit != null) exhibit.HideLevel();
                    Navigate("查看文物", () => ShowKnowledge(0));
                    return;
                case StrataPhase.TimedOut:
                case StrataPhase.Abandoned:
                    panel.AddButton("再玩一次", () => controller.Retry());
                    panel.AddButton("繼續", () => controller.Continue());
                    return;
                case StrataPhase.Observation:
                    panel.AddButton("缺乏明顯的人類活動", () => controller.AnswerObservation(true));
                    panel.AddButton("絕對不可能有文物", () => controller.AnswerObservation(false));
                    return;
                case StrataPhase.ObservationReveal: panel.AddButton("修復陶片", () => controller.Next()); break;
                case StrataPhase.PatternReveal: panel.AddButton(rule.PatternCount == 3 ? "完成修復" : "下一塊", () => controller.Next()); break;
            }
            // 三塊都修好就算完成，不再需要暫停。
            if (!controller.IsRepaired) panel.AddButton("暫停", () => controller.SetPaused(true));
        }
        string Header(StrataChallengeRule rule)
        {
            switch (rule.Phase)
            {
                case StrataPhase.Ready: return Title;
                case StrataPhase.Paused: return "暫停";
                case StrataPhase.Succeeded: return "解碼成功！";
                case StrataPhase.TimedOut: return "時間到";
                case StrataPhase.Abandoned: return "關卡結束";
            }
            bool repairing = rule.Phase == StrataPhase.Patterns || rule.Phase == StrataPhase.PatternReveal;
            string progress = repairing ? $"修復 {rule.PatternCount}／3" : $"歸層 {rule.LayerCount}／3";
            return $"{Math.Ceiling(rule.RemainingTime)} 秒　失誤 {rule.Mistakes}　｜　{progress}";
        }
        string Body(StrataChallengeRule rule)
        {
            string feedback = controller.FeedbackMessage;
            switch (rule.Phase)
            {
                case StrataPhase.Ready: return "按住側鍵拿起文物，\n放開側鍵放進對應的土層。\n歸層後回答一題，再修復三塊陶片。";
                case StrataPhase.Paused: return "遊戲時間已暫停。";
                case StrataPhase.Succeeded: return "文物都歸位，陶片也修好了！";
                case StrataPhase.TimedOut:
                case StrataPhase.Abandoned:
                    return $"歸層 {rule.LayerCount}／3　修復 {rule.PatternCount}／3\n本關得分 {controller.Result.Score.Total} 分";
                case StrataPhase.Layers: return feedback.Length > 0 ? feedback : "這三件文物，分別屬於哪一層？\n<b>把它們放進對應的土層。</b>";
                case StrataPhase.Observation:
                    const string question = "<b>生土層沒有發現文物，可能代表什麼？</b>";
                    return rule.ObservationMistakes > 0 ? feedback + "\n" + question : question;
                case StrataPhase.Patterns: return feedback.Length > 0 ? feedback : "這塊陶片缺了一段。\n<b>找出紋路接得起來的碎片補上。</b>";
                default: return feedback;
            }
        }
    }
}
