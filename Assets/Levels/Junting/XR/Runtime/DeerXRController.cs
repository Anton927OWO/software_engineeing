using System;
using TMPro;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;
using XunJiYiDa.Levels.Shared.XR;
using Random = UnityEngine.Random;

namespace XunJiYiDa.Levels.Junting.XR
{
    /// <summary>用原版鹿群路徑規則驅動桌上沙盤，關卡流程由共用面板管理。</summary>
    public sealed class DeerXRController : XRLevelController
    {
        private const float StepSeconds = 0.45f;
        private const string TurnRule = "鹿碰到石頭或柵欄就向右轉。";
        // 順序和 DeerMap.Challenges 相同。2D 版的提示較長，桌上面板另外寫短句。
        private static readonly string[] MapHints =
        {
            "先讓鹿往下走，再轉進草澤。",
            "讓鹿轉三次彎，再往上走。",
            "先往下繞一圈，再往上走。",
        };

        [SerializeField, Tooltip("沙盤上標示用的字型")] private TMP_FontAsset font;
        [SerializeField] private ArtifactExhibit exhibit;

        private DeerBoard board;
        private DeerXRFences placement;
        private DeerXRSandbox sandbox;
        private string message;
        private string hint;
        private float clock;
        private bool isFinished;

        protected override LevelId Id => LevelId.Deer;
        protected override string Instructions =>
            "鹿會一直往前走，碰到石頭或柵欄就向右轉。\n" +
            "用側鍵抓起柵欄擋路，按扳機鍵可以轉向。\n" +
            "把三隻鹿帶進藍綠色的草澤。";
        protected override string Progress => $"鹿 {board.arrived}／{board.deer.Length}";
        protected override string Message => message;
        protected override string Knowledge => board.escaped
            ? "有一隻鹿走出沙盤了。\n換個位置放柵欄，再試一次！"
            : "時間到了，鹿還沒出發。";

        // 只有擺柵欄時計時，鹿走路時不扣玩家的時間。
        protected override bool IsClockRunning => !board.released;
        protected override string NextLabel => isFinished ? "查看文物" : board.released ? null : "讓鹿出發";
        protected override bool HasReward => true;

        protected override void Prepare()
        {
            var maps = DeerMap.Challenges;
            var map = Random.Range(0, maps.Length);
            board = new DeerBoard(maps[map]);
            placement = new DeerXRFences(board);
            sandbox = gameObject.AddComponent<DeerXRSandbox>();
            sandbox.Build(board, placement, font, PlaceFence);
            hint = $"<b>{MapHints[map]}</b>\n{TurnRule}";
            message = hint;
        }

        protected override void SetPlayControls(bool enabled) => sandbox.SetControls(enabled && !board.released);

        protected override void OnNext()
        {
            if (!IsPlaying)
                return;
            if (isFinished)
                CompleteLevel();
            else if (!board.released)
                ReleaseDeer();
        }

        private void PlaceFence(int fence, XRGrabbable item)
        {
            if (!IsPlaying || board.released)
                return;

            if (!sandbox.TryFindDestination(item.transform.position, out var cell) || !placement.TryMove(fence, cell))
            {
                message = XRText.Wrong("這裡不能放柵欄") + $"\n{TurnRule}";
                Haptics.Play(item.LastHolder, HapticPreset.Wrong);
                return;
            }

            // 共用抓取元件會在放手後回原位。有效放置把新位置記為原位。
            sandbox.SnapFence(fence, cell);
            item.RecordHome();
            Haptics.Play(item.LastHolder, HapticPreset.Correct);
            message = hint;
        }

        private void ReleaseDeer()
        {
            if (sandbox.IsFenceHeld)
            {
                message = XRText.Wrong("先放下手上的柵欄") + "\n再讓鹿出發。";
                return;
            }

            board.released = true;
            sandbox.SetControls(false);
            clock = 0f;
            message = "<b>鹿出發了！</b>\n時間先暫停，看牠們走到哪裡。";
            // 第一步只是讓帶頭的鹿站上起點，牠本來就在那裡。
            sandbox.CapturePositions();
            board.Step();
        }

        protected override void Advance(float seconds)
        {
            if (!board.released || isFinished)
                return;

            clock += seconds;
            while (clock >= StepSeconds)
            {
                clock -= StepSeconds;
                sandbox.CapturePositions();
                var previousArrivals = board.arrived;
                if (board.escaped || board.arrived == board.deer.Length)
                {
                    Finish();
                    return;
                }
                board.Step();
                if (board.arrived > previousArrivals)
                {
                    Haptics.PlayBoth(HapticPreset.Correct);
                    message = XRText.Correct($"{board.arrived} 隻鹿到草澤了！");
                }
            }

            sandbox.DrawDeer(clock / StepSeconds);
        }

        /// <summary>最後一步的移動畫完後才結束，玩家看得到鹿走到哪裡。</summary>
        private void Finish()
        {
            sandbox.DrawDeer(1f);
            if (board.escaped)
            {
                RecordMistake();
                Haptics.PlayBoth(HapticPreset.Wrong);
                Attempt.Fail();
                return;
            }
            isFinished = true;
            message = XRText.Correct("三隻鹿都到草澤了！") + "\n你成功幫牠們找到路。";
        }

        protected override void PrepareReward() => exhibit.HideLevel();

        protected override void ShowReward()
        {
            UI.ShowPage("金鯉魚", "用銅線一圈圈纏繞編成的魚形飾物。\n名字有「金」，其實是銅線做的。",
                new Vector3(0f, 0.20f, 0.28f), ("看分數", (Action)(() =>
                {
                    exhibit.Hide();
                    ShowScore();
                })));
            var viewer = MRCore.Instance != null && MRCore.Instance.Head != null
                ? MRCore.Instance.Head.position : transform.TransformPoint(new Vector3(0f, 0.4f, -0.5f));
            exhibit.Show(0, transform.TransformPoint(new Vector3(0f, 0.145f, 0f)), viewer);
        }
    }
}
