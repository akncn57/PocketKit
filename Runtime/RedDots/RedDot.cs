using System;
using UnityEngine;

namespace PocketKit.RedDots
{
    /// <summary>
    /// Shows a dot while its path is lit. Put it on a button and give the dot object; the scope binds it to the board
    /// (PocketKit.RedDots.DI) or code calls <see cref="Bind"/>. It only reacts to the board, no frame updates.
    /// </summary>
    public sealed class RedDot : MonoBehaviour
    {
        [Tooltip("The path this dot watches, like \"shop\". It also lights for anything under it " +
                 "(\"shop.reward\").")]
        [SerializeField] private string _path;

        [Tooltip("Shown while the path is lit, hidden otherwise. The dot's own art; usually a child of the button.")]
        [SerializeField] private GameObject _dot;

        private IDisposable _watch;

        public string Path => _path;

        /// <summary>The dot's art; setting it shows or hides it at once.</summary>
        public GameObject Dot
        {
            get => _dot;
            set
            {
                _dot = value;

                if (_dot != null)
                    _dot.SetActive(LastCount > 0);
            }
        }

        public bool IsBound => _watch != null;
        public int LastCount { get; private set; }

        /// <summary>The path's count each time it changes, also on bind. For a number on the dot.</summary>
        public event Action<int> CountChanged;

        /// <summary>Starts watching the board; binding again moves the dot to the new board.</summary>
        public void Bind(RedDotBoard board)
        {
            Unbind();

            if (board == null || string.IsNullOrEmpty(_path))
            {
                Show(0);
                return;
            }

            _watch = board.Watch(_path, Show);
        }

        /// <summary>Watches another path, for dots made from code (list rows).</summary>
        public void Bind(RedDotBoard board, string path)
        {
            _path = path;
            Bind(board);
        }

        public void Unbind()
        {
            _watch?.Dispose();
            _watch = null;
        }

        private void Show(int count)
        {
            LastCount = count;

            if (_dot != null)
                _dot.SetActive(count > 0);

            CountChanged?.Invoke(count);
        }

        private void OnDestroy() => Unbind();
    }
}
