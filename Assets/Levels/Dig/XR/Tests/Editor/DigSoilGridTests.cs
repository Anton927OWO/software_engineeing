using System;
using NUnit.Framework;

namespace XunJiYiDa.Levels.Dig.XR.Tests
{
    public sealed class DigSoilGridTests
    {
        [Test]
        public void Brush_RemovesOnlyLocalCellsAndInterpolatesPath()
        {
            var grid = new DigSoilGrid(5, 2, 1, 0.4, All(10));
            Assert.IsTrue(grid.Brush(-0.4, -0.1, 0.4, -0.1, 0.02, 0.4));
            for (int i = 0; i < 5; i++) Assert.That(grid.GetSoil(i), Is.EqualTo(0.6).Within(1e-9));
            for (int i = 5; i < 10; i++) Assert.That(grid.GetSoil(i), Is.EqualTo(1));
        }

        [Test]
        public void StationaryAndOutsideStrokes_DoNotClean()
        {
            var grid = new DigSoilGrid(2, 2, 1, 1, All(4));
            Assert.IsFalse(grid.Brush(0, 0, 0, 0, 1, 1));
            Assert.IsFalse(grid.Brush(2, 2, 3, 3, 0.01, 1));
            Assert.That(grid.RevealedRatio, Is.Zero);
        }

        [Test]
        public void RevealCountsMaskArea_NotEmptySoilOrAverageThickness()
        {
            var mask = new[] { true, false, true, false };
            var grid = new DigSoilGrid(4, 1, 0.4, 0.1, mask);
            mask[0] = false;
            grid.Brush(-0.06, 0, -0.04, 0, 0.02, 1); // 輪廓外清完不算露出。
            Assert.That(grid.RevealedRatio, Is.Zero);
            grid.Brush(-0.16, 0, -0.14, 0, 0.02, 0.5);
            Assert.IsTrue(grid.HasVisibleArtifact);
            Assert.That(grid.RevealedRatio, Is.Zero);
            grid.Brush(-0.16, 0, -0.14, 0, 0.02, 0.3);
            Assert.That(grid.RevealedRatio, Is.EqualTo(0.5));
            Assert.IsTrue(grid.IsArtifactCell(0), "建構時需複製輪廓資料。");
        }

        [Test]
        public void Reset_RestoresAllSoil()
        {
            var grid = new DigSoilGrid(2, 1, 1, 1, All(2));
            grid.Brush(-0.3, 0, 0.3, 0, 0.2, 2);
            grid.Reset();
            Assert.That(grid.RevealedRatio, Is.Zero);
            Assert.IsFalse(grid.HasVisibleArtifact);
            Assert.That(grid.GetSoil(0), Is.EqualTo(1));
        }

        [Test]
        public void InvalidGridOrBrush_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => new DigSoilGrid(2, 2, 1, 1, new bool[4]));
            Assert.Throws<ArgumentException>(() => new DigSoilGrid(2, 2, 1, 1, All(3)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DigSoilGrid(0, 2, 1, 1, All(2)));
            var grid = new DigSoilGrid(1, 1, 1, 1, All(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.Brush(double.NaN, 0, 1, 0, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.Brush(0, 0, 1, 0, -1, 1));
        }

        internal static bool[] All(int count)
        {
            var mask = new bool[count];
            for (int i = 0; i < count; i++) mask[i] = true;
            return mask;
        }
    }
}
