using NUnit.Framework;

namespace XunJiYiDa.Levels.Prologue.XR.Tests
{
    public class BookSearchRuleTests
    {
        [Test]
        public void Book_MustBeFoundBeforeCollecting()
        {
            var rule = new BookSearchRule("red", "blue");
            Assert.IsFalse(rule.TryCollect("red"));
            Assert.IsTrue(rule.TryFind("red"));
            Assert.IsFalse(rule.TryFind("red"));
            Assert.IsTrue(rule.TryCollect("red"));
            Assert.IsFalse(rule.TryCollect("red"));
            Assert.AreEqual(1, rule.Collected);
        }

        [Test]
        public void AnyOrder_Completes()
        {
            var rule = new BookSearchRule("red", "blue", "yellow");
            foreach (var id in new[] { "yellow", "red", "blue" })
            {
                Assert.IsFalse(rule.IsComplete);
                Assert.IsTrue(rule.TryFind(id));
            }
            Assert.IsTrue(rule.TryCollect("blue"));
            Assert.IsTrue(rule.TryCollect("yellow"));
            Assert.IsTrue(rule.TryCollect("red"));
            Assert.IsTrue(rule.IsComplete);
        }

        [Test]
        public void UnknownOrNullId_IsIgnored()
        {
            var rule = new BookSearchRule("red");
            Assert.IsFalse(rule.TryFind("green"));
            Assert.IsFalse(rule.TryFind(null));
            Assert.IsFalse(rule.TryCollect(null));
        }

        [Test]
        public void EmptyOrDuplicateIds_Throw()
        {
            Assert.Throws<System.ArgumentException>(() => new BookSearchRule());
            Assert.Throws<System.ArgumentException>(() => new BookSearchRule("red", "red"));
        }
    }
}
