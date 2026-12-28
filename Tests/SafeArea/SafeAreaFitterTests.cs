using NUnit.Framework;
using PocketKit.SafeArea;
using UnityEngine;

namespace PocketKit.Tests
{
    public class SafeAreaFitterTests
    {
        private GameObject _root;
        private RectTransform _rect;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Safe Area", typeof(RectTransform));
            _rect = (RectTransform)_root.transform;
            _rect.offsetMin = new Vector2(5f, 5f);
            _rect.offsetMax = new Vector2(-5f, -5f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void Fit_StretchesOverTheSafeAreaInScreenFractions()
        {
            SafeAreaFitter.Fit(_rect, new Rect(0f, 100f, 1000f, 1700f), 1000, 2000);

            Assert.AreEqual(new Vector2(0f, 0.05f), _rect.anchorMin);
            Assert.AreEqual(new Vector2(1f, 0.9f), _rect.anchorMax);
            Assert.AreEqual(Vector2.zero, _rect.offsetMin);
            Assert.AreEqual(Vector2.zero, _rect.offsetMax);
        }

        [Test]
        public void Fit_WithNoScreenSize_LeavesTheRectAlone()
        {
            var anchorMin = _rect.anchorMin;

            SafeAreaFitter.Fit(_rect, new Rect(0f, 100f, 1000f, 1700f), 0, 0);

            Assert.AreEqual(anchorMin, _rect.anchorMin);
            Assert.AreEqual(new Vector2(5f, 5f), _rect.offsetMin);
        }

        [Test]
        public void Refit_FitsEveryAreaAndSkipsAnEmptySlot()
        {
            var canvas = new GameObject("Canvas", typeof(RectTransform));

            try
            {
                var second = (RectTransform)new GameObject("Second", typeof(RectTransform)).transform;
                second.SetParent(canvas.transform);
                _rect.SetParent(canvas.transform);

                var fitter = canvas.AddComponent<SafeAreaFitter>();
                var serialized = new UnityEditor.SerializedObject(fitter);
                var areas = serialized.FindProperty("_areas");
                areas.arraySize = 3;
                areas.GetArrayElementAtIndex(0).objectReferenceValue = _rect;
                areas.GetArrayElementAtIndex(2).objectReferenceValue = second;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                fitter.Refit();

                var min = new Vector2(Screen.safeArea.xMin / Screen.width, Screen.safeArea.yMin / Screen.height);
                var max = new Vector2(Screen.safeArea.xMax / Screen.width, Screen.safeArea.yMax / Screen.height);

                foreach (var area in new[] { _rect, second })
                {
                    Assert.AreEqual(min, area.anchorMin);
                    Assert.AreEqual(max, area.anchorMax);
                    Assert.AreEqual(Vector2.zero, area.offsetMin);
                    Assert.AreEqual(Vector2.zero, area.offsetMax);
                }
            }
            finally
            {
                _root.transform.SetParent(null);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void Fit_WithNoRect_DoesNothing()
        {
            Assert.DoesNotThrow(() => SafeAreaFitter.Fit(null, new Rect(0f, 0f, 10f, 10f), 10, 10));
        }
    }
}
