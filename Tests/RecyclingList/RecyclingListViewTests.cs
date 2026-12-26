using System.Collections.Generic;
using PocketKit.RecyclingList;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace PocketKit.Tests
{
    public sealed class RecyclingListViewTests
    {
        private GameObject _root;
        private ScrollRect _scroll;
        private RectTransform _row;
        private RectTransform _line;

        private sealed class Source : IRecyclingListSource
        {
            public readonly Dictionary<RectTransform, int> Bound = new Dictionary<RectTransform, int>();
            public int Count { get; set; }
            public int LineAt { get; set; } = -1;
            public int SecondLineAt { get; set; } = -1;
            public float Size { get; set; }
            public int Binds { get; private set; }

            public int TypeOf(int index) => index == LineAt || index == SecondLineAt ? 1 : 0;

            public float SizeOf(int index) => Size;

            public void Bind(RectTransform cell, int index)
            {
                Bound[cell] = index;
                Binds++;
            }
        }

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Root", typeof(RectTransform));
            _scroll = Rect("Scroll", _root.transform, new Vector2(100f, 100f)).gameObject.AddComponent<ScrollRect>();
            var viewport = Rect("Viewport", _scroll.transform, Vector2.zero);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            _scroll.viewport = viewport;
            _scroll.content = Rect("Content", viewport, Vector2.zero);
            _scroll.vertical = true;
            _scroll.horizontal = false;

            _row = Rect("Row", _root.transform, new Vector2(80f, 20f));
            _row.gameObject.SetActive(false);
            _line = Rect("Line", _root.transform, new Vector2(100f, 6f));
            _line.gameObject.SetActive(false);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void OnlyTheItemsInViewGetCells()
        {
            var (list, _) = Create(50);

            Assert.AreEqual(5, list.VisibleCells.Count);
            Assert.AreEqual(5, _scroll.content.childCount);
            Assert.AreEqual(1000f, _scroll.content.rect.height);
        }

        [Test]
        public void ScrollingReusesTheCellsThatLeft()
        {
            var (list, source) = Create(50);
            var created = 0;
            list.CellCreated += (_, _) => created++;

            list.Offset = 200f;
            list.UpdateVisible();

            Assert.AreEqual(0, created);
            Assert.AreEqual(5, _scroll.content.childCount);
            CollectionAssert.AreEquivalent(new[] { 10, 11, 12, 13, 14 }, Shown(list, source));
        }

        [Test]
        public void CellsSitInLinesCenteredAcross()
        {
            var (list, _) = Create(50);
            list.TryGetCell(3, out var cell);

            Assert.AreEqual(new Vector2(50f, -70f), cell.anchoredPosition);
            Assert.AreEqual(new Vector2(80f, 20f), cell.sizeDelta);
        }

        [Test]
        public void SpacingAndPaddingMoveTheLines()
        {
            var (list, _) = Create(50, configure: view =>
            {
                view.Spacing = 4f;
                view.PaddingStart = 10f;
                view.CrossAlign = ListCrossAlign.Start;
                view.CrossPaddingStart = 2f;
            });
            list.TryGetCell(2, out var cell);

            Assert.AreEqual(new Vector2(42f, -68f), cell.anchoredPosition);
        }

        [Test]
        public void IndexOfFindsTheItemFromAPartOfItsCell()
        {
            var (list, _) = Create(50);
            list.TryGetCell(2, out var cell);
            var part = Rect("Part", cell, Vector2.one);

            Assert.AreEqual(2, list.IndexOf(part));
            Assert.AreEqual(-1, list.IndexOf(_row));
        }

        [Test]
        public void ReloadKeepsTheCellsOfItemsThatStayed()
        {
            var (list, source) = Create(50);
            list.TryGetCell(1, out var before);

            source.Count = 40;
            list.Reload();
            list.TryGetCell(1, out var after);

            Assert.AreSame(before, after);
            Assert.AreEqual(800f, _scroll.content.rect.height);
        }

        [Test]
        public void ReloadOfAShorterListKeepsTheScrollInside()
        {
            var (list, source) = Create(50);
            list.Offset = 800f;
            list.UpdateVisible();

            source.Count = 10;
            list.Reload();

            Assert.AreEqual(100f, list.Offset);
            CollectionAssert.AreEquivalent(new[] { 5, 6, 7, 8, 9 }, Shown(list, source));
        }

        [Test]
        public void ATypeChangeSwapsTheCell()
        {
            var (list, source) = Create(50);
            list.TryGetCell(2, out var row);

            source.LineAt = 2;
            list.Reload();
            list.TryGetCell(2, out var line);

            Assert.AreNotSame(row, line);
            Assert.AreEqual(new Vector2(100f, 6f), line.sizeDelta);
            // The row's cell went back to the pool and the item that came into view took it.
            Assert.AreEqual(5, list.IndexOf(row));

            // The line is shorter, so the next row moves up.
            list.TryGetCell(3, out var next);
            Assert.AreEqual(-46f - 10f, next.anchoredPosition.y);
        }

        [Test]
        public void SizeFromTheSourceOverridesTheTemplate()
        {
            var (list, _) = Create(50, size: 30f);
            list.TryGetCell(1, out var cell);

            Assert.AreEqual(30f, cell.sizeDelta.y);
            Assert.AreEqual(1500f, _scroll.content.rect.height);
            Assert.AreEqual(4, list.VisibleCells.Count);
        }

        [Test]
        public void ScrollToPutsTheItemInView()
        {
            var (list, source) = Create(50);

            list.ScrollTo(20, ListAlign.Center);

            Assert.AreEqual(360f, list.Offset);
            Assert.IsTrue(list.TryGetCell(20, out _));
            Assert.IsFalse(list.TryGetCell(0, out _));
            Assert.Contains(20, Shown(list, source));
        }

        [Test]
        public void RefreshBindsTheShownCellsAgain()
        {
            var (list, source) = Create(50);
            var binds = source.Binds;

            list.Refresh();

            Assert.AreEqual(binds + 5, source.Binds);
        }

        [Test]
        public void GridPutsItemsSideBySide()
        {
            var (list, _) = Create(9, configure: view =>
            {
                view.Columns = 2;
                view.CrossAlign = ListCrossAlign.Start;
            });

            list.TryGetCell(3, out var cell);

            Assert.AreEqual(5, list.Layout.LineCount);
            Assert.AreEqual(new Vector2(80f + 40f, -20f - 10f), cell.anchoredPosition);
        }

        [Test]
        public void CenteredGridIsPackedLikeAGridLayout()
        {
            _row.sizeDelta = new Vector2(30f, 20f);
            var (list, _) = Create(9, configure: view =>
            {
                view.Columns = 3;
                view.CrossSpacing = 5f;
            });

            // Three 30 wide cells 5 apart make a 100 wide line: 0 left over in a 100 wide view.
            list.TryGetCell(1, out var middle);
            Assert.AreEqual(35f + 15f, middle.anchoredPosition.x);

            _row.sizeDelta = new Vector2(20f, 20f);
            list.SetTemplates(_row, _line);
            list.Reload();
            list.TryGetCell(0, out var first);

            // 70 wide line in 100: 15 on each side.
            Assert.AreEqual(15f + 10f, first.anchoredPosition.x);
        }

        [Test]
        public void APinnedTypeShowsItsOneCellInsteadOfCopies()
        {
            var bonus = Rect("Bonus", _root.transform, new Vector2(100f, 40f));
            var (list, source) = Create(3, configure: view => view.Pin(1, bonus));
            var created = 0;
            list.CellCreated += (_, _) => created++;

            source.LineAt = 2;
            list.Reload();

            Assert.AreSame(_scroll.content, bonus.parent);
            Assert.IsTrue(list.TryGetCell(2, out var cell));
            Assert.AreSame(bonus, cell);
            Assert.IsTrue(bonus.gameObject.activeSelf);
            Assert.AreEqual(0, created);
            Assert.AreEqual(80f, _scroll.content.rect.height);
        }

        [Test]
        public void APinnedCellHidesWhenItsItemLeavesTheView()
        {
            var bonus = Rect("Bonus", _root.transform, new Vector2(100f, 40f));
            var (list, source) = Create(30, configure: view => view.Pin(1, bonus));
            source.LineAt = 29;
            list.Reload();
            Assert.IsFalse(bonus.gameObject.activeSelf);

            list.ScrollToEnd();
            Assert.IsTrue(bonus.gameObject.activeSelf);

            list.ScrollToStart();
            Assert.IsFalse(bonus.gameObject.activeSelf);
            Assert.AreEqual(5, list.VisibleCells.Count);
        }

        [Test]
        public void SettingTheOffsetMovesTheScrollbarAndTheCells()
        {
            var bar = new GameObject("Bar", typeof(RectTransform)).AddComponent<Scrollbar>();
            bar.transform.SetParent(_root.transform, false);
            _scroll.verticalScrollbar = bar;
            var (list, source) = Create(10);

            list.Offset = 50f;

            Assert.AreEqual(0.5f, bar.value, 0.001f);
            CollectionAssert.AreEquivalent(new[] { 2, 3, 4, 5, 6, 7 }, Shown(list, source));
            Assert.AreEqual(100f, list.MaxOffset);
        }

        [Test]
        public void HorizontalListRunsLeftToRight()
        {
            _scroll.vertical = false;
            _scroll.horizontal = true;
            var (list, _) = Create(50);

            list.TryGetCell(2, out var cell);

            // 80 wide items, 100 wide viewport: two in view.
            Assert.AreEqual(2, list.VisibleCells.Count);
            Assert.IsFalse(list.TryGetCell(2, out _));

            list.Offset = 160f;
            list.UpdateVisible();
            list.TryGetCell(2, out cell);

            Assert.AreEqual(new Vector2(200f, -50f), cell.anchoredPosition);
            Assert.AreEqual(4000f, _scroll.content.rect.width);
        }

        [Test]
        public void AdoptTakesTheLayoutGroupsSpacingAndRemovesIt()
        {
            var group = _scroll.content.gameObject.AddComponent<VerticalLayoutGroup>();
            group.spacing = 3f;
            group.padding = new RectOffset(1, 2, 4, 5);
            group.childAlignment = TextAnchor.UpperRight;
            _scroll.content.gameObject.AddComponent<ContentSizeFitter>();

            var list = RecyclingListView.Adopt(_scroll, _row);

            Assert.AreEqual(3f, list.Spacing);
            Assert.AreEqual(4f, list.PaddingStart);
            Assert.AreEqual(5f, list.PaddingEnd);
            Assert.AreEqual(1f, list.CrossPaddingStart);
            Assert.AreEqual(2f, list.CrossPaddingEnd);
            Assert.AreEqual(ListCrossAlign.End, list.CrossAlign);
            Assert.IsNull(_scroll.content.GetComponent<LayoutGroup>());
            Assert.IsNull(_scroll.content.GetComponent<ContentSizeFitter>());
            Assert.AreSame(list, RecyclingListView.Adopt(_scroll));
        }

        [Test]
        public void AdoptTakesAGridsColumns()
        {
            var grid = _scroll.content.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.spacing = new Vector2(4f, 6f);

            var list = RecyclingListView.Adopt(_scroll, _row);

            Assert.AreEqual(3, list.Columns);
            Assert.AreEqual(6f, list.Spacing);
            Assert.AreEqual(4f, list.CrossSpacing);
        }

        [Test]
        public void AnEmptySourceShowsNothing()
        {
            var (list, source) = Create(50);

            source.Count = 0;
            list.Reload();

            Assert.AreEqual(0, list.VisibleCells.Count);
            Assert.AreEqual(0f, _scroll.content.rect.height);
        }

        [Test]
        public void AWiderViewportAlignsTheShownCellsAgain()
        {
            var (list, _) = Create(50);

            ((RectTransform)_scroll.transform).sizeDelta = new Vector2(200f, 140f);
            list.UpdateVisible();

            Assert.AreEqual(7, list.VisibleCells.Count);

            foreach (var cell in list.VisibleCells)
                Assert.AreEqual(100f, cell.anchoredPosition.x);
        }

        [TestCase(true, GridLayoutGroup.Constraint.FixedColumnCount, 3)]
        [TestCase(true, GridLayoutGroup.Constraint.FixedRowCount, 1)]
        [TestCase(false, GridLayoutGroup.Constraint.FixedRowCount, 3)]
        [TestCase(false, GridLayoutGroup.Constraint.FixedColumnCount, 1)]
        public void AdoptTakesOnlyTheGridsCountAcrossTheScroll(bool vertical, GridLayoutGroup.Constraint constraint, int columns)
        {
            _scroll.vertical = vertical;
            _scroll.horizontal = !vertical;
            var grid = _scroll.content.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = constraint;
            grid.constraintCount = 3;

            Assert.AreEqual(columns, RecyclingListView.Adopt(_scroll, _row).Columns);
        }

        [Test]
        public void AdoptWithOtherTemplatesDropsTheOldCells()
        {
            var (list, _) = Create(50);
            var tall = Rect("Tall", _root.transform, new Vector2(80f, 50f));
            tall.gameObject.SetActive(false);

            RecyclingListView.Adopt(_scroll, tall);
            list.Reload();

            Assert.AreEqual(2500f, _scroll.content.rect.height);
            Assert.AreEqual(2, _scroll.content.childCount);
            StringAssert.StartsWith("Tall", list.VisibleCells[0].name);
        }

        [Test]
        public void AdoptWithTheSameTemplatesKeepsTheCells()
        {
            var (list, _) = Create(50);
            list.TryGetCell(1, out var before);

            RecyclingListView.Adopt(_scroll, _row, _line);

            Assert.IsTrue(list.TryGetCell(1, out var after));
            Assert.AreSame(before, after);
        }

        [Test]
        public void NoSourceLeavesNothingToScroll()
        {
            var (list, _) = Create(50);
            list.Offset = 300f;

            list.SetSource(null);

            Assert.AreEqual(0, list.VisibleCells.Count);
            Assert.AreEqual(0f, _scroll.content.rect.height);
            Assert.AreEqual(0f, list.Offset);
            Assert.AreEqual(0f, list.MaxOffset);
        }

        [TestCase(40f, 70f)]
        [TestCase(121f, 110f)]
        public void TwoItemsOfAPinnedTypeInViewThrowFromEitherSide(float from, float to)
        {
            var bonus = Rect("Bonus", _root.transform, new Vector2(100f, 20f));
            var (list, source) = Create(30, configure: view => view.Pin(1, bonus));
            source.LineAt = 5;
            source.SecondLineAt = 8;
            list.Reload();
            list.Offset = from;
            var shown = list.VisibleCells.Count;

            Assert.Throws<System.InvalidOperationException>(() => list.Offset = to);
            Assert.AreEqual(shown, list.VisibleCells.Count);
        }

        private (RecyclingListView List, Source Source) Create(int count, float size = 0f, System.Action<RecyclingListView> configure = null)
        {
            var list = _scroll.gameObject.AddComponent<RecyclingListView>();
            list.SetTemplates(_row, _line);
            configure?.Invoke(list);
            var source = new Source { Count = count, Size = size };
            list.SetSource(source);
            return (list, source);
        }

        private static List<int> Shown(RecyclingListView list, Source source)
        {
            var indices = new List<int>();

            foreach (var cell in list.VisibleCells)
                indices.Add(source.Bound[cell]);

            return indices;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            return rect;
        }
    }
}
