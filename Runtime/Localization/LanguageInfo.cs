using System;
using UnityEngine;

namespace PocketKit.Localization
{
    [Serializable]
    public sealed class LanguageInfo
    {
        [Tooltip("Like \"en\", \"pt\" or \"zh-Hant\".")]
        [SerializeField] private string _code = string.Empty;

        [Tooltip("Written in the language itself, for the settings screen.")]
        [SerializeField] private string _name = string.Empty;

        [SerializeField] private TextAsset _file;

        public LanguageInfo(string code, string name, TextAsset file = null)
        {
            _code = code ?? string.Empty;
            _name = name ?? string.Empty;
            _file = file;
        }

        public string Code => _code;
        public string Name => _name;
        public TextAsset File => _file;
    }
}
