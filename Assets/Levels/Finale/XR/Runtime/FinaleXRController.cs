using System.Linq;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using XunJiYiDa.Levels.Shared.XR;

namespace XunJiYiDa.Levels.Finale.XR
{
    public sealed class FinaleXRController : XRLevelController
    {
        [SerializeField] private FinaleXRCard[] cards;
        [SerializeField] private Sprite[] pictures;
        [SerializeField] private GameObject[] exhibits;

        /// <summary>MR 版只有五組：木鏟沒有對應的關卡，不放進來。</summary>
        public static int PairCount => Artifacts.Length;
        public static string ArtifactName(int index) => LevelCatalog.GetArtifactName(Artifacts[index]);

        private static readonly ArtifactId[] Artifacts =
        {
            ArtifactId.GoldenCarp, ArtifactId.GoldFoil, ArtifactId.PotteryJar,
            ArtifactId.WoodenDisc, ArtifactId.AgateBead
        };

        // 順序和 Artifacts 相同。2D 版的線索較長，卡牌上另外寫短句。
        private static readonly string[] Clues =
        {
            "銅線纏繞\n編成魚形", "薄薄一片\n出土於墓葬", "用黏土做成\n印著幾何紋", "圓形木器\n刻著折線紋", "古人的珠飾\n多為六角管"
        };

        private static readonly string[] Facts =
        {
            "用銅線一圈圈纏繞編成的魚形飾物。", "輕薄的金箔，展現先民的裝飾工藝。", "用蘭陽平原的黏土，手捏成形。",
            "正面刻著兩圈折線紋。", "舊社時期常見的裝飾品，多為六角管形。"
        };

        private FinaleMemoryBoard board;
        private float mismatchRemaining;
        private string feedback;
        private string hint;
        private bool refreshInput;

        protected override LevelId Id => LevelId.Finale;
        protected override string Instructions => $"碰一下牌，或指著牌按側鍵，就能翻開。\n幫每件文物找到它的線索。\n{hint}";
        protected override string Progress => $"配對 {board.MatchedPairs}／{PairCount}";
        protected override string Message => feedback;
        protected override string Knowledge => board.IsComplete ? "" : "時間到了，還有文物沒找到線索。\n再試一次！";
        // 最後一對先看完介紹，按按鈕才看分數，這段時間不倒數。
        protected override bool IsClockRunning => !board.IsComplete;
        protected override bool IsFinished => board.IsComplete;
        protected override string NextLabel => board.IsComplete ? "看分數" : null;
        protected override int MatchedPairs => board.MatchedPairs;

        protected override void Prepare()
        {
            board = new FinaleMemoryBoard(Random.Range(0, int.MaxValue), PairCount);
            var collected = Context.CollectedArtifacts.Where(artifact => Artifacts.Contains(artifact))
                .Distinct().Select(LevelCatalog.GetArtifactName).ToArray();
            hint = collected.Length == 0
                ? ""
                : $"{(Context.IsTestRun ? "測試文物" : "本局已收集")}：{string.Join("、", collected)}";

            for (var index = 0; index < cards.Length; index++)
            {
                var card = index;
                var artifact = board.ArtifactAt(card);
                var isClue = board.IsClueCard(card);
                cards[card].Bind(isClue ? null : pictures[artifact], isClue ? Clues[artifact] : ArtifactName(artifact),
                    hand => Flip(card, hand));
            }
            foreach (var exhibit in exhibits)
                exhibit.SetActive(false);

            feedback = "翻開第一張牌。";
        }

        protected override void SetPlayControls(bool enabled)
        {
            for (var index = 0; index < cards.Length; index++)
                cards[index].SetInteractable(enabled && !board.PairReady && !board.IsFaceUp(index));
        }

        protected override void Advance(float seconds)
        {
            if (refreshInput)
            {
                refreshInput = false;
                SetPlayControls(true);
            }
            foreach (var card in cards)
                card.Advance(seconds);

            if (mismatchRemaining <= 0f)
                return;

            mismatchRemaining -= seconds;
            if (mismatchRemaining > 0f)
                return;

            board.ResolvePair();
            feedback = "翻開第一張牌。";
            PresentCards();
        }

        private void Flip(int index, IXRSelectInteractor hand)
        {
            if (!IsPlaying || !board.TryReveal(index))
                return;

            if (!board.PairReady)
            {
                feedback = "再翻一張牌。";
                PresentCards();
                return;
            }

            if (!board.PairMatches)
            {
                RecordMistake();
                mismatchRemaining = FinaleLevelController.MismatchSeconds + FinaleLevelController.FlipSeconds;
                feedback = XRText.Wrong("這兩張不是同一件文物") + "\n記住它們的位置。";
                Haptics.Play(hand, HapticPreset.Wrong);
                PresentCards();
                return;
            }

            var found = board.ArtifactAt(index);
            board.ResolvePair();
            exhibits[found].SetActive(true);
            feedback = $"{XRText.Correct(ArtifactName(found))}\n{Facts[found]}";
            Haptics.Play(hand, HapticPreset.Correct);
            PresentCards();
        }

        protected override void OnNext()
        {
            if (IsPlaying && board.IsComplete)
                CompleteLevel();
        }

        private void PresentCards()
        {
            refreshInput = true;
            for (var index = 0; index < cards.Length; index++)
                cards[index].Present(board.IsFaceUp(index), board.IsMatched(index));
        }
    }
}
