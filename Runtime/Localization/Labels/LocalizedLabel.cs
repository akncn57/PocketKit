using TMPro;
using UnityEngine;

namespace PocketKit.Localization.Labels
{
    /// <summary>
    /// Keeps a text that never changes by itself in the player's language: a button's name, a title. A text that code
    /// writes does not need this.
    /// </summary>
    [AddComponentMenu("Localization/Localized Label")]
    public sealed class LocalizedLabel : MonoBehaviour
    {
        [SerializeField] private LocalizationKey _key;
        [SerializeField] private TMP_Text _text;

        public LocalizationKey Key
        {
            get => _key;
            set
            {
                _key = value;
                LocalizedLabels.Write(this);
            }
        }

        // A closed screen's labels are not kept up; they read the language again when it opens.
        private void OnEnable() => LocalizedLabels.Add(this);

        private void OnDisable() => LocalizedLabels.Remove(this);

        private void Reset() => _text = GetComponent<TMP_Text>();

        internal void Show(ILocalization localization)
        {
            if (_text != null && !_key.IsEmpty)
                _text.text = localization.Get(_key);
        }
    }
}
