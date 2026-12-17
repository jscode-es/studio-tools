using NUnit.Framework;
using Studio.Editor.UI;
using UnityEngine.UIElements;

namespace Studio.Editor.Tests
{
    public sealed class StudioStateViewTests
    {
        [Test]
        public void New_IsHidden()
        {
            var view = new StudioStateView();

            Assert.AreEqual(StudioStateView.StateKind.Hidden, view.Kind);
            Assert.AreEqual(DisplayStyle.None, view.style.display.value);
        }

        [Test]
        public void ShowLoading_WithCancel_ShowsTheCancelButton()
        {
            var view = new StudioStateView();
            var cancelled = false;

            view.ShowLoading("Reading assets", () => cancelled = true, 0.25f);

            Assert.AreEqual(StudioStateView.StateKind.Loading, view.Kind);
            Assert.IsTrue(view.CanCancel);
            Assert.IsTrue(view.HasProgress);
            Assert.IsFalse(view.HasAction);
            Assert.AreEqual("Reading assets", view.Message);
            Assert.IsFalse(cancelled);
        }

        [Test]
        public void ShowLoading_WithoutCancelOrProgress_ShowsNeither()
        {
            var view = new StudioStateView();

            view.ShowLoading("Working");

            Assert.IsFalse(view.CanCancel);
            Assert.IsFalse(view.HasProgress);
        }

        [Test]
        public void SetProgress_OnlyAppliesWhileLoading()
        {
            var view = new StudioStateView();
            view.ShowEmpty("Nothing", "Empty");

            view.SetProgress(0.5f);

            Assert.IsFalse(view.HasProgress);
        }

        [Test]
        public void ShowEmpty_WithAction_ShowsTheButton()
        {
            var view = new StudioStateView();

            view.ShowEmpty("No modules", "Install one.", "Open Module Manager", () => { });

            Assert.AreEqual(StudioStateView.StateKind.Empty, view.Kind);
            Assert.IsTrue(view.HasAction);
            Assert.AreEqual("Open Module Manager", view.ActionLabel);
            Assert.AreEqual("No modules", view.Title);
            Assert.IsFalse(view.CanCancel);
        }

        [Test]
        public void ShowEmpty_WithALabelButNoAction_ShowsNoButton()
        {
            var view = new StudioStateView();

            view.ShowEmpty("No modules", "Install one.", "Open", null);

            Assert.IsFalse(view.HasAction);
        }

        [Test]
        public void ShowError_UsesTheDefaultTitle()
        {
            var view = new StudioStateView();

            view.ShowError("The file is missing.", "Retry", () => { });

            Assert.AreEqual(StudioStateView.StateKind.Error, view.Kind);
            Assert.AreEqual("Something went wrong", view.Title);
            Assert.IsTrue(view.HasAction);
        }

        [Test]
        public void Hide_ClearsEverything()
        {
            var view = new StudioStateView();
            view.ShowLoading("Working", () => { }, 0.5f);

            view.Hide();

            Assert.AreEqual(StudioStateView.StateKind.Hidden, view.Kind);
            Assert.IsFalse(view.CanCancel);
            Assert.AreEqual(string.Empty, view.Message);
            Assert.AreEqual(DisplayStyle.None, view.style.display.value);
        }
    }
}
