using NUnit.Framework;

namespace XunJiYiDa.Levels.Junting.XR.Tests
{
    public class DeerXRFencesTests
    {
        [Test]
        public void APlacedFenceCanMoveWhenAllFiveAreOnTheBoard()
        {
            var board = new DeerBoard();
            var fences = new DeerXRFences(board);
            for (var i = 0; i < DeerBoard.Limit; i++)
                Assert.That(fences.TryMove(i, i + 1), Is.True);

            Assert.That(fences.TryMove(0, 7), Is.True);
            Assert.That(board.barriers, Is.EquivalentTo(new[] { 2, 3, 4, 5, 7 }));
            Assert.That(fences.TryMove(0, DeerXRFences.Rack), Is.True);
            Assert.That(board.barriers, Is.EquivalentTo(new[] { 2, 3, 4, 5 }));
        }

        [Test]
        public void InvalidDropsKeepThePreviousCell()
        {
            var map = DeerMap.Challenges[0];
            var board = new DeerBoard(map);
            var fences = new DeerXRFences(board);
            Assert.That(fences.TryMove(0, 1), Is.True);
            Assert.That(fences.TryMove(1, 2), Is.True);
            foreach (var invalid in new[] { -2, 0, 2, map.rocks[0], map.targetRow * DeerBoard.Width + map.targetMin, 60 })
                Assert.That(fences.TryMove(0, invalid), Is.False);

            board.released = true;
            Assert.That(fences.TryMove(0, DeerXRFences.Rack), Is.False);
            Assert.That(fences.CellFor(0), Is.EqualTo(1));
            Assert.That(board.barriers, Is.EquivalentTo(new[] { 1, 2 }));
        }

        [Test]
        public void PreviewOnlyMarksCellsThatAcceptAFence()
        {
            var board = new DeerBoard(DeerMap.Challenges[0]);
            var fences = new DeerXRFences(board);
            for (var cell = DeerXRFences.Rack; cell < DeerBoard.Width * DeerBoard.Height; cell++)
            {
                var marked = fences.CanMove(0, cell);
                Assert.That(fences.TryMove(0, cell), Is.EqualTo(marked), "格子 " + cell);
                Assert.That(fences.TryMove(0, DeerXRFences.Rack), Is.True);
            }
        }

        [Test]
        public void OriginalRouteStillDeliversAllThreeDeer()
        {
            var board = new DeerBoard();
            var fences = new DeerXRFences(board);
            Assert.That(fences.TryMove(0, DeerBoard.Width + 9), Is.True);
            board.released = true;
            for (var tick = 0; tick < 60; tick++)
                board.Step();
            Assert.That(board.arrived, Is.EqualTo(3));
            Assert.That(board.escaped, Is.False);
        }

        [TestCase(0, 29, 45, DeerXRFences.Rack)]
        [TestCase(1, 20, 30, 43)]
        [TestCase(2, 30, 40, 53)]
        public void EachChallengeCanBeClearedThroughXRPlacement(int map, int first, int second, int third)
        {
            var board = new DeerBoard(DeerMap.Challenges[map]);
            var fences = new DeerXRFences(board);
            Assert.That(fences.TryMove(0, first), Is.True);
            Assert.That(fences.TryMove(1, second), Is.True);
            Assert.That(fences.TryMove(2, third), Is.True);
            board.released = true;
            for (var tick = 0; tick < 80; tick++)
                board.Step();
            Assert.That(board.arrived, Is.EqualTo(3));
            Assert.That(board.escaped, Is.False);
        }

        [Test]
        public void MissingFenceLetsDeerEscape()
        {
            var board = new DeerBoard();
            board.released = true;
            for (var tick = 0; tick < 60; tick++)
                board.Step();
            Assert.That(board.escaped, Is.True);
        }
    }
}
