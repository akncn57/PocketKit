[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# RecyclingList

A list of hundreds of rows for the cost of the rows on screen.

![A row that leaves the screen is handed to the next item](images/how-recycling.gif)

| | |
|---|---|
| Assemblies | PocketKit.RecyclingList |
| Needs | uGUI |
| Source | Runtime/RecyclingList |

## Use

Recycling lists for uGUI. Only the items in view have a cell; a cell that leaves the view is given to the next
item that comes in, so a list of hundreds costs as much as the rows on screen. `RecyclingListView` sits next to the
`ScrollRect`, the game says what the list holds through an `IRecyclingListSource`.

```csharp
public sealed class ScoreList : MonoBehaviour, IRecyclingListSource
{
    [SerializeField] private RecyclingListView _list;         // its templates: one inactive row
    private IReadOnlyList<Score> _scores;

    public int Count => _scores.Count;
    public int TypeOf(int index) => 0;                        // which template
    public float SizeOf(int index) => 0f;                     // length along the scroll; 0 = the template's
    public void Bind(RectTransform cell, int index) => cell.GetComponent<ScoreRow>().Show(_scores[index]);

    private void Awake() => _list.CellCreated += (cell, _) =>   // once per cell, not per item
        cell.GetComponent<ScoreRow>().Button.onClick.AddListener(() => Open(_scores[_list.IndexOf(cell)]));

    public void Show(IReadOnlyList<Score> scores)
    {
        _scores = scores;
        _list.SetSource(this);                                // same source again = Reload
    }
}
```

- **Never store the item's index in a cell.** The cell shows other items later; ask `IndexOf(cell)` when it is
  tapped. Any part inside the cell works too; -1 means it is not in view.
- **An item out of view has no cell.** Use `TryGetCell` before playing an effect on an item, or `ScrollTo` first.
- **`Bind` sets everything the cell shows**, since the cell may come from any other item.
- **Templates** are inactive cells anywhere in the scene; an item's type is its index in the list of templates.
- **Layout:** the view sizes the content and places the cells itself, so the content has no layout group or size
  fitter. Spacing, padding and alignment are on the `RecyclingListView`; `Columns` above 1 makes a grid. Vertical
  lists run top down, horizontal ones left to right. `Buffer` gives cells to items a little beyond the edges.
- **Adopt:** `RecyclingListView.Adopt(scroll, templates)` turns an existing list into a recycling one: adds the
  `RecyclingListView`, takes the spacing, padding, alignment and columns of the content's layout group (a grid also
  gives the templates its cell size), then removes the group and the `ContentSizeFitter`. Safe to call again, so it
  can stay in `Awake`; other templates than it has empty a shown list until the next `Reload`. A grid's fixed count
  is taken only across the scroll (columns in a vertical list, rows in a horizontal one); otherwise one per line.
- **Pin:** `Pin(type, cell)` gives a type one fixed cell that is never copied, for a footer or a bonus column with
  its own references. It is shown while its item is in view. The list may hold only one item of a pinned
  type; two in view throw.
- **Reload** when the count, types or sizes changed: lays the list out again, keeps the scroll inside the new length
  and keeps the cells of items whose type stayed, so their tweens go on. **Refresh** (or `RefreshItem`) when only the
  looks changed: binds the cells in view again, no layout.
- **Scrolling:** `ScrollTo(index, ListAlign)`, `ScrollToStart`, `ScrollToEnd` jump at once. For a smooth scroll
  tween `Offset` (0 to `MaxOffset`); the scrollbar and the cells follow.
- `RecyclingListLayout` is the arithmetic on its own (line positions, visible range) and runs without a scene.
