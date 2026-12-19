using System.Collections.Generic;
using DoDA.Data;
using DoDA.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DoDA.TestRoom
{
    // Ticket 30: the temporary dual-space panel. The left grid is what the player carries and the right grid is the vase return grid.
    // Click a ROSE to select it. With a carried ROSE selected, a click on a vase cell places it there. With a vase ROSE selected,
    // a click on another vase cell moves it, and a click on a carried cell (or the button) takes it out. R rotates, Esc or Tab closes.
    // The panel never says whether a ROSE is right. It shares the inventory screen panel settings and leaves that screen unchanged.
    public sealed class RoseReturnPanel : MonoBehaviour
    {
        private const int CellPixels = 36;

        private RoseReturnSystem system;
        private PlayerInventory player;
        private RoseReturnBook book;
        private FieldInputRouter router;
        private UIDocument document;
        private VisualElement root;
        private VisualElement carriedHost;
        private VisualElement vaseHost;
        private Label vaseTitle;
        private Label statusLabel;
        private VaseReturn vase;
        private InventoryEntry selected;
        private bool selectedInVase;
        private bool built;
        private string statusText = string.Empty;

        private Inventory Carried { get { return player.Loadout.Grid; } }

        private bool IsOpen
        {
            get { return router != null && router.Mode == FieldInputMode.UI && router.UiOwner == RoseReturnSystem.PanelOwner; }
        }

        public void Init(RoseReturnSystem owner, PlayerInventory inventory, RoseReturnBook rose)
        {
            system = owner;
            player = inventory;
            book = rose;
            router = FindFirstObjectByType<FieldInputRouter>();
            document = gameObject.AddComponent<UIDocument>();
            InventoryScreenController screen = FindFirstObjectByType<InventoryScreenController>();
            if (screen != null)
            {
                UIDocument screenDocument = screen.GetComponent<UIDocument>();
                if (screenDocument != null) document.panelSettings = screenDocument.panelSettings;
            }

            if (document.panelSettings == null) Debug.LogWarning("ROSE return: no panel settings found for the return panel.");
            document.sortingOrder = 20f;
            if (router != null) router.ModeChanged += OnModeChanged;
        }

        private void OnDestroy()
        {
            if (router != null) router.ModeChanged -= OnModeChanged;
        }

        private void OnModeChanged(FieldInputMode mode)
        {
            SetVisible(IsOpen);
        }

        private void SetVisible(bool visible)
        {
            if (!built) return;
            root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (visible) Redraw(); else selected = null;
        }

        public void Open(VaseReturn target)
        {
            TryBuild();
            if (!built || router == null)
            {
                system.Say("The return panel is not ready.");
                return;
            }

            vase = target;
            selected = null;
            statusText = "Select a ROSE you carry, then click a cell of the vase grid.";
            system.PrepareVase(target);
            router.SetMode(FieldInputMode.UI, RoseReturnSystem.PanelOwner);
        }

        private void Close()
        {
            if (router != null && IsOpen) router.SetMode(FieldInputMode.Field, null);
        }

        private void Update()
        {
            if (!built) TryBuild();
            if (!IsOpen || Keyboard.current == null) return;
            if (Keyboard.current.escapeKey.wasPressedThisFrame) { Close(); return; }
            if (Keyboard.current.rKey.wasPressedThisFrame) RotateSelected();
        }

        private static Label MakeLabel(string text, int size, bool bold)
        {
            Label l = new Label(text);
            l.style.fontSize = size;
            l.style.color = Color.white;
            l.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            l.style.whiteSpace = WhiteSpace.Normal;
            return l;
        }

        private static void SetBorder(VisualElement ve, float width, Color color)
        {
            ve.style.borderTopWidth = width;
            ve.style.borderBottomWidth = width;
            ve.style.borderLeftWidth = width;
            ve.style.borderRightWidth = width;
            ve.style.borderTopColor = color;
            ve.style.borderBottomColor = color;
            ve.style.borderLeftColor = color;
            ve.style.borderRightColor = color;
        }

        private static VisualElement MakeBox(int x, int y, Color color)
        {
            VisualElement ve = new VisualElement();
            ve.style.position = Position.Absolute;
            ve.style.left = x * CellPixels;
            ve.style.top = y * CellPixels;
            ve.style.width = CellPixels;
            ve.style.height = CellPixels;
            ve.style.backgroundColor = color;
            return ve;
        }

        private Button MakeButton(string text, System.Action action)
        {
            Button b = new Button();
            b.text = text;
            b.clicked += action;
            b.style.marginRight = 8f;
            b.style.marginTop = 6f;
            return b;
        }

        private void TryBuild()
        {
            if (built || document == null) return;
            VisualElement docRoot = document.rootVisualElement;
            if (docRoot == null) return;
            docRoot.style.flexGrow = 1f;
            docRoot.pickingMode = PickingMode.Ignore;

            root = new VisualElement();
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

            VisualElement panel = new VisualElement();
            panel.style.flexDirection = FlexDirection.Column;
            panel.style.paddingLeft = 14f;
            panel.style.paddingRight = 14f;
            panel.style.paddingTop = 12f;
            panel.style.paddingBottom = 12f;
            panel.style.backgroundColor = new Color(0.08f, 0.09f, 0.11f, 0.97f);
            SetBorder(panel, 1f, new Color(0.4f, 0.45f, 0.5f, 1f));
            root.Add(panel);

            panel.Add(MakeLabel("PUT A ROSE BACK (temporary test panel)", 18, true));
            panel.Add(MakeLabel("Click a ROSE to select it. A carried ROSE goes into the vase grid when you click a cell there. A ROSE in the vase grid moves when you click another vase cell, and comes out when you click a cell of your grid. R rotates. Esc or Tab closes.", 12, false));

            VisualElement body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.marginTop = 8f;
            panel.Add(body);

            VisualElement left = new VisualElement();
            left.style.marginRight = 24f;
            left.Add(MakeLabel("You carry", 14, true));
            carriedHost = new VisualElement();
            carriedHost.style.position = Position.Relative;
            carriedHost.style.marginTop = 4f;
            left.Add(carriedHost);
            body.Add(left);

            VisualElement right = new VisualElement();
            vaseTitle = MakeLabel(string.Empty, 14, true);
            right.Add(vaseTitle);
            vaseHost = new VisualElement();
            vaseHost.style.position = Position.Relative;
            vaseHost.style.marginTop = 4f;
            right.Add(vaseHost);
            body.Add(right);

            statusLabel = MakeLabel(string.Empty, 12, false);
            statusLabel.style.marginTop = 8f;
            panel.Add(statusLabel);

            VisualElement buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.Add(MakeButton("Take selected out", TakeSelected));
            buttons.Add(MakeButton("Close (Esc)", Close));
            panel.Add(buttons);

            built = true;
            SetVisible(IsOpen);
        }

        private void SetStatus(string text)
        {
            statusText = text;
            Redraw();
        }

        private void Redraw()
        {
            if (!built || vase == null) return;
            carriedHost.Clear();
            vaseHost.Clear();
            vaseTitle.text = vase.DisplayName + " (" + vase.LocationCount + " ROSE spaces)";
            DrawGrid(carriedHost, Carried, false);
            DrawGrid(vaseHost, vase.Grid, true);
            statusLabel.text = statusText;
        }

        private void DrawGrid(VisualElement host, Inventory inv, bool inVase)
        {
            InventoryGridLayout layout = inv.Layout;
            host.style.width = layout.Width * CellPixels;
            host.style.height = layout.Rows * CellPixels;
            for (int y = 0; y < layout.Rows; y++)
            {
                for (int x = 0; x < layout.Width; x++)
                {
                    if (!layout.IsEnabled(x, y)) continue;
                    VisualElement cell = MakeBox(x, y, new Color(0.16f, 0.18f, 0.2f, 1f));
                    SetBorder(cell, 1f, new Color(0.3f, 0.33f, 0.37f, 1f));
                    int cx = x;
                    int cy = y;
                    cell.RegisterCallback<PointerDownEvent>(evt => { OnCell(inVase, cx, cy); evt.StopPropagation(); });
                    host.Add(cell);
                }
            }

            foreach (InventoryEntry entry in inv.Entries)
            {
                bool isPiece = book.IsPiece(entry.Item);
                Color baseColor = system.ColorOf(entry.Item);
                Color color = isPiece ? baseColor : new Color(baseColor.r * 0.5f, baseColor.g * 0.5f, baseColor.b * 0.5f, 1f);
                InventoryEntry captured = entry;
                ItemCell[] cells = inv.CellsOf(entry);
                for (int i = 0; i < cells.Length; i++)
                {
                    VisualElement box = MakeBox(cells[i].X, cells[i].Y, color);
                    if (ReferenceEquals(entry, selected)) SetBorder(box, 2f, Color.white); else SetBorder(box, 1f, new Color(0f, 0f, 0f, 0.6f));
                    box.RegisterCallback<PointerDownEvent>(evt => { OnPiece(captured, inVase); evt.StopPropagation(); });
                    if (i == 0)
                    {
                        Label tag = MakeLabel(ShortName(entry.Item.DisplayName), 9, false);
                        tag.pickingMode = PickingMode.Ignore;
                        box.Add(tag);
                    }

                    host.Add(box);
                }
            }
        }

        private static string ShortName(string name)
        {
            if (name == null) return string.Empty;
            return name.StartsWith("ROSE ") ? name.Substring(5) : name;
        }

        private void OnPiece(InventoryEntry entry, bool inVase)
        {
            if (!book.IsPiece(entry.Item))
            {
                SetStatus("That is not a ROSE.");
                return;
            }

            selected = entry;
            selectedInVase = inVase;
            SetStatus("Selected " + ShortName(entry.Item.DisplayName) + ".");
        }

        private void OnCell(bool inVase, int x, int y)
        {
            if (selected == null) return;
            string msg;
            if (!selectedInVase && inVase)
            {
                bool ok = vase.Place(selected, Carried, x, y, out msg);
                if (ok) selected = null;
                system.Refresh(vase);
                SetStatus(msg);
            }
            else if (selectedInVase && inVase)
            {
                bool ok = vase.Grid.TryMove(selected, x, y);
                SetStatus(ok ? "Moved." : "That does not fit there.");
            }
            else if (selectedInVase && !inVase)
            {
                bool ok = vase.TakeOut(selected, Carried, out msg);
                if (ok) selected = null;
                system.Refresh(vase);
                SetStatus(msg);
            }
        }

        private void TakeSelected()
        {
            if (selected == null || !selectedInVase)
            {
                SetStatus("Select a ROSE in the vase grid first.");
                return;
            }

            string msg;
            bool ok = vase.TakeOut(selected, Carried, out msg);
            if (ok) selected = null;
            system.Refresh(vase);
            SetStatus(msg);
        }

        private void RotateSelected()
        {
            if (selected == null) return;
            Inventory inv = selectedInVase ? vase.Grid : Carried;
            bool ok = inv.TryRotate(selected);
            SetStatus(ok ? "Rotated." : "It cannot rotate there.");
        }
    }
}
