using System;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;
using TeamResult = TrackingNIU.LevelResult;

namespace XunJiYiDa.Levels.Shared.XR
{
    /// <summary>使用團隊的 WorldPanel，四個畫面共用一張可用手把射線操作的 Canvas。</summary>
    public sealed class XRLevelUI : MonoBehaviour
    {
        [SerializeField] private Vector3 panelPosition = new Vector3(0f, 0.06f, 0.25f);

        private enum Page { None, Intro, Hud, Pause, Result }
        private WorldPanel panel;
        private Page page;
        private int revision;
        private string title;
        private string body;
        private Action hudPause;
        private string hudNext;

        public void ShowIntro(LevelContext context, Action onStart, string instructions = "")
        {
            Open(Page.Intro, context.DisplayName, XRIntroPanel.Body(context, instructions));
            Button("開始", onStart);
        }

        public void ShowHud(LevelContext context, float time, int mistakes, string progress,
            string message, Action onPause = null, string nextLabel = null, Action onNext = null)
        {
            var header = XRHud.Title(context, time, mistakes, progress);
            if (page == Page.Hud && hudPause == onPause && hudNext == nextLabel)
            {
                SetText(header, message);
                return;
            }

            hudPause = onPause;
            hudNext = nextLabel;
            Open(Page.Hud, header, message);
            if (!string.IsNullOrEmpty(nextLabel))
                Button(nextLabel, onNext);
            if (onPause != null)
                Button("暫停", onPause);
        }

        public void ShowPause(Action onResume, Action onRetry, Action onExit)
        {
            Open(Page.Pause, XRPausePanel.Title, XRPausePanel.Body);
            Button("繼續遊戲", onResume);
            Button("重試", onRetry);
            Button("離開關卡", onExit);
        }

        public void ShowResult(TeamResult result, ScoreBreakdown score, Action onContinue, Action onRetry,
            string knowledge = "")
        {
            Open(Page.Result, result.Cleared ? "通關" : "關卡結束", XRResultPanel.Body(result, score, knowledge));
            // 過關就往下走；沒過關才把「再玩一次」放在最前面。
            if (!result.Cleared && onRetry != null)
                Button("再玩一次", onRetry);
            Button("繼續", onContinue);
        }

        /// <summary>自訂內容與按鈕的頁面，例如過關後的文物展示。position 是面板下緣中心，預設和其他頁相同。</summary>
        public void ShowPage(string header, string message, Vector3? position, params (string label, Action action)[] buttons)
        {
            Open(Page.Result, header, message);
            panel.transform.localPosition = position ?? panelPosition;
            foreach (var (label, action) in buttons)
                Button(label, action);
        }

        public void Hide()
        {
            revision++;
            page = Page.None;
            if (panel != null)
                panel.Hide();
        }

        private void Open(Page next, string header, string message)
        {
            if (panel == null)
                panel = WorldPanel.Create(transform, panelPosition);
            panel.transform.localPosition = panelPosition;
            page = next;
            revision++;
            panel.ClearButtons();
            SetText(header, message);
            panel.Show();
        }

        private void SetText(string header, string message)
        {
            if (title == header && body == message)
                return;
            title = header;
            body = message;
            panel.SetText(header, message);
        }

        private void Button(string label, Action action)
        {
            var current = revision;
            panel.AddButton(label, () =>
            {
                if (current == revision)
                    action?.Invoke();
            });
        }
    }
}
