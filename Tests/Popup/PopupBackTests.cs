using NUnit.Framework;
using PocketKit.Popup;
using UnityEditor;
using UnityEngine;

namespace PocketKit.Tests
{
    public sealed class PopupBackTests
    {
        private GameObject _root;
        private PopupSystem _popups;
        private PopupData _data;

        // Awake has to run outside Play mode too.
        [ExecuteAlways]
        private sealed class BackPopup : PopupBase
        {
            public int Presses { get; private set; }

            protected override void OnBackPressed()
            {
                Presses++;
                base.OnBackPressed();   // no close button: it stays open
            }
        }

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Root", typeof(RectTransform));
            var prefab = new GameObject("Popup", typeof(RectTransform), typeof(CanvasGroup));
            prefab.transform.SetParent(_root.transform, false);
            prefab.AddComponent<BackPopup>();

            _popups = _root.AddComponent<PopupSystem>();
            Set(_popups, "_popupContainer", _root.transform);

            _data = ScriptableObject.CreateInstance<PopupData>();
            Set(_data, "_prefab", prefab);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_data);
        }

        [Test]
        public void WithNothingOpen_TheGameKeepsTheBackButton()
        {
            Assert.That(_popups.HandleBack(), Is.False);
        }

        [Test]
        public void OnlyThePopupOnTopHearsIt()
        {
            var under = _popups.Open<BackPopup>(_data);
            var top = _popups.Open<BackPopup>(_data);

            Assert.That(_popups.HandleBack(), Is.True);
            Assert.That(top.Presses, Is.EqualTo(1));
            Assert.That(under.Presses, Is.Zero);
        }

        [Test]
        public void APopupThatCannotCloseStaysAndStillTakesThePress()
        {
            _popups.Open<BackPopup>(_data);

            Assert.That(_popups.HandleBack(), Is.True);
            Assert.That(_popups.OpenCount, Is.EqualTo(1));
        }

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
