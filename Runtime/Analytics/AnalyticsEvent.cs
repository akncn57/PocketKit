using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PocketKit.Analytics
{
    public enum AnalyticsValueKind
    {
        Text,
        Whole,
        Fraction,
    }

    /// <summary>One piece of information on an event.</summary>
    public readonly struct AnalyticsValue
    {
        public readonly string Name;
        public readonly AnalyticsValueKind Kind;
        public readonly string Text;
        public readonly long Whole;
        public readonly double Fraction;

        private AnalyticsValue(string name, AnalyticsValueKind kind, string text, long whole, double fraction)
        {
            Name = name;
            Kind = kind;
            Text = text;
            Whole = whole;
            Fraction = fraction;
        }

        public static AnalyticsValue Of(string name, string text) => new AnalyticsValue(name, AnalyticsValueKind.Text, text, 0L, 0d);

        public static AnalyticsValue Of(string name, long whole) => new AnalyticsValue(name, AnalyticsValueKind.Whole, null, whole, 0d);

        public static AnalyticsValue Of(string name, double fraction) => new AnalyticsValue(name, AnalyticsValueKind.Fraction, null, 0L, fraction);

        /// <summary>The value as text, whatever its kind.</summary>
        public override string ToString()
        {
            switch (Kind)
            {
                case AnalyticsValueKind.Whole: return Whole.ToString(CultureInfo.InvariantCulture);
                case AnalyticsValueKind.Fraction: return Fraction.ToString("0.###", CultureInfo.InvariantCulture);
                default: return Text;
            }
        }
    }

    /// <summary>
    /// Something that happened, with what is worth knowing about it. Knows nothing of who it is sent to, so tests can
    /// read it: <c>new AnalyticsEvent("run_end").With("map", "harbor").With("kills", 120)</c>.
    /// </summary>
    public sealed class AnalyticsEvent
    {
        private readonly List<AnalyticsValue> _values = new List<AnalyticsValue>();

        public AnalyticsEvent(string name) => Name = name ?? string.Empty;

        public string Name { get; }

        public IReadOnlyList<AnalyticsValue> Values => _values;

        /// <summary>An empty text is left out: the reports show it as "not set", which is what it is.</summary>
        public AnalyticsEvent With(string name, string value)
        {
            if (!string.IsNullOrEmpty(value))
                _values.Add(AnalyticsValue.Of(name, value));

            return this;
        }

        public AnalyticsEvent With(string name, long value)
        {
            _values.Add(AnalyticsValue.Of(name, value));
            return this;
        }

        public AnalyticsEvent With(string name, double value)
        {
            _values.Add(AnalyticsValue.Of(name, value));
            return this;
        }

        /// <summary>1 or 0, so the reports can add them up.</summary>
        public AnalyticsEvent With(string name, bool value) => With(name, value ? 1L : 0L);

        /// <returns>False when the event does not carry it.</returns>
        public bool TryGet(string name, out AnalyticsValue found)
        {
            foreach (var value in _values)
            {
                if (value.Name != name)
                    continue;

                found = value;
                return true;
            }

            found = default;
            return false;
        }

        public override string ToString()
        {
            var text = new StringBuilder(Name);

            for (var i = 0; i < _values.Count; i++)
                text.Append(i == 0 ? " (" : ", ").Append(_values[i].Name).Append('=').Append(_values[i]);

            if (_values.Count > 0)
                text.Append(')');

            return text.ToString();
        }
    }
}
