using System;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;
namespace XunJiYiDa.Levels.Strata.XR
{
    /// <summary>暫用共用 WorldPanel；可停用整個物件，由正式共用面板接管 Controller。</summary>
    [DefaultExecutionOrder(200)]
    public sealed class StrataXRGrayboxUI : MonoBehaviour
    {
        [SerializeField] private StrataXRController controller;
        [SerializeField] private Vector3 panelPosition = new Vector3(0, .36f, .25f);
        WorldPanel panel;
        StrataPhase? shown;
        bool auxiliary;
        string notice = "", lastTitle, lastBody;
        float noticeUntil;
        public WorldPanel Panel => panel;
        void OnEnable() { controller.Updated += Refresh; controller.Feedback += OnFeedback; }
        void OnDisable() { controller.Updated -= Refresh; controller.Feedback -= OnFeedback; }
        void Start() { panel = WorldPanel.Create(transform, panelPosition); Refresh(); }
        void Update() { if (notice.Length > 0 && Time.unscaledTime >= noticeUntil) { notice = ""; Refresh(); } }
        void OnFeedback(StrataAnswer answer, Vector3 position)
        { notice = answer == StrataAnswer.Correct ? "回答正確！" : "答錯了，請再試一次。"; noticeUntil = Time.unscaledTime + 1.5f; }
        void Text(string title, string body)
        { if (title == lastTitle && body == lastBody) return; lastTitle = title; lastBody = body; panel.SetText(title, body); }
        void Action(string name, Action callback) => panel.AddButton(name, callback);
        void Back() { auxiliary = false; shown = null; Refresh(); }
        public void ShowKnowledge(int card) => ShowCard(card, 0);
        void ShowCard(int index, int page)
        {
            if (controller.Result == null || controller.HasExited || index < 0 || index >= 3) return;
            var card = controller.Content.Card(index); var pages = StrataXRText.Pages(card.Body);
            auxiliary = true; panel.ClearButtons(); Text($"{card.Title}｜{page + 1}/{pages.Length}", pages[page]);
            if (page > 0) Action("上一頁", () => ShowCard(index, page - 1));
            else if (index > 0) Action("前一文物", () => ShowKnowledge(index - 1));
            if (page + 1 < pages.Length) Action("下一頁", () => ShowCard(index, page + 1));
            else if (index < 2) Action("下一文物", () => ShowKnowledge(index + 1));
            Action("資料來源", () => ShowSource(card.Title, card.Source, 0, () => ShowCard(index, page)));
            Action("返回結算", Back);
        }
        void ShowSource(string title, string body, int page, Action back)
        {
            var pages = StrataXRText.Pages(body); auxiliary = true; panel.ClearButtons(); Text(title + "｜來源", pages[page]);
            if (page > 0) Action("上一頁", () => ShowSource(title, body, page - 1, back));
            if (page + 1 < pages.Length) Action("下一頁", () => ShowSource(title, body, page + 1, back));
            Action("返回", back);
        }
        public void ShowScore()
        { if (controller.Result == null || controller.HasExited) return; auxiliary = true; panel.ClearButtons(); Text("得分明細", StrataXRText.Score(controller.Result.Score)); Action("返回結算", Back); }
        public void ShowPatternSource()
        { if (controller.Result != null && !controller.HasExited) ShowSource("紋飾教學示意", controller.Content.PatternNotice + "\n" + controller.Content.PatternSource, 0, Back); }
        void Refresh()
        {
            if (panel == null || controller.Rule == null) return;
            var r = controller.Rule;
            if (controller.HasExited) { panel.ClearButtons(); Text(controller.Result.IsTestRun ? "單關測試結束" : "返回地圖", "結果已交給共用系統。\n單關測試可停止 Play 後重新開始。"); return; }
            if (auxiliary) return;
            if (shown != r.Phase)
            {
                shown = r.Phase; panel.ClearButtons();
                if (r.Phase == StrataPhase.Ready) Action("開始解碼", () => controller.BeginPlay());
                else if (r.Phase == StrataPhase.Paused)
                { Action("繼續解碼", () => controller.SetPaused(false)); Action("重試", () => controller.Retry()); Action("離開本關", () => controller.AbandonAndContinue()); }
                else if (r.HasEnded)
                { Action("文物知識", () => ShowKnowledge(0)); Action("得分明細", ShowScore); Action("紋飾來源", ShowPatternSource); Action("再試一次", () => controller.Retry()); Action("繼續", () => controller.Continue()); }
                else
                {
                    if (r.Phase == StrataPhase.Observation)
                    { Action("缺乏明顯人類活動痕跡", () => controller.AnswerObservation(true)); Action("絕對不可能有文物", () => controller.AnswerObservation(false)); }
                    Action("暫停", () => controller.SetPaused(true));
                }
            }
            string status = $"剩餘 {Math.Ceiling(r.RemainingTime)} 秒　失誤 {r.Mistakes}";
            string title = notice.Length > 0 ? notice : "地層解碼";
            if (r.Phase == StrataPhase.Ready)
                Text("地層解碼｜兩階段挑戰", $"握把拿文物，放入對應地層的吸附區。\n三件歸位後回答生土層觀察題。\n再依名稱與提示配對三題平面紋飾片。\n全程共用 {Math.Ceiling(r.RemainingTime)} 秒；選單鍵／Esc 暫停。");
            else if (r.Phase == StrataPhase.Paused) Text("已暫停", "計時、抓取、作答及音樂均已暫停。\n可按住 R 調整桌面，再繼續解碼。\n離開本關會以未通關結果繼續旅程。");
            else if (r.HasEnded)
            {
                var result = controller.Result;
                Text(result.Cleared ? "地層與紋飾解碼完成！" : r.Phase == StrataPhase.TimedOut ? "時間到，解碼未完成" : "本關已結束",
                    $"歸層 {result.Layers}/3　紋飾 {result.Patterns}/3\n失誤 {result.Mistakes}　得分 {result.Score.Total}\n本關文物：{LevelCatalog.GetArtifactName(result.Reward)}\n可查看知識與來源、重試或繼續。");
            }
            else if (r.Phase == StrataPhase.Layers) Text(title + "｜地層歸位", status + $"\n文物歸位 {r.LayerCount}/3\n磚瓦→表土；玻璃珠→堆積土。\n印紋陶片→舊社文化；生土層不放文物。");
            else if (r.Phase == StrataPhase.Observation) Text(title + "｜生土層觀察", status + "\n生土層未發現文物，可能代表什麼？\n請選擇下方的觀察解釋。");
            else if (r.Phase == StrataPhase.PatternReveal) Text("配對正確｜觀察完成紋樣", status + $"\n紋飾配對 {r.PatternCount}/3\n{controller.Content.PatternName(r.LastPattern)}\n稍後自動進入下一題，倒數繼續。");
            else Text(title + "｜紋飾配對", status + $"\n題目 {r.PatternCount + 1}/3：{controller.Content.PatternName(r.Question)}\n{controller.Content.Hint(r.Question)}\n拿起符合的紋飾片，放到配對槽。");
        }
    }
}
