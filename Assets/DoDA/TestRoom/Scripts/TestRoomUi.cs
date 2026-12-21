using UnityEngine;
using UnityEngine.UIElements;

namespace DoDA.TestRoom
{
    /// <summary>
    /// Shared UI Toolkit builders for the temporary test-room screens
    /// (<see cref="InventoryScreenController"/> and <see cref="RoseReturnPanel"/>).
    /// Static helpers only; nothing creates an instance of this class.
    /// </summary>
    internal static class TestRoomUi
    {
        /// <summary>Sets the same width and color on all four borders of an element.</summary>
        internal static void SetBorder(VisualElement ve, float width, Color color)
        {
            ve.style.borderLeftWidth = width;
            ve.style.borderRightWidth = width;
            ve.style.borderTopWidth = width;
            ve.style.borderBottomWidth = width;
            ve.style.borderLeftColor = color;
            ve.style.borderRightColor = color;
            ve.style.borderTopColor = color;
            ve.style.borderBottomColor = color;
        }

        /// <summary>
        /// Builds the hidden full-screen dimmed overlay inside the UIDocument root, with a bordered
        /// column panel centered in it. Returns the overlay root; the panel comes back through <paramref name="panel"/>.
        /// </summary>
        internal static VisualElement BuildOverlay(VisualElement docRoot, out VisualElement panel)
        {
            docRoot.style.flexGrow = 1f;
            docRoot.pickingMode = PickingMode.Ignore;

            VisualElement root = new VisualElement();
            root.style.position = Position.Absolute;
            root.style.left = 0f;
            root.style.top = 0f;
            root.style.right = 0f;
            root.style.bottom = 0f;
            root.style.alignItems = Align.Center;
            root.style.justifyContent = Justify.Center;
            root.style.backgroundColor = new Color(0f, 0f, 0f, 0.65f);
            root.style.display = DisplayStyle.None;
            docRoot.Add(root);

            panel = new VisualElement();
            panel.style.flexDirection = FlexDirection.Column;
            panel.style.paddingLeft = 14f;
            panel.style.paddingRight = 14f;
            panel.style.paddingTop = 12f;
            panel.style.paddingBottom = 12f;
            panel.style.backgroundColor = new Color(0.08f, 0.09f, 0.11f, 0.97f);
            SetBorder(panel, 1f, new Color(0.4f, 0.45f, 0.5f, 1f));
            root.Add(panel);
            return root;
        }
    }
}
