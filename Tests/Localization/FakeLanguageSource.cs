using System.Collections.Generic;
using System.Linq;
using PocketKit.Localization;

namespace PocketKit.Tests
{
    internal sealed class FakeLanguageSource : ILanguageSource
    {
        private readonly Dictionary<string, Dictionary<string, string>> _texts = new Dictionary<string, Dictionary<string, string>>();

        public FakeLanguageSource(params string[] codes)
        {
            Languages = codes.Select(code => new LanguageInfo(code, code)).ToList();

            foreach (var code in codes)
                _texts[code] = new Dictionary<string, string>();
        }

        public IReadOnlyList<LanguageInfo> Languages { get; }

        public FakeLanguageSource With(string code, string key, string text)
        {
            _texts[code][key] = text;
            return this;
        }

        public IReadOnlyDictionary<string, string> Read(string code) => _texts[code];
    }
}
