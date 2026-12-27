[PocketKit](../README.md) · [Getting started](getting-started.md) · [Guide](index.md) · [Architecture](architecture.md) · [iOS & Android](mobile.md)

# RecyclingList

A list of hundreds of rows for the cost of the rows on screen.

![A row that leaves the screen is handed to the next item](images/how-recycling.gif)

| | |
|---|---|
| Assemblies | PocketKit.RecyclingList |
| Needs | uGUI |
| Source | Runtime/RecyclingList |

## What it is for

A leaderboard of 1,000 players in a normal `ScrollRect` means 1,000 rows in memory, though the player sees eight. It opens
slowly and stutters on a cheap phone. This list makes only the rows that fit on the screen and uses them again and again.

Use it for **long or growing lists**: leaderboards, inventories, level maps, shops. A menu with six buttons does not need it.

## How it works

1. The list asks your source how many items there are, and makes the content that long.
2. It makes a cell only for the items in view.
3. When a cell leaves the screen, it moves to the other end and gets the next item.
4. Each time, the list calls your `Bind(cell, index)`: "show item 57 in this cell".

## Step by step

**1. Build a normal Scroll View** (`UI → Scroll View`), vertical or horizontal. Keep its content without a layout group and a
size fitter.

**2. Make one row** and turn it off. This is the template. Give it a script that fills it:

```csharp
public sealed class ScoreRow : MonoBehaviour
{
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _points;
    [SerializeField] private Button _button;

    public Button Button => _button;

    public void Show(string player, int points)
    {
        _name.text = player;
        _points.SetText("{0}", points);
    }
}
```

**3. Add `RecyclingListView`** to the object with the `ScrollRect`, and drag the row into **Templates**. Set the spacing there.

**4. Tell it what to show**

```csharp
using System.Collections.Generic;
using PocketKit.RecyclingList;
using UnityEngine;

public sealed class ScoreList : MonoBehaviour, IRecyclingListSource
{
    [SerializeField] private RecyclingListView _list;

    private IReadOnlyList<Score> _scores;   // your own data, with a Name and Points

    public int Count => _scores.Count;
    public int TypeOf(int index) => 0;      // the first template
    public float SizeOf(int index) => 0f;   // 0: as long as the template

    public void Bind(RectTransform cell, int index) =>
        cell.GetComponent<ScoreRow>().Show(_scores[index].Name, _scores[index].Points);

    public void Show(IReadOnlyList<Score> scores)
    {
        _scores = scores;
        _list.SetSource(this);
    }
}
```

**5. Buttons in a row.** Connect them once, when the cell is made, and ask which item it shows when it is tapped:

```csharp
private void Awake() => _list.CellCreated += (cell, _) =>
    cell.GetComponent<ScoreRow>().Button.onClick.AddListener(() => Open(_scores[_list.IndexOf(cell)]));
```

**Already have a list?** `RecyclingListView.Adopt(scroll, template)` turns it into a recycling one and takes over the spacing of
its layout group.

## What to call when

| You want to | Call |
|---|---|
| show a list, or another one | `SetSource(source)` |
| add, remove or resize items | `Reload()` |
| change how the items in view look | `Refresh()`, or `RefreshItem(index)` for one |
| jump to an item | `ScrollTo(index, ListAlign.Center)` |
| find the cell of an item | `TryGetCell(index, out var cell)` |

## Common mistakes

| What you see | Why |
|---|---|
| A row shows a leftover, such as another player's badge | `Bind` turns it on for some items and never off. Set everything, every time. |
| A tap opens the wrong item | The index was stored in the row. Ask `IndexOf(cell)` at the moment of the tap. |
| One tap opens several items | The listener is added in `Bind`, so it piles up. Add it in `CellCreated`. |
| New items do not appear | The data changed but the list was not told. Call `Reload()`. |

## Details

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
