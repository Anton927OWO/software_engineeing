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
        [SerializeField] private Vector3 panelPosition = new Vector3(0, .20f, .25f);
        WorldPanel panel;
        DigChallengeState? shownState;
        string notice = "", lastTitle, lastBody;
        float noticeUntil;
        bool auxiliaryPage;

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
            if (notice.Length == 0 || Time.unscaledTime < noticeUntil) return;
            notice = "";
            Refresh();
        }

        public void BeginPlay() => flow.BeginPlay();
        public void TogglePause() => flow.TogglePause();
        public void Retry() => flow.Retry();
        public void Continue() => flow.Continue();

        public void ShowKnowledge(int index) => ShowKnowledgePage(index, 0);

        void ShowKnowledgePage(int index, int page)
        {
            if (panel == null || flow.Result == null || flow.HasExited || index < 0 || index >= flow.Knowledge.Count) return;
            var card = flow.Knowledge.Get(index);
            var pages = DigXRText.Pages(card.Body);
            if (page < 0 || page >= pages.Length) return;
            auxiliaryPage = true;
            panel.ClearButtons();
            SetText($"{card.Title}｜{page + 1}/{pages.Length}", pages[page]);
            if (page > 0) panel.AddButton("上一頁", () => ShowKnowledgePage(index, page - 1));
            else if (index > 0) panel.AddButton("前一文物", () => ShowKnowledge(index - 1));
            if (page + 1 < pages.Length) panel.AddButton("下一頁", () => ShowKnowledgePage(index, page + 1));
            else if (index + 1 < flow.Knowledge.Count) panel.AddButton("下一文物", () => ShowKnowledge(index + 1));
            panel.AddButton("資料來源", () => ShowSource(index, page, 0));
            panel.AddButton("返回結算", BackToResult);
        }

        void ShowSource(int artifact, int bodyPage, int sourcePage)
        {
            var card = flow.Knowledge.Get(artifact);
            var pages = DigXRText.Pages(card.Source);
            panel.ClearButtons();
            SetText(card.Title + "｜資料來源", pages[sourcePage]);
            if (sourcePage > 0) panel.AddButton("上一頁", () => ShowSource(artifact, bodyPage, sourcePage - 1));
            if (sourcePage + 1 < pages.Length) panel.AddButton("下一頁", () => ShowSource(artifact, bodyPage, sourcePage + 1));
            panel.AddButton("返回知識卡", () => ShowKnowledgePage(artifact, bodyPage));
        }

        public void ShowScoreDetails()
        {
            if (panel == null || flow.Result == null || flow.HasExited) return;
            auxiliaryPage = true;
            panel.ClearButtons();
            SetText("得分明細", DigXRText.ScoreDetails(flow.Result.Score));
            panel.AddButton("返回結算", BackToResult);
        }

        void BackToResult()
        {
            auxiliaryPage = false;
            shownState = null;
            Refresh();
        }

        void OnFeedback(int zone, DigBrushFeedback feedback)
        {
            if ((feedback & DigBrushFeedback.Damage) != 0) notice = "文物受損！請放慢刷動";
            else if ((feedback & DigBrushFeedback.Completed) != 0) notice = flow.Knowledge.Get(zone).Title + "清理完成！";
            else if ((feedback & DigBrushFeedback.Warning) != 0) notice = "刷得太快了，請放慢";
            else if ((feedback & DigBrushFeedback.Deep) != 0) notice = "刷頭壓得太深，請稍微抬高";
            else notice = "發現文物，請小心清理";
            noticeUntil = Time.unscaledTime + 2;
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
                    panel.AddButton("文物知識", () => ShowKnowledge(0));
                    panel.AddButton("得分明細", ShowScoreDetails);
                    panel.AddButton("再試一次", Retry);
                    panel.AddButton("繼續", Continue);
                }
            }
            if (rule.State == DigChallengeState.Ready)
            {
                double limit = LevelSession.Current != null ? LevelSession.Current.TimeLimit : rule.RemainingTime;
                SetText("考古小隊｜淺土盤清理", $"握把鍵拿刷子，讓刷毛貼近土面來回刷。\n三件各清理至 70%，共用 {Math.Ceiling(limit)} 秒。\n快刷先警告，持續快刷才損傷；深壓只提醒。\nEsc 暫停；按住 R 重新擺桌，調整後再繼續。");
            }
            else if (rule.State == DigChallengeState.Paused)
                SetText("已暫停", "倒數、清土、損傷及音樂均已暫停。\n調整桌面後，按「繼續清理」再拿起刷子。\n離開本關會以未通關結果繼續旅程。");
            else if (rule.HasEnded)
            {
                var result = flow.Result;
                string title = rule.State == DigChallengeState.Succeeded ? "三件文物清理完成！"
                    : rule.State == DigChallengeState.TimedOut ? "時間到，清理未完成"
                    : rule.State == DigChallengeState.DamagedOut ? "文物損傷達到上限" : "本關已結束";
                string reward = result.Reward != ArtifactId.None ? LevelCatalog.GetArtifactName(result.Reward) : "—";
                SetText(title, $"清理 {result.FoundCount}/3　損傷 {result.DamageCount}/3\n剩餘 {Math.Ceiling(result.RemainingTime)} 秒　得分 {result.Score.Total}\n本關文物：{reward}（由共用系統處理）\n可查看知識卡與明細、重試或繼續。");
            }
            else
            {
                string title = notice.Length > 0 ? notice : "考古小隊｜來回輕刷土面";
                for (int i = 0; i < 3; i++)
                    if (rule.IsDeep(i)) title = "刷頭壓得太深，請稍微抬高";
                    else if (rule.IsWarning(i)) title = "刷得太快了，請放慢";
                string body = $"剩餘 {Math.Ceiling(rule.RemainingTime)} 秒　損傷 {rule.DamageCount}/3";
                for (int i = 0; i < 3; i++)
                    body += $"\n{flow.Knowledge.Get(i).Title}　{(rule.IsCompleted(i) ? "完成" : Math.Floor(rule.GetGrid(i).RevealedRatio * 100) + "% / 70%")}";
                SetText(title, body);
            }
        }

        void SetText(string title, string body)
        {
            if (title == lastTitle && body == lastBody) return;
            lastTitle = title; lastBody = body;
            panel.SetText(title, body);
        }
    }
}
