using System;
using System.Collections.Generic;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace PocketKit.Localization.Editor
{
    /// <summary>
    /// The searchable list behind a <see cref="LocalizationKey"/> field: groups first, then keys with their text.
    /// </summary>
    internal sealed class LocalizationKeyPicker : AdvancedDropdown
    {
        private sealed class Item : AdvancedDropdownItem
        {
            public readonly string Key;

            public Item(string key, string name) : base(name) => Key = key;
        }

        private readonly LocalizationSheet _sheet;
        private readonly Action<string> _picked;

        public LocalizationKeyPicker(LocalizationSheet sheet, Action<string> picked) : base(new AdvancedDropdownState())
        {
            _sheet = sheet;
            _picked = picked;
            minimumSize = new Vector2(320f, 320f);
        }

        protected override AdvancedDropdownItem BuildRoot()
        {
            var root = new AdvancedDropdownItem("Keys");
            var groups = new Dictionary<string, AdvancedDropdownItem>();
            root.AddChild(new Item(string.Empty, "(none)"));

            foreach (var key in _sheet.Keys)
            {
                var group = LocalizationSheet.GroupOf(key);

                if (!groups.TryGetValue(group, out var parent))
                {
                    groups[group] = parent = new AdvancedDropdownItem(group);
                    root.AddChild(parent);
                }

                // The search looks at names, so the text in it makes a key findable by what it says.
                var text = _sheet.Text(_sheet.Source, key).Replace('\n', ' ');
                parent.AddChild(new Item(key, text.Length == 0 ? key : $"{key}  —  {text}"));
            }

            return root;
        }

        protected override void ItemSelected(AdvancedDropdownItem item)
        {
            if (item is Item picked)
                _picked(picked.Key);
        }
    }
}
