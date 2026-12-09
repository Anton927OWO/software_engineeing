using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;
using XunJiYiDa.Levels.Shared.XR;

namespace XunJiYiDa.Levels.Junting.XR
{
    /// <summary>用原版鹿群路徑規則驅動桌上沙盤，關卡流程由共用面板管理。</summary>
    public sealed class DeerXRController : XRLevelController
    {
        private const float StepSeconds = 0.45f;
        private DeerBoard board;
        private DeerXRFences placement;
        private DeerXRSandbox sandbox;
        private string message;
        private float clock;
        private string progress;

        protected override LevelId Id => LevelId.Deer;
        protected override string Instructions =>
            "握住柵欄，放到沙盤空格。放回前方架子可收回。\n" +
            "按右側金色按鈕放行，讓三隻鹿進入藍綠色草澤。放行後不能移動柵欄。";
        protected override string Progress => progress;
        protected override string Message => message;
        protected override string Knowledge =>
            "噶瑪蘭文化廊道展示生活、工藝與漁獵。本關獎勵「金鯉魚」是以銅線纏繞製成的魚形金屬編物。";

        protected override void Prepare()
        {
            var maps = DeerMap.Challenges;
            board = new DeerBoard(maps[Random.Range(0, maps.Length)]);
            placement = new DeerXRFences(board);
            sandbox = gameObject.AddComponent<DeerXRSandbox>();
            sandbox.Build(board, PlaceFence, ReleaseDeer);
            message = board.map.hint;
            RefreshProgress();
        }

        protected override void SetPlayControls(bool enabled)
        {
            sandbox.SetControls(enabled && !board.released);
        }

        private void PlaceFence(int fence, XRGrabbable item)
        {
            if (!IsPlaying || board.released)
                return;

            if (!sandbox.TryFindDestination(item.transform.position, out var cell) || !placement.TryMove(fence, cell))
            {
                message = "請選空格，或把柵欄放回前方架子。";
                Haptics.Play(item.LastHolder, HapticPreset.Wrong);
                return;
            }

            // 共用抓取元件會在放手後回原位。有效放置把新位置記為原位。
            sandbox.SnapFence(fence, cell);
            item.RecordHome();
            Haptics.Play(item.LastHolder, HapticPreset.Correct);
            message = board.map.hint;
            RefreshProgress();
        }

        private void ReleaseDeer()
        {
            if (!IsPlaying || board.released)
                return;
            if (sandbox.IsFenceHeld)
            {
                message = "先放下手上的柵欄，再放行鹿群。";
                return;
            }

            board.released = true;
            clock = 0f;
            message = "鹿群出發了。";
        }

        protected override void Advance(float seconds)
        {
            if (!board.released)
                return;

            if (clock == 0f)
                sandbox.SetControls(false);
            clock += seconds;
            while (clock >= StepSeconds)
            {
                clock -= StepSeconds;
                sandbox.CapturePositions();
                var previousArrivals = board.arrived;
                board.Step();
                RefreshProgress();
                if (board.escaped)
                {
                    sandbox.DrawDeer(1f);
                    RecordMistake();
                    Haptics.PlayBoth(HapticPreset.Wrong);
                    Attempt.Fail();
                    return;
                }
                if (board.arrived > previousArrivals)
                {
                    Haptics.PlayBoth(HapticPreset.Correct);
                    message = "有鹿進入草澤了！";
                }
                if (board.arrived == board.deer.Length)
                {
                    sandbox.DrawDeer(1f);
                    CompleteLevel();
                    return;
                }
            }

            sandbox.DrawDeer(clock / StepSeconds);
        }

        private void RefreshProgress()
        {
            progress = $"柵欄 {DeerBoard.Limit - board.barriers.Count}　鹿 {board.arrived}/{board.deer.Length}";
        }
    }
}
