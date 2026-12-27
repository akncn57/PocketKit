using System;
using LitMotion;
using NUnit.Framework;
using PocketKit.Popup;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PocketKit.Tests
{
    public sealed class PopupStackTests
    {
        private GameObject _root;
        private GameObject _prefab;
        private PopupSystem _popups;
        private PopupData _data;

        // Awake and OnDestroy have to run outside Play mode too.
        [ExecuteAlways]
        private sealed class PlainPopup : PopupBase
        {
        }

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Root", typeof(RectTransform));
            _prefab = new GameObject("Popup", typeof(RectTransform), typeof(CanvasGroup));
            _prefab.transform.SetParent(_root.transform, false);
            _prefab.AddComponent<PlainPopup>();
            _popups = _root.AddComponent<PopupSystem>();
            _data = PopupData.Create(_prefab);
        }

        [TearDown]
        public void TearDown()
        {
            // The blockers of popups still open go with them.
            IgnoreDestroyOutsidePlayMode();
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_data);
        }

        [Test]
        public void AThrowingClosedListener_DoesNotKeepTheBlockerOrStopTheOthers()
        {
            IgnoreDestroyOutsidePlayMode();
            var heard = 0;
            _popups.Closed += _ => throw new InvalidOperationException("analytics");
            _popups.Closed += _ => heard++;
            var popup = _popups.Open(_data);

            LogAssert.Expect(LogType.Exception, "InvalidOperationException: analytics");
            _popups.Close(popup);

            Assert.That(_popups.HasModalOpen, Is.False);
            Assert.That(heard, Is.EqualTo(1));
        }

        [Test]
        public void AThrowingOpenedListener_StillGivesThePopupBack()
        {
            _popups.Opened += _ => throw new InvalidOperationException("analytics");

            LogAssert.Expect(LogType.Exception, "InvalidOperationException: analytics");

            Assert.That(_popups.Open(_data), Is.Not.Null);
        }

        [Test]
        public void APopupTheGameDestroys_TakesItsBlockerAndUncoversTheOneUnderIt()
        {
            IgnoreDestroyOutsidePlayMode();
            var under = _popups.Open(_data);
            var top = _popups.Open(_data);

            Object.DestroyImmediate(top.gameObject);

            Assert.That(_popups.OpenCount, Is.EqualTo(1));
            Assert.That(under.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));
            Assert.That(_popups.HandleBack(), Is.True);

            Object.DestroyImmediate(under.gameObject);

            Assert.That(_popups.HasModalOpen, Is.False);
            Assert.That(_popups.HandleBack(), Is.False);
        }

        [Test]
        public void APopupCoveredWhileItOpens_FinishesItsAnimationAndStaysHidden()
        {
            var open = new PopupAnimationData { Type = PopupAnimationType.Scale, Duration = 10f, Ease = Ease.Linear };
            var slow = PopupData.Create(_prefab, open);
            var under = _popups.Open(slow);

            _popups.Open(_data);

            // Full size shows that the motion is over, so nothing moves it any more.
            Assert.That(under.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(under.GetComponent<CanvasGroup>().alpha, Is.Zero);
            Object.DestroyImmediate(slow);
        }

        // PopupSystem uses Destroy, which Unity reports as an error in EditMode tests.
        private static void IgnoreDestroyOutsidePlayMode() => LogAssert.ignoreFailingMessages = true;
    }
}
