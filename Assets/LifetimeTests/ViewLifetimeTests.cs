using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PresentationFlow.Tests
{
    public sealed class ViewLifetimeTests
    {
        public enum Empty { }
        public class A : UIRoot<Empty> { }
        public class Other : UIRoot<Empty> { }
        public class B : UIPanel<Empty>, IUIPageOwner { public RectTransform PageRoot => (RectTransform)transform; }
        public class C : UIPanel<Empty> { }
        public class P : UIPage<Empty> { }
        public class Q : UIPage<Empty> { }
        public class Hint : UIOverlay<Empty> { }

        UIManager ui;
        GameObject layer;
        UIPresentationSpec spec;

        T View<T>(Transform parent = null) where T : UIBase
        {
            var node = new GameObject(typeof(T).Name, typeof(RectTransform));
            node.transform.SetParent(parent ? parent : layer.transform, false);
            var view = node.AddComponent<T>();
            ui.Register(view);
            return view;
        }

        [SetUp]
        public void SetUp()
        {
            layer = new GameObject("Layer", typeof(RectTransform));
            spec = ScriptableObject.CreateInstance<UIPresentationSpec>();
            ui = new UIManager(layer.transform, layer.transform,
                new UIResolver(new UIContext("default", "en"), new UIThemeAssets(null,null,null)),
                new UIPresentationApplier(), 1, overlayLayer:layer.transform);
            View<A>(); View<Other>();
            var panel = View<B>();
            View<C>(); View<P>(panel.transform); View<Q>(panel.transform); View<Hint>();
            ui.SwitchRoot<A>(spec);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(layer);
            Object.DestroyImmediate(spec);
        }

        [Test]
        public void CoveredPanelSurvivesReturnAndReapply()
        {
            var history = new List<string>();
            ui.WhenClosed(ui.CurrentRoot, () => history.Add("root"));
            var panel = ui.PushPanel<B>(spec);
            ui.WhenClosed(panel, () => history.Add("panel"));
            var page = ui.SwitchPage<P>(panel, spec, afterClosed:_ => history.Add("callback"));
            ui.WhenClosed(page, () => history.Add("first"));
            ui.WhenClosed(page, () => history.Add("second"));
            ui.WhenClosed(ui.PushPanel<C>(spec), () => history.Add("top"));
            ui.SetContext(new UIContext("dark","en"));
            Assert.IsEmpty(history);
            ui.PushPanel<B>(spec);
            Assert.AreSame(page, ui.InputOwner);
            CollectionAssert.AreEqual(new[]{"top"}, history);
            ui.PopAllPanels();
            ui.SwitchRoot<A>(spec);
            ui.SwitchRoot<Other>(spec);
            ui.ReleaseAllBindings();
            CollectionAssert.AreEqual(new[]{"top","second","first","callback","panel","root"}, history);
        }

        [Test]
        public void CaptureIsSuspendedWhileCoveredAndReleasedOnPageSwitch()
        {
            int cancelled = 0;
            var b = ui.PushPanel<B>(spec);
            var page = ui.SwitchPage<P>(b, spec);
            var hold = ui.CaptureInput(page, () => cancelled++);
            ui.PushPanel<C>(spec);
            Assert.IsFalse(ui.CancelCapturedInput());
            ui.PopPanel();
            Assert.IsTrue(ui.HasInputCapture);
            ui.SwitchPage<Q>(b, spec);
            ui.SwitchPage<P>(b, spec);
            Assert.IsFalse(ui.HasInputCapture);
            ui.CaptureInput(page, () => cancelled++);
            hold.Dispose();
            Assert.IsTrue(ui.CancelCapturedInput());
            Assert.IsFalse(ui.CancelCapturedInput());
            Assert.IsTrue(ui.InputConsumed);
            Assert.AreEqual(1, cancelled);
        }

        [Test]
        public void OverlayOnlyTakesInputExplicitly()
        {
            var hint = ui.ShowOverlay<Hint>(spec);
            Assert.AreSame(ui.CurrentRoot, ui.InputOwner);
            ui.CaptureInput(hint, () => Assert.Fail("closing should release without cancelling"));
            Assert.AreSame(hint, ui.InputOwner);
            ui.HideAllOverlays();
            Assert.IsFalse(ui.HasInputCapture);
            Assert.AreSame(ui.CurrentRoot, ui.InputOwner);
        }
    }
}
