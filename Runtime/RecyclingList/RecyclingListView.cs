using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketKit.RecyclingList
{
    /// <summary>How a cell sits across the scroll inside its slot: left, middle, right in a vertical list.</summary>
    public enum ListCrossAlign
    {
        Start,
        Center,
        End,
    }

    /// <summary>
    /// A recycling list on a <see cref="ScrollRect"/>: only the items in view (plus <c>Buffer</c>) have a cell, and a
    /// cell that leaves the view goes back to a pool and comes in again for another item. Lays out its content itself,
    /// so the content has no layout group or size fitter (<see cref="Adopt"/> swaps them out). Vertical lists run top
    /// down, horizontal ones left to right; <c>Columns</c> above 1 makes a grid.
    /// Cells are copies of the templates (inactive, anywhere in the scene), one per type. A cell keeps its template's
    /// size across the scroll; along the scroll it gets its item's size. A grid packs its cells like a
    /// <see cref="GridLayoutGroup"/>: side by side with the cross spacing, the whole line aligned in the viewport.
    /// A pinned type (<see cref="Pin"/>) is never copied: its one cell, with its own references, is shown when its
    /// item is in view (a footer, a bonus column).
    /// Works off the scroll's value change, with no frame update of its own.
    /// </summary>
    [RequireComponent(typeof(ScrollRect))]
    [DisallowMultipleComponent]
    public sealed class RecyclingListView : MonoBehaviour
    {
        [Tooltip("Inactive cells copied for the items; an item's type is its index here.")]
        [SerializeField] private RectTransform[] _templates = Array.Empty<RectTransform>();

        [Header("Along the scroll")]
        [SerializeField] private float _spacing;

        [SerializeField] private float _paddingStart;
        [SerializeField] private float _paddingEnd;

        [Header("Across the scroll")]
        [Tooltip("Items side by side in a line; above 1 makes a grid.")]
        [SerializeField, Min(1)] private int _columns = 1;

        [SerializeField] private float _crossSpacing;
        [SerializeField] private float _crossPaddingStart;
        [SerializeField] private float _crossPaddingEnd;
        [SerializeField] private ListCrossAlign _crossAlign = ListCrossAlign.Center;

        [Tooltip("Content units beyond each edge of the viewport that still get cells, so a fast flick shows no gap.")]
        [SerializeField, Min(0f)] private float _buffer;

        private readonly RecyclingListLayout _layout = new RecyclingListLayout();
        private readonly List<Stack<RectTransform>> _pools = new List<Stack<RectTransform>>();
        private readonly List<Vector2> _templateSizes = new List<Vector2>();
        private readonly Dictionary<int, RectTransform> _pinned = new Dictionary<int, RectTransform>();
        private readonly List<Shown> _shown = new List<Shown>();
        private readonly List<Shown> _kept = new List<Shown>();
        private readonly List<RectTransform> _visibleCells = new List<RectTransform>();
        private Func<int, float> _sizeOf;
        private ScrollRect _scroll;
        private IRecyclingListSource _source;
        private bool _built;
        private int _made;
        private float _placedCross;

        private struct Shown
        {
            public int Index;
            public int Type;
            public RectTransform Cell;
        }

        /// <summary>A cell was copied from its template (the int is its type). Wire its buttons here, once.</summary>
        public event Action<RectTransform, int> CellCreated;

        public ScrollRect Scroll => Ready();

        public IRecyclingListSource Source => _source;

        public RecyclingListLayout Layout => _layout;

        /// <summary>The cells in view, in item order. Changes as the list scrolls.</summary>
        public IReadOnlyList<RectTransform> VisibleCells => _visibleCells;

        public bool Vertical => Ready().vertical || !_scroll.horizontal;

        public float Spacing { get => _spacing; set => _spacing = value; }

        public float PaddingStart { get => _paddingStart; set => _paddingStart = value; }

        public float PaddingEnd { get => _paddingEnd; set => _paddingEnd = value; }

        public int Columns { get => _columns; set => _columns = Mathf.Max(1, value); }

        public float CrossSpacing { get => _crossSpacing; set => _crossSpacing = value; }

        public float CrossPaddingStart { get => _crossPaddingStart; set => _crossPaddingStart = value; }

        public float CrossPaddingEnd { get => _crossPaddingEnd; set => _crossPaddingEnd = value; }

        public ListCrossAlign CrossAlign { get => _crossAlign; set => _crossAlign = value; }

        public float Buffer { get => _buffer; set => _buffer = Mathf.Max(0f, value); }

        public IReadOnlyList<RectTransform> Templates => _templates;

        /// <summary>
        /// How far the list is scrolled from its start, in content units. Setting it moves the scrollbar along and gives
        /// cells to the items that came into view, so a tween can drive it.
        /// </summary>
        public float Offset
        {
            get
            {
                var content = Ready().content;
                return Vertical ? content.anchoredPosition.y : -content.anchoredPosition.x;
            }
            set
            {
                var content = Ready().content;
                var vertical = Vertical;
                content.anchoredPosition = vertical ? new Vector2(content.anchoredPosition.x, value) : new Vector2(-value, content.anchoredPosition.y);

                // The scroll measures its bounds a frame late; a scrollbar left on its old value would drag the content
                // back on the next canvas update.
                var max = _layout.MaxOffset(ViewportLength);
                var along = max > 0f ? Mathf.Clamp01(value / max) : 0f;
                var bar = vertical ? _scroll.verticalScrollbar : _scroll.horizontalScrollbar;

                if (bar != null)
                    bar.SetValueWithoutNotify(vertical ? 1f - along : along);

                UpdateVisible();
            }
        }

        /// <summary>The furthest the list scrolls, in content units: 0 when it fits.</summary>
        public float MaxOffset => _layout.MaxOffset(ViewportLength);

        public float ViewportLength
        {
            get
            {
                var rect = Viewport.rect;
                return Vertical ? rect.height : rect.width;
            }
        }

        private float ViewportCross
        {
            get
            {
                var rect = Viewport.rect;
                return Vertical ? rect.width : rect.height;
            }
        }

        private RectTransform Viewport => Ready().viewport != null ? _scroll.viewport : (RectTransform)_scroll.transform;

        private void Awake() => Ready();

        private void OnDestroy()
        {
            if (_scroll != null)
                _scroll.onValueChanged.RemoveListener(OnScrolled);
        }

        // The viewport grew or shrank (rotation, safe area): other items may be in view now.
        private void OnRectTransformDimensionsChange()
        {
            if (_built)
                UpdateVisible();
        }

        /// <summary>Puts a <see cref="RecyclingListView"/> on the scroll, taking the spacing and padding of the content's layout group
        /// and removing the group and its size fitter. Templates given replace the list's;
        /// other ones than it has empty a shown list until the next <see cref="Reload"/>. Safe to call again.</summary>
        public static RecyclingListView Adopt(ScrollRect scroll, params RectTransform[] templates)
        {
            if (!scroll.TryGetComponent<RecyclingListView>(out var list))
                list = scroll.gameObject.AddComponent<RecyclingListView>();

            if (templates != null && templates.Length > 0 && !list.HasTemplates(templates))
                list.SetTemplates(templates);

            var content = scroll.content;

            if (content == null)
                return list;

            var vertical = scroll.vertical || !scroll.horizontal;

            if (content.TryGetComponent<GridLayoutGroup>(out var grid) && grid.enabled)
            {
                // Only the count across the scroll is a line's length; a count along it depends on the number of items.
                var across = vertical ? GridLayoutGroup.Constraint.FixedColumnCount : GridLayoutGroup.Constraint.FixedRowCount;
                list._columns = grid.constraint == across ? Mathf.Max(1, grid.constraintCount) : 1;
                list._spacing = vertical ? grid.spacing.y : grid.spacing.x;
                list._crossSpacing = vertical ? grid.spacing.x : grid.spacing.y;
                list.TakePadding(grid.padding, grid.childAlignment, vertical);

                // The grid gave its cells their size; the templates keep it.
                foreach (var template in list._templates)
                {
                    if (template == null)
                        continue;

                    template.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, grid.cellSize.x);
                    template.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, grid.cellSize.y);
                }

                list._templateSizes.Clear();
                Remove(grid);
            }
            else if (content.TryGetComponent<HorizontalOrVerticalLayoutGroup>(out var group) && group.enabled)
            {
                list._spacing = group.spacing;
                list.TakePadding(group.padding, group.childAlignment, vertical);
                Remove(group);
            }

            if (content.TryGetComponent<ContentSizeFitter>(out var fitter))
                Remove(fitter);

            return list;
        }

        /// <summary>
        /// Gives a type one fixed cell instead of copies: this cell, inside the content, is shown when its item is in
        /// view and hidden when not. Only one item of a pinned type can be in the list.
        /// </summary>
        public void Pin(int type, RectTransform cell)
        {
            var content = Ready().content;

            if (cell.parent != content)
                cell.SetParent(content, false);

            _pinned[type] = cell;

            if (IndexOfCell(cell) < 0)
                cell.gameObject.SetActive(false);
        }

        public void SetTemplates(params RectTransform[] templates)
        {
            _templates = templates ?? Array.Empty<RectTransform>();
            Clear();

            // Pooled cells are copies of the old templates.
            foreach (var pool in _pools)
            {
                foreach (var cell in pool)
                {
                    if (cell != null)
                        Kill(cell.gameObject);
                }
            }

            _pools.Clear();
            _templateSizes.Clear();
            _built = false;
        }

        /// <summary>Shows a list. Same as <see cref="Reload"/> when the source is the one already shown.</summary>
        public void SetSource(IRecyclingListSource source)
        {
            if (!ReferenceEquals(source, _source))
                Clear();

            _source = source;
            Reload();
        }

        /// <summary>
        /// Lays the list out again after its count, types or sizes changed. Keeps the scroll (inside the new length) and
        /// the cells of items that kept their type, so their running tweens go on.
        /// </summary>
        public void Reload()
        {
            Ready();

            if (_source == null)
            {
                Clear();
                _built = false;

                // Without this the content stays as long as the last list and still scrolls.
                if (_layout.ContentSize > 0f)
                {
                    _layout.Build(0, _columns, _sizeOf, _spacing, _paddingStart, _paddingEnd);
                    SetUpContent(0f);
                }

                return;
            }

            _sizeOf ??= SizeOf;
            var offset = Offset;
            _layout.Build(_source.Count, _columns, _sizeOf, _spacing, _paddingStart, _paddingEnd);
            SetUpContent(_layout.Clamp(offset, ViewportLength));

            _placedCross = ViewportCross;
            _kept.Clear();

            foreach (var shown in _shown)
            {
                if (shown.Index < _source.Count && _source.TypeOf(shown.Index) == shown.Type)
                {
                    Place(shown.Cell, shown.Index);
                    _source.Bind(shown.Cell, shown.Index);
                    _kept.Add(shown);
                }
                else
                {
                    Recycle(shown);
                }
            }

            _shown.Clear();
            _shown.AddRange(_kept);
            _built = true;
            UpdateVisible();
        }

        /// <summary>Fills the cells in view again, for items whose looks changed but not their count, type or size.</summary>
        public void Refresh()
        {
            if (_source == null)
                return;

            foreach (var shown in _shown)
                _source.Bind(shown.Cell, shown.Index);
        }

        public void RefreshItem(int index)
        {
            if (_source != null && TryGetCell(index, out var cell))
                _source.Bind(cell, index);
        }

        /// <summary>Scrolls so the item's line sits at the viewport's start, middle or end, as far as the content allows.</summary>
        public void ScrollTo(int index, ListAlign align = ListAlign.Start)
        {
            Ready().StopMovement();
            Offset = _layout.OffsetFor(index, ViewportLength, align);
        }

        public void ScrollToStart()
        {
            Ready().StopMovement();
            Offset = 0f;
        }

        public void ScrollToEnd()
        {
            Ready().StopMovement();
            Offset = MaxOffset;
        }

        public bool TryGetCell(int index, out RectTransform cell)
        {
            foreach (var shown in _shown)
            {
                if (shown.Index != index)
                    continue;

                cell = shown.Cell;
                return true;
            }

            cell = null;
            return false;
        }

        /// <summary>The item a cell (or anything inside it) shows now; -1 when it is not a cell in view.</summary>
        public int IndexOf(Component part)
        {
            if (part == null)
                return -1;

            var content = Ready().content;
            var transform = part.transform;

            while (transform != null && transform.parent != content)
                transform = transform.parent;

            return IndexOfCell(transform);
        }

        private int IndexOfCell(Transform cell)
        {
            foreach (var shown in _shown)
            {
                if (shown.Cell == cell)
                    return shown.Index;
            }

            return -1;
        }

        /// <summary>Gives cells to the items in view and takes them from the ones that left. The scroll calls it.</summary>
        public void UpdateVisible()
        {
            if (!_built || _source == null)
                return;

            if (!_layout.Visible(Offset, ViewportLength, _buffer, out var first, out var last))
            {
                first = 0;
                last = -1;
            }

            CheckPinned(first, last);

            // Recycle first, so the items coming in take these cells instead of making new ones.
            _kept.Clear();

            foreach (var shown in _shown)
            {
                if (shown.Index < first || shown.Index > last)
                    Recycle(shown);
                else
                    _kept.Add(shown);
            }

            // The viewport got wider or narrower: the cells that stay are still aligned in the old room.
            var cross = ViewportCross;

            if (!Mathf.Approximately(cross, _placedCross))
            {
                _placedCross = cross;

                foreach (var shown in _kept)
                    Place(shown.Cell, shown.Index);
            }

            _shown.Clear();
            var next = 0;

            for (var index = first; index <= last; index++)
            {
                if (next < _kept.Count && _kept[next].Index == index)
                    _shown.Add(_kept[next++]);
                else
                    _shown.Add(Spawn(index));
            }

            _kept.Clear();
            _visibleCells.Clear();

            foreach (var shown in _shown)
                _visibleCells.Add(shown.Cell);
        }

        /// <summary>Sends every cell back to its pool.</summary>
        public void Clear()
        {
            foreach (var shown in _shown)
                Recycle(shown);

            _shown.Clear();
            _visibleCells.Clear();
        }

        private bool HasTemplates(RectTransform[] templates)
        {
            if (_templates.Length != templates.Length)
                return false;

            for (var i = 0; i < templates.Length; i++)
            {
                if (_templates[i] != templates[i])
                    return false;
            }

            return true;
        }

        private ScrollRect Ready()
        {
            if (_scroll != null)
                return _scroll;

            _scroll = GetComponent<ScrollRect>();
            _scroll.onValueChanged.AddListener(OnScrolled);

            foreach (var template in _templates)
            {
                if (template != null)
                    template.gameObject.SetActive(false);
            }

            return _scroll;
        }

        private void OnScrolled(Vector2 _) => UpdateVisible();

        private float SizeOf(int index)
        {
            var size = _source.SizeOf(index);

            if (size > 0f)
                return size;

            var template = TemplateSize(_source.TypeOf(index));
            return Vertical ? template.y : template.x;
        }

        private Vector2 TemplateSize(int type)
        {
            if (_pinned.TryGetValue(type, out var pinned))
                return pinned != null ? pinned.rect.size : Vector2.zero;

            while (_templateSizes.Count <= type)
            {
                var template = _templateSizes.Count < _templates.Length ? _templates[_templateSizes.Count] : null;
                _templateSizes.Add(template != null ? template.rect.size : Vector2.zero);
            }

            return _templateSizes[type];
        }

        // Pins the content to the viewport's start, as long as the list and as wide as the viewport.
        private void SetUpContent(float offset)
        {
            var content = _scroll.content;

            if (Vertical)
            {
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
                content.sizeDelta = new Vector2(0f, _layout.ContentSize);
                content.anchoredPosition = new Vector2(0f, offset);
            }
            else
            {
                content.anchorMin = new Vector2(0f, 0f);
                content.anchorMax = new Vector2(0f, 1f);
                content.pivot = new Vector2(0f, 0.5f);
                content.sizeDelta = new Vector2(_layout.ContentSize, 0f);
                content.anchoredPosition = new Vector2(-offset, 0f);
            }
        }

        private void Place(RectTransform cell, int index)
        {
            var vertical = Vertical;
            var line = _layout.LineOf(index);
            var column = index % _layout.Columns;
            var lineStart = _layout.LineStart(line);

            var template = TemplateSize(_source.TypeOf(index));
            var length = SizeOf(index);
            var size = vertical ? new Vector2(template.x, length) : new Vector2(length, template.y);
            var cellCross = vertical ? size.x : size.y;

            // Like a grid layout: the line is the cells side by side, aligned as a whole in the room left by the padding.
            var room = ViewportCross - _crossPaddingStart - _crossPaddingEnd;
            var lineCross = _layout.Columns * cellCross + (_layout.Columns - 1) * _crossSpacing;

            var shift = _crossAlign switch
            {
                ListCrossAlign.Center => (room - lineCross) / 2f,
                ListCrossAlign.End => room - lineCross,
                _ => 0f,
            };

            var slotStart = _crossPaddingStart + column * (cellCross + _crossSpacing);

            // Anchored on the content's top left corner; the pivot decides where in the cell that point is.
            cell.anchorMin = new Vector2(0f, 1f);
            cell.anchorMax = new Vector2(0f, 1f);
            cell.sizeDelta = size;
            var pivot = cell.pivot;

            cell.anchoredPosition = vertical
                ? new Vector2(slotStart + shift + pivot.x * size.x, -lineStart - (1f - pivot.y) * size.y)
                : new Vector2(lineStart + pivot.x * size.x, -(slotStart + shift) - (1f - pivot.y) * size.y);
        }

        // Before any cell moves, so a wrong source throws with the cells still in order.
        private void CheckPinned(int first, int last)
        {
            if (_pinned.Count == 0)
                return;

            for (var index = first; index < last; index++)
            {
                var type = _source.TypeOf(index);

                if (!_pinned.TryGetValue(type, out var cell))
                    continue;

                for (var other = index + 1; other <= last; other++)
                {
                    if (_pinned.TryGetValue(_source.TypeOf(other), out var otherCell) && otherCell == cell)
                        throw new InvalidOperationException($"{name}: two items of pinned type {type} are in view.");
                }
            }
        }

        private Shown Spawn(int index)
        {
            var type = _source.TypeOf(index);
            var cell = Take(type);
            cell.gameObject.SetActive(true);
            Place(cell, index);
            _source.Bind(cell, index);
            return new Shown { Index = index, Type = type, Cell = cell };
        }

        private RectTransform Take(int type)
        {
            if (_pinned.TryGetValue(type, out var pinned))
                return pinned;

            while (_pools.Count <= type)
                _pools.Add(new Stack<RectTransform>());

            if (_pools[type].Count > 0)
                return _pools[type].Pop();

            if (type < 0 || type >= _templates.Length || _templates[type] == null)
                throw new InvalidOperationException($"{name}: the list has no template for type {type}.");

            var template = _templates[type];
            var cell = Instantiate(template, _scroll.content, false);
            cell.name = $"{template.name}_{++_made}";
            CellCreated?.Invoke(cell, type);
            return cell;
        }

        private void Recycle(Shown shown)
        {
            if (shown.Cell == null)
                return;

            shown.Cell.gameObject.SetActive(false);

            if (_pinned.ContainsKey(shown.Type))
                return;

            while (_pools.Count <= shown.Type)
                _pools.Add(new Stack<RectTransform>());

            _pools[shown.Type].Push(shown.Cell);
        }

        private void TakePadding(RectOffset padding, TextAnchor alignment, bool vertical)
        {
            _paddingStart = vertical ? padding.top : padding.left;
            _paddingEnd = vertical ? padding.bottom : padding.right;
            _crossPaddingStart = vertical ? padding.left : padding.top;
            _crossPaddingEnd = vertical ? padding.right : padding.bottom;

            // TextAnchor runs Upper Left, Upper Center, Upper Right, Middle Left... : column and row of a 3x3 grid.
            var step = vertical ? (int)alignment % 3 : (int)alignment / 3;
            _crossAlign = (ListCrossAlign)step;
        }

        private static void Remove(Behaviour behaviour)
        {
            behaviour.enabled = false;
            Kill(behaviour);
        }

        private static void Kill(UnityEngine.Object target)
        {
            if (Application.isPlaying)
                Destroy(target);
            else
                DestroyImmediate(target);
        }
    }
}
