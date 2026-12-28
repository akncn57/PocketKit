using System;

namespace PocketKit.RedDots
{
    /// <summary>
    /// One reason for a dot, owned by the feature that knows it (an unclaimed reward, a new week). Lit while
    /// <see cref="Count"/> is above 0. Its <see cref="Path"/> places it in the tree: "shop.reward" also lights
    /// the dot that watches "shop".
    /// </summary>
    public interface IRedDotSource
    {
        /// <summary>Dot separated, like "shop.reward". Fixed for the source's life.</summary>
        string Path { get; }

        /// <summary>How many things wait here; 0 means nothing. A dot only cares whether it is above 0.</summary>
        int Count { get; }

        /// <summary>Raised when <see cref="Count"/> changes.</summary>
        event Action Changed;
    }

    /// <summary>A source the feature sets by hand. The simplest way to light a dot.</summary>
    public sealed class RedDotFlag : IRedDotSource
    {
        private int _count;

        public string Path { get; }

        public event Action Changed;

        public int Count
        {
            get => _count;
            set
            {
                value = Math.Max(0, value);

                if (_count == value)
                    return;

                _count = value;
                Changed?.Invoke();
            }
        }

        /// <summary>Count 1 or 0.</summary>
        public bool IsLit
        {
            get => _count > 0;
            set => Count = value ? 1 : 0;
        }

        public RedDotFlag(string path, int count = 0)
        {
            Path = RedDotPath.Check(path);
            _count = Math.Max(0, count);
        }
    }
}
