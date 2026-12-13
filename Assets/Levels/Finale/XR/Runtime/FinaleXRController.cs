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
        [SerializeField] private TextAsset artifactFacts;

        public static string ArtifactName(int index) => LevelCatalog.GetArtifactName(Artifacts[index]);

        private static readonly ArtifactId[] Artifacts =
        {
            ArtifactId.GoldenCarp, ArtifactId.GoldFoil, ArtifactId.PotteryJar,
            ArtifactId.WoodenSpade, ArtifactId.WoodenDisc, ArtifactId.AgateBead
        };

        private FinaleMemoryBoard board;
        private FinaleArtifactCatalog facts;
        private float mismatchRemaining;
        private string feedback;
        private string hint;
        private int lastMatch = -1;
        private bool refreshInput;

        protected override LevelId Id => LevelId.Finale;
        protected override string Instructions => $"用手把碰觸牌面，配對文物圖卡與線索卡。\n{hint}";
        protected override string Progress => $"配對 {board.MatchedPairs}／{FinaleMemoryBoard.PairCount}";
        protected override string Message => feedback;
        protected override string Knowledge => lastMatch < 0 ? "試著把文物輪廓與材質線索一起記住。" :
            Fact(lastMatch).Summary;
        protected override int MatchedPairs => board.MatchedPairs;

        protected override void Prepare()
        {
            facts = JsonUtility.FromJson<FinaleArtifactCatalog>(artifactFacts.text);
            board = new FinaleMemoryBoard(Random.Range(0, int.MaxValue));
            var collected = Context.CollectedArtifacts.Where(artifact => Artifacts.Contains(artifact))
                .Distinct().Select(LevelCatalog.GetArtifactName).ToArray();
            hint = collected.Length == 0
                ? "先看圖案，再找描述同一件文物的線索。"
                : $"{(Context.IsTestRun ? "測試文物" : "本局已收集")}：{string.Join("、", collected)}";

            for (var index = 0; index < cards.Length; index++)
            {
                var card = index;
                var artifact = board.ArtifactAt(card);
                var isClue = board.IsClueCard(card);
                cards[card].Bind(isClue ? null : pictures[artifact], isClue ? Fact(artifact).Clue : "",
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
            feedback = "再找一組對應的圖卡與線索。";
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
                feedback = "這兩張不屬於同一件文物。";
                Haptics.Play(hand, HapticPreset.Wrong);
                PresentCards();
                return;
            }

            lastMatch = board.ArtifactAt(index);
            board.ResolvePair();
            exhibits[lastMatch].SetActive(true);
            feedback = $"{ArtifactName(lastMatch)}｜{Fact(lastMatch).Summary}";
            Haptics.Play(hand, HapticPreset.Correct);
            PresentCards();
            if (board.IsComplete)
            {
                foreach (var card in cards)
                    card.Advance(FinaleLevelController.FlipSeconds);
                CompleteLevel();
            }
        }

        private void PresentCards()
        {
            refreshInput = true;
            for (var index = 0; index < cards.Length; index++)
                cards[index].Present(board.IsFaceUp(index), board.IsMatched(index));
        }

        private FinaleArtifactFact Fact(int index) => facts.Find($"artifact-{index + 1:00}");
    }
}
