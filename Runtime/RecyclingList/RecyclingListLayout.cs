using System;
using System.Collections.Generic;

namespace PocketKit.RecyclingList
{
    /// <summary>Where <see cref="RecyclingListView.ScrollTo"/> puts an item in the viewport.</summary>
    public enum ListAlign
    {
        Start,
        Center,
        End,
    }

    /// <summary>
    /// The arithmetic of a recycling list, without Unity: where each line of items starts along the scroll, how long the content
    /// is and which items a viewport sees. A line holds <see cref="Columns"/> items side by side (1 for a plain list).
    /// Offsets are measured from the content's start: down for a vertical list, right for a horizontal one.
    /// </summary>
    public sealed class RecyclingListLayout
    {
        private readonly List<float> _starts = new List<float>();
        private readonly List<float> _sizes = new List<float>();

        public int Count { get; private set; }

        public int Columns { get; private set; } = 1;

        public int LineCount => _starts.Count;

        public float ContentSize { get; private set; }

        public void Build(int count, int columns, Func<int, float> sizeOf, float spacing, float paddingStart, float paddingEnd)
        {
            Count = Math.Max(0, count);
            Columns = Math.Max(1, columns);
            _starts.Clear();
            _sizes.Clear();

            var position = paddingStart;

            for (var first = 0; first < Count; first += Columns)
            {
                var size = 0f;

                for (var index = first; index < Count && index < first + Columns; index++)
                    size = Math.Max(size, Math.Max(0f, sizeOf(index)));

                if (_starts.Count > 0)
                    position += spacing;

                _starts.Add(position);
                _sizes.Add(size);
                position += size;
            }

            ContentSize = position + paddingEnd;
        }

        public int LineOf(int index) => index / Columns;

        public float LineStart(int line) => _starts[line];

        public float LineSize(int line) => _sizes[line];

        /// <summary>The furthest the content scrolls: 0 when it fits in the viewport.</summary>
        public float MaxOffset(float viewport) => Math.Max(0f, ContentSize - viewport);

        public float Clamp(float offset, float viewport) => Math.Min(Math.Max(offset, 0f), MaxOffset(viewport));

        /// <summary>
        /// The items a viewport at this offset sees, plus <paramref name="buffer"/> beyond each edge. False when it sees
        /// none (an empty list, or only a gap or the padding).
        /// </summary>
        public bool Visible(float offset, float viewport, float buffer, out int first, out int last)
        {
            first = 0;
            last = -1;

            if (LineCount == 0 || viewport <= 0f)
                return false;

            var low = offset - buffer;
            var high = offset + viewport + buffer;

            // The first line that ends after the low edge, then the last line that starts before the high edge.
            var firstLine = FirstLineEndingAfter(low);
            var lastLine = FirstLineStartingAtOrAfter(high) - 1;

            if (firstLine > lastLine)
                return false;

            first = firstLine * Columns;
            last = Math.Min(Count - 1, (lastLine + 1) * Columns - 1);
            return true;
        }

        /// <summary>The offset that puts the item's line at the viewport's start, middle or end, kept inside the content.</summary>
        public float OffsetFor(int index, float viewport, ListAlign align)
        {
            if (LineCount == 0)
                return 0f;

            var line = Math.Min(Math.Max(LineOf(index), 0), LineCount - 1);
            var start = _starts[line];
            var size = _sizes[line];

            var offset = align switch
            {
                ListAlign.Center => start + size / 2f - viewport / 2f,
                ListAlign.End => start + size - viewport,
                _ => start,
            };

            return Clamp(offset, viewport);
        }

        private int FirstLineEndingAfter(float position)
        {
            int low = 0, high = LineCount;

            while (low < high)
            {
                var middle = (low + high) / 2;

                if (_starts[middle] + _sizes[middle] > position)
                    high = middle;
                else
                    low = middle + 1;
            }

            return low;
        }

        private int FirstLineStartingAtOrAfter(float position)
        {
            int low = 0, high = LineCount;

            while (low < high)
            {
                var middle = (low + high) / 2;

                if (_starts[middle] >= position)
                    high = middle;
                else
                    low = middle + 1;
            }

            return low;
        }
    }
}
