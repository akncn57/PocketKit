using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PocketKit.Demo
{
    /// <summary>One cell of the list. It shows another player whenever the list hands it to another item.</summary>
    public sealed class LeaderboardRow : MonoBehaviour
    {
        // Serialized, so the references survive when the list copies the template.
        [SerializeField] private Image _badge;
        [SerializeField] private TMP_Text _rank;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _wins;
        [SerializeField] private TMP_Text _score;

        internal static RectTransform CreateTemplate(Transform parent)
        {
            var row = DemoUi.Rect("Row", parent, new Vector2(960f, 148f));
            row.Box(DemoUi.Panel, 36f);

            var view = row.gameObject.AddComponent<LeaderboardRow>();
            var badge = DemoUi.Rect("Badge", row, new Vector2(100f, 100f)).At(0f, 0.5f, 28f, 0f);
            view._badge = badge.Box(DemoUi.Blue, 50f);
            view._rank = DemoUi.Rect("Rank", badge, Vector2.zero).Fill(8f, 8f, 8f, 8f).Label(42f, DemoUi.Navy);
            view._name = DemoUi.Rect("Name", row, new Vector2(460f, 62f)).At(0f, 0.5f, 160f, 28f)
                .Label(46f, Color.white, TextAlignmentOptions.Left);
            view._wins = DemoUi.Rect("Wins", row, new Vector2(460f, 48f)).At(0f, 0.5f, 160f, -32f)
                .Label(34f, DemoUi.Soft, TextAlignmentOptions.Left);
            view._score = DemoUi.Rect("Score", row, new Vector2(290f, 70f)).At(1f, 0.5f, -36f, 0f)
                .Label(48f, DemoUi.Yellow, TextAlignmentOptions.Right);
            return row;
        }

        public void Show(int rank, string player, string wins, string score)
        {
            _badge.color = rank == 1 ? DemoUi.Yellow : rank == 2 ? DemoUi.Green : rank == 3 ? DemoUi.Coral : DemoUi.Blue;
            _rank.SetText("{0}", rank);
            _name.text = player;
            _wins.text = wins;
            _score.text = score;
        }
    }
}
