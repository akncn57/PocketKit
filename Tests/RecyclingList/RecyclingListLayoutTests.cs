using PocketKit.RecyclingList;
using NUnit.Framework;

namespace PocketKit.Tests
{
    public sealed class RecyclingListLayoutTests
    {
        [Test]
        public void EmptyListIsOnlyPaddingAndSeesNothing()
        {
            var layout = new RecyclingListLayout();
            layout.Build(0, 1, _ => 10f, 2f, 3f, 4f);

            Assert.AreEqual(0, layout.LineCount);
            Assert.AreEqual(7f, layout.ContentSize);
            Assert.IsFalse(layout.Visible(0f, 100f, 0f, out _, out _));
        }

        [Test]
        public void LinesFollowPaddingSizesAndSpacing()
        {
            var layout = new RecyclingListLayout();
            layout.Build(3, 1, index => 10f * (index + 1), 2f, 5f, 1f);

            Assert.AreEqual(5f, layout.LineStart(0));
            Assert.AreEqual(17f, layout.LineStart(1));
            Assert.AreEqual(39f, layout.LineStart(2));
            Assert.AreEqual(30f, layout.LineSize(2));
            Assert.AreEqual(70f, layout.ContentSize);
        }

        [Test]
        public void GridLineIsAsLongAsItsLongestItem()
        {
            var layout = new RecyclingListLayout();
            layout.Build(5, 2, index => index == 1 ? 30f : 10f, 0f, 0f, 0f);

            Assert.AreEqual(3, layout.LineCount);
            Assert.AreEqual(30f, layout.LineSize(0));
            Assert.AreEqual(10f, layout.LineSize(2));
            Assert.AreEqual(2, layout.LineOf(4));
            Assert.AreEqual(50f, layout.ContentSize);
        }

        [Test]
        public void ViewportSeesTheLinesItTouches()
        {
            var layout = new RecyclingListLayout();
            layout.Build(100, 1, _ => 20f, 0f, 0f, 0f);

            Assert.IsTrue(layout.Visible(0f, 100f, 0f, out var first, out var last));
            Assert.AreEqual((0, 4), (first, last));

            Assert.IsTrue(layout.Visible(30f, 100f, 0f, out first, out last));
            Assert.AreEqual((1, 6), (first, last));
        }

        [Test]
        public void BufferAddsItemsBeyondEachEdge()
        {
            var layout = new RecyclingListLayout();
            layout.Build(100, 1, _ => 20f, 0f, 0f, 0f);

            Assert.IsTrue(layout.Visible(200f, 100f, 20f, out var first, out var last));
            Assert.AreEqual((9, 15), (first, last));
        }

        [Test]
        public void ElasticOverscrollStaysInsideTheList()
        {
            var layout = new RecyclingListLayout();
            layout.Build(10, 1, _ => 20f, 0f, 0f, 0f);

            Assert.IsTrue(layout.Visible(-50f, 100f, 0f, out var first, out var last));
            Assert.AreEqual((0, 2), (first, last));

            Assert.IsTrue(layout.Visible(150f, 100f, 0f, out first, out last));
            Assert.AreEqual((7, 9), (first, last));

            Assert.IsFalse(layout.Visible(500f, 100f, 0f, out _, out _));
        }

        [Test]
        public void AViewOfOnlyAGapSeesNothing()
        {
            var layout = new RecyclingListLayout();
            layout.Build(2, 1, _ => 10f, 50f, 0f, 0f);

            Assert.IsFalse(layout.Visible(20f, 20f, 0f, out _, out _));
        }

        [Test]
        public void GridSeesWholeLinesButNotPastTheLastItem()
        {
            var layout = new RecyclingListLayout();
            layout.Build(7, 3, _ => 10f, 0f, 0f, 0f);

            Assert.IsTrue(layout.Visible(15f, 20f, 0f, out var first, out var last));
            Assert.AreEqual((3, 6), (first, last));
        }

        [Test]
        public void OffsetForAlignsTheItemAndStaysInsideTheContent()
        {
            var layout = new RecyclingListLayout();
            layout.Build(20, 1, _ => 10f, 0f, 0f, 0f);

            Assert.AreEqual(50f, layout.OffsetFor(5, 40f, ListAlign.Start));
            Assert.AreEqual(35f, layout.OffsetFor(5, 40f, ListAlign.Center));
            Assert.AreEqual(20f, layout.OffsetFor(5, 40f, ListAlign.End));
            Assert.AreEqual(0f, layout.OffsetFor(1, 40f, ListAlign.Center));
            Assert.AreEqual(160f, layout.OffsetFor(19, 40f, ListAlign.Start));
        }

        [Test]
        public void ShortContentDoesNotScroll()
        {
            var layout = new RecyclingListLayout();
            layout.Build(2, 1, _ => 10f, 0f, 0f, 0f);

            Assert.AreEqual(0f, layout.MaxOffset(100f));
            Assert.AreEqual(0f, layout.OffsetFor(1, 100f, ListAlign.End));
        }
    }
}
