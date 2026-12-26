using UnityEngine;

namespace PocketKit.RecyclingList
{
    /// <summary>
    /// What a <see cref="RecyclingListView"/> shows. The list asks only about the items it needs: their type and size when the
    /// list is laid out, and <see cref="Bind"/> when a cell comes into view.
    /// </summary>
    public interface IRecyclingListSource
    {
        int Count { get; }

        /// <summary>The template the item is copied from, an index into the list's templates. 0 for a list of one kind.</summary>
        int TypeOf(int index);

        /// <summary>
        /// The item's length along the scroll, in the content's units. 0 or less takes its template's length.
        /// In a grid a line is as long as its longest item.
        /// </summary>
        float SizeOf(int index);

        /// <summary>Fills a cell for the item. The same cell is given other items later, so set everything it shows.</summary>
        void Bind(RectTransform cell, int index);
    }
}
