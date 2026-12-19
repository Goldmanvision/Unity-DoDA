using System.Collections.Generic;
using DoDA.Data;
using DoDA.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DoDA.TestRoom
{
    // Ticket 26: temporary inventory screen in UI Toolkit. Tab opens it in the field as the stand-in for TAPLINE.
    // Click an item to select it and drag it to move it, or click an empty cell to move the selected item so it covers that cell.
    // R rotates. Wear selected moves an item into the worn items table and adds its capacity; Unequip returns it to the grid.
    // A change that would leave items without room asks first, then puts them on the floor list (real floor pickups are Ticket 27).
    [RequireComponent(typeof(UIDocument))]
    public sealed class InventoryScreenController : MonoBehaviour
    {
        private const int CellPixels = 44;

        [SerializeField] private FieldInputRouter router;
        [SerializeField] private StyleSheet styleSheet;

        private UIDocument document;
        private InputAction rotateAction;
        private InventoryFixtureData fixture;
        private PlayerInventory player;
        private Loadout loadout { get { return player.Loadout; } }
        private readonly List<KeyValuePair<ItemDefinition, int>> onFloor = new List<KeyValuePair<ItemDefinition, int>>();
        private InventoryEntry selected;
        private string message = string.Empty;
        private bool uiBuilt;
        private VisualElement root;
        private VisualElement gridHost;
        private VisualElement ghostLayer;
        private VisualElement wornHost;
        private VisualElement confirmBox;
        private Label capacityLabel;
        private Label messageLabel;
        private Label selectedLabel;
        private Label onFloorLabel;
        private Label confirmLabel;
        private System.Action pendingConfirm;
        private InventoryEntry dragEntry;
        private int dragOffX;
        private int dragOffY;
        private int dragPointerId;
        private bool dragging;

        private Inventory inventory { get { return loadout.Grid; } }

        private void Awake()
        {
            document = GetComponent<UIDocument>();
            player = FindFirstObjectByType<PlayerInventory>();
            if (player == null) player = gameObject.AddComponent<PlayerInventory>();
            fixture = player.Fixture;
            ResetInventory();
            rotateAction = new InputAction("InventoryRotate", InputActionType.Button, "<Keyboard>/r");
            rotateAction.performed += ctx => RotateSelected();
        }

        private void OnEnable()
        {
            if (router == null) router = FindFirstObjectByType<FieldInputRouter>();
            if (router != null) router.ModeChanged += OnModeChanged;
            TryBuildUi();
        }

        private void Start()
        {
            TryBuildUi();
            if (!uiBuilt) { Debug.LogError("Inventory screen: UIDocument root not available."); return; }
            SetVisible(IsOpen());
        }

        private void OnDisable()
        {
            if (router != null) router.ModeChanged -= OnModeChanged;
            if (rotateAction != null) rotateAction.Disable();
        }

        private void OnDestroy()
        {
            if (rotateAction != null) rotateAction.Dispose();
        }

        private bool IsOpen()
        {
            return router != null && router.Mode == FieldInputMode.UI && router.UiOwner == FieldInputRouter.OwnerTapline;
        }

        private bool Busy()
        {
            return pendingConfirm != null;
        }

        private void OnModeChanged(FieldInputMode mode)
        {
            SetVisible(IsOpen());
        }

        private void SetVisible(bool visible)
        {
            if (uiBuilt) root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (visible)
            {
                rotateAction.Enable();
                dragEntry = null;
                dragging = false;
                Redraw();
            }
            else
            {
                rotateAction.Disable();
                pendingConfirm = null;
                if (uiBuilt) confirmBox.style.display = DisplayStyle.None;
            }
        }

        private void ResetInventory()
        {
            player.ResetLoadout();
            onFloor.Clear();
            selected = null;
            dragEntry = null;
            dragging = false;
            pendingConfirm = null;
            foreach (KeyValuePair<string, int> line in fixture.Loadout)
            {
                ItemDefinition def;
                if (!fixture.TryGet(line.Key, out def)) continue;
                int left = inventory.Add(def, line.Value);
                if (left > 0) onFloor.Add(new KeyValuePair<ItemDefinition, int>(def, left));
            }

            SetMessage(fixture.Note.Length > 0 ? fixture.Note : "Fixture loaded.");
        }

        private void SetMessage(string text)
        {
            message = text;
            if (messageLabel != null) messageLabel.text = text;
        }

        private static Label MakeLabel(string text, int size, bool bold)
        {
            Label l = new Label(text);
            l.AddToClassList("inv-label");
            l.style.color = new Color(0.92f, 0.92f, 0.92f, 1f);
            l.style.fontSize = size;
            l.style.whiteSpace = WhiteSpace.Normal;
            if (bold) l.style.unityFontStyleAndWeight = FontStyle.Bold;
            return l;
        }

        private static void SetBorder(VisualElement ve, float width, Color color)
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

        private static VisualElement MakeBox(int x, int y, Color color)
        {
            VisualElement ve = new VisualElement();
            ve.style.position = Position.Absolute;
            ve.style.left = x * CellPixels + 1;
            ve.style.top = y * CellPixels + 1;
            ve.style.width = CellPixels - 2;
            ve.style.height = CellPixels - 2;
            ve.style.backgroundColor = color;
            return ve;
        }

        private Button MakeButton(string text, System.Action action)
        {
            Button b = new Button(action);
            b.text = text;
            b.style.height = 26f;
            b.style.marginBottom = 4f;
            return b;
        }

        private static string SlotName(string key)
        {
            if (key == "CLOTHING") return "Clothing";
            if (key == "BELT") return "Belt";
            if (key.StartsWith("BELT:")) return "Belt " + key.Substring(5).ToLowerInvariant();
            return key;
        }

        private void TryBuildUi()
        {
            if (uiBuilt || document == null) return;
            VisualElement docRoot = document.rootVisualElement;
            if (docRoot == null) return;
            if (styleSheet != null) docRoot.styleSheets.Add(styleSheet);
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

            Label title = MakeLabel("TAPLINE INVENTORY (temporary test screen)", 18, true);
            title.AddToClassList("inv-title");
            panel.Add(title);
            panel.Add(MakeLabel("Click an item to select it and drag it to move it, or click an empty cell to move the selected item there. R rotates. Tab closes.", 12, false));

            VisualElement body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.marginTop = 8f;
            panel.Add(body);

            gridHost = new VisualElement();
            gridHost.style.position = Position.Relative;
            gridHost.style.flexShrink = 0f;
            gridHost.RegisterCallback<PointerMoveEvent>(OnGridPointerMove);
            gridHost.RegisterCallback<PointerUpEvent>(OnGridPointerUp);
            body.Add(gridHost);

            ghostLayer = new VisualElement();
            ghostLayer.style.position = Position.Absolute;
            ghostLayer.style.left = 0f;
            ghostLayer.style.top = 0f;
            ghostLayer.style.right = 0f;
            ghostLayer.style.bottom = 0f;
            ghostLayer.pickingMode = PickingMode.Ignore;

            VisualElement side = new VisualElement();
            side.style.width = 300f;
            side.style.marginLeft = 16f;
            side.style.flexDirection = FlexDirection.Column;
            body.Add(side);

            capacityLabel = MakeLabel(string.Empty, 13, true);
            side.Add(capacityLabel);
            VisualElement capRow = new VisualElement();
            capRow.style.flexDirection = FlexDirection.Row;
            capRow.style.marginBottom = 4f;
            capRow.Add(CapButton("-5", -5));
            capRow.Add(CapButton("-1", -1));
            capRow.Add(CapButton("+1", 1));
            capRow.Add(CapButton("+5", 5));
            side.Add(capRow);
            side.Add(MakeButton("Wear selected", WearSelected));
            side.Add(MakeButton("Auto-sort", AutoSort));
            side.Add(MakeButton("Auto-stack", AutoStack));
            side.Add(MakeButton("Rotate selected (R)", RotateSelected));
            side.Add(MakeButton("Reset fixture", ResetFromButton));

            Label wornTitle = MakeLabel("Worn items", 12, true);
            wornTitle.style.marginTop = 4f;
            side.Add(wornTitle);
            wornHost = new VisualElement();
            wornHost.style.flexDirection = FlexDirection.Column;
            wornHost.style.marginBottom = 4f;
            side.Add(wornHost);

            selectedLabel = MakeLabel(string.Empty, 12, false);
            selectedLabel.style.marginTop = 4f;
            side.Add(selectedLabel);
            messageLabel = MakeLabel(message, 12, true);
            messageLabel.style.color = new Color(1f, 0.85f, 0.4f, 1f);
            messageLabel.style.marginTop = 4f;
            side.Add(messageLabel);
            onFloorLabel = MakeLabel(string.Empty, 12, false);
            onFloorLabel.style.marginTop = 4f;
            side.Add(onFloorLabel);
            side.Add(MakeButton("Drop selected", DropSelected));

            Label legendTitle = MakeLabel("Items in the fixture", 12, true);
            legendTitle.style.marginTop = 8f;
            side.Add(legendTitle);
            foreach (ItemDefinition def in fixture.Items)
            {
                VisualElement row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                VisualElement swatch = new VisualElement();
                swatch.style.width = 14f;
                swatch.style.height = 14f;
                swatch.style.marginRight = 6f;
                swatch.style.backgroundColor = RoseReturnSystem.ColorFor(fixture, def);
                row.Add(swatch);
                row.Add(MakeLabel(def.DisplayName + " (" + def.Cells.Count + (def.Cells.Count == 1 ? " cell)" : " cells)"), 11, false));
                side.Add(row);
            }

            confirmBox = new VisualElement();
            confirmBox.style.position = Position.Absolute;
            confirmBox.style.left = 0f;
            confirmBox.style.top = 0f;
            confirmBox.style.right = 0f;
            confirmBox.style.bottom = 0f;
            confirmBox.style.alignItems = Align.Center;
            confirmBox.style.justifyContent = Justify.Center;
            confirmBox.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
            confirmBox.style.display = DisplayStyle.None;
            VisualElement card = new VisualElement();
            card.style.width = 440f;
            card.style.paddingLeft = 14f;
            card.style.paddingRight = 14f;
            card.style.paddingTop = 12f;
            card.style.paddingBottom = 12f;
            card.style.backgroundColor = new Color(0.16f, 0.12f, 0.08f, 1f);
            SetBorder(card, 2f, new Color(1f, 0.75f, 0.2f, 1f));
            confirmLabel = MakeLabel(string.Empty, 13, true);
            confirmLabel.style.marginBottom = 8f;
            card.Add(confirmLabel);
            VisualElement buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            Button yes = MakeButton("Drop them and continue", ConfirmYes);
            yes.style.flexGrow = 1f;
            Button no = MakeButton("Cancel", ConfirmNo);
            no.style.flexGrow = 1f;
            buttons.Add(yes);
            buttons.Add(no);
            card.Add(buttons);
            confirmBox.Add(card);
            root.Add(confirmBox);

            uiBuilt = true;
        }

        private Button CapButton(string text, int delta)
        {
            Button b = MakeButton(text, () => ChangeBaseCapacity(delta));
            b.style.flexGrow = 1f;
            return b;
        }

        private bool ContainsEntry(InventoryEntry entry)
        {
            foreach (InventoryEntry e in inventory.Entries)
            {
                if (ReferenceEquals(e, entry)) return true;
            }

            return false;
        }

        private static string ShortName(string name)
        {
            string s = name.Replace("Placeholder ", string.Empty).Replace("Test ", string.Empty);
            return s.Length > 7 ? s.Substring(0, 7) : s;
        }

        private static string DroppedText(List<KeyValuePair<ItemDefinition, int>> list)
        {
            List<string> parts = new List<string>();
            foreach (KeyValuePair<ItemDefinition, int> p in list) parts.Add(p.Key.DisplayName + " x" + p.Value);
            return string.Join(", ", parts.ToArray());
        }

                private string lastDropText = "On the floor: nothing dropped yet";

        // Ticket 27: items that did not fit are spawned as physics props in front of the player.
        private void FlushFloor()
        {
            if (onFloor.Count == 0) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            for (int i = 0; i < onFloor.Count; i++)
            {
                KeyValuePair<ItemDefinition, int> p = onFloor[i];
                WorldItems.DropInFront(cam, p.Key, p.Value, RoseReturnSystem.ColorFor(fixture, p.Key), i);
            }

            lastDropText = "Last dropped to the world: " + DroppedText(onFloor);
            onFloor.Clear();
        }

        private void DropSelected()
        {
            if (selected == null || !ContainsEntry(selected)) { SetMessage("Select an item in the grid first."); Redraw(); return; }
            InventoryEntry entry = selected;
            if (!inventory.Remove(entry)) { SetMessage("That item could not be removed."); Redraw(); return; }
            onFloor.Add(new KeyValuePair<ItemDefinition, int>(entry.Item, entry.Count));
            selected = null;
            SetMessage("Dropped " + entry.Count + " x " + entry.Item.DisplayName + " in front of you.");
            Redraw();
        }

        private void Redraw()
        {
            FlushFloor();
            if (!uiBuilt) return;
            if (selected != null && !ContainsEntry(selected)) selected = null;
            if (dragEntry != null && !ContainsEntry(dragEntry)) { dragEntry = null; dragging = false; }
            InventoryGridLayout layout = inventory.Layout;
            gridHost.Clear();
            ghostLayer.Clear();
            gridHost.style.width = layout.Width * CellPixels;
            gridHost.style.height = layout.Rows * CellPixels;

            for (int y = 0; y < layout.Rows; y++)
            {
                for (int x = 0; x < layout.Width; x++)
                {
                    if (!layout.IsEnabled(x, y)) continue;
                    VisualElement cell = MakeBox(x, y, new Color(0.17f, 0.18f, 0.22f, 1f));
                    int cx = x;
                    int cy = y;
                    cell.RegisterCallback<PointerDownEvent>(evt =>
                    {
                        if (evt.button != 0 || dragEntry != null || Busy()) return;
                        OnCellClicked(cx, cy);
                        evt.StopPropagation();
                    });
                    gridHost.Add(cell);
                }
            }

            foreach (InventoryEntry entry in inventory.Entries)
            {
                InventoryEntry captured = entry;
                bool isSelected = ReferenceEquals(entry, selected);
                Color baseColor = RoseReturnSystem.ColorFor(fixture, entry.Item);
                Color fill = isSelected ? Color.Lerp(baseColor, Color.white, 0.35f) : baseColor;
                ItemCell[] cells = inventory.CellsOf(entry);
                for (int i = 0; i < cells.Length; i++)
                {
                    int cellX = cells[i].X;
                    int cellY = cells[i].Y;
                    VisualElement box = MakeBox(cellX, cellY, fill);
                    if (isSelected) SetBorder(box, 3f, new Color(1f, 0.9f, 0.2f, 1f));
                    else SetBorder(box, 1f, new Color(0f, 0f, 0f, 0.8f));
                    box.RegisterCallback<PointerDownEvent>(evt =>
                    {
                        if (evt.button != 0 || Busy()) return;
                        OnEntryPressed(captured, cellX, cellY, evt.pointerId);
                        evt.StopPropagation();
                    });
                    if (i == 0)
                    {
                        string text = ShortName(entry.Item.DisplayName) + (entry.Count > 1 ? " x" + entry.Count : string.Empty);
                        Label lab = new Label(text);
                        lab.style.position = Position.Absolute;
                        lab.style.left = 2f;
                        lab.style.top = 1f;
                        lab.style.fontSize = 10;
                        lab.style.color = Color.black;
                        lab.pickingMode = PickingMode.Ignore;
                        box.Add(lab);
                    }

                    gridHost.Add(box);
                }
            }

            gridHost.Add(ghostLayer);

            wornHost.Clear();
            List<KeyValuePair<string, ItemDefinition>> worn = loadout.WornItems();
            if (worn.Count == 0) wornHost.Add(MakeLabel("Nothing worn.", 11, false));
            foreach (KeyValuePair<string, ItemDefinition> w in worn)
            {
                string key = w.Key;
                ItemDefinition def = w.Value;
                VisualElement row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                row.style.marginBottom = 2f;
                VisualElement swatch = new VisualElement();
                swatch.style.width = 14f;
                swatch.style.height = 14f;
                swatch.style.marginRight = 6f;
                swatch.style.backgroundColor = RoseReturnSystem.ColorFor(fixture, def);
                row.Add(swatch);
                Label name = MakeLabel(SlotName(key) + ": " + def.DisplayName + " (+" + def.CapacityCells + ")", 11, false);
                name.style.flexGrow = 1f;
                row.Add(name);
                Button un = new Button(() => UnequipSlot(key));
                un.text = "Unequip";
                un.style.height = 22f;
                row.Add(un);
                wornHost.Add(row);
            }

            capacityLabel.text = "Capacity " + loadout.TotalCapacity + " (base " + loadout.BaseCapacity + " + worn " + loadout.WornCapacity
                + ")   grid " + layout.Width + " x " + layout.Rows
                + "\nCarried weight " + loadout.TotalWeightKg.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + " kg (no limit)";
            if (selected == null)
            {
                selectedLabel.text = "Selected: none";
            }
            else
            {
                selectedLabel.text = "Selected: " + selected.Item.DisplayName + " (" + selected.Item.Id + ") x" + selected.Count
                    + " at " + selected.X + "," + selected.Y + ", turned " + (selected.Rotation * 90) + " degrees";
            }

            messageLabel.text = message;
            onFloorLabel.text = lastDropText;
        }

        private void OnEntryPressed(InventoryEntry entry, int cellX, int cellY, int pointerId)
        {
            selected = entry;
            dragEntry = entry;
            dragOffX = cellX - entry.X;
            dragOffY = cellY - entry.Y;
            dragPointerId = pointerId;
            dragging = false;
            gridHost.CapturePointer(pointerId);
            SetMessage(string.Empty);
            Redraw();
        }

        private bool CellUnderPointer(Vector3 localPosition, out int cx, out int cy)
        {
            cx = Mathf.FloorToInt(localPosition.x / CellPixels);
            cy = Mathf.FloorToInt(localPosition.y / CellPixels);
            return cx >= 0 && cy >= 0 && cx < inventory.Layout.Width && cy < inventory.Layout.Rows;
        }

        private void OnGridPointerMove(PointerMoveEvent evt)
        {
            if (dragEntry == null || evt.pointerId != dragPointerId) return;
            int hx;
            int hy;
            bool inside = CellUnderPointer(evt.localPosition, out hx, out hy);
            if (!dragging)
            {
                if (hx - dragOffX == dragEntry.X && hy - dragOffY == dragEntry.Y) return;
                dragging = true;
            }

            ghostLayer.Clear();
            if (!inside) return;
            int tx = hx - dragOffX;
            int ty = hy - dragOffY;
            bool ok = inventory.CanMove(dragEntry, tx, ty);
            Color fillColor = ok ? new Color(0.3f, 1f, 0.4f, 0.35f) : new Color(1f, 0.3f, 0.3f, 0.35f);
            Color edge = ok ? new Color(0.3f, 1f, 0.4f, 1f) : new Color(1f, 0.3f, 0.3f, 1f);
            foreach (ItemCell c in inventory.CellsOf(dragEntry))
            {
                VisualElement g = MakeBox(c.X - dragEntry.X + tx, c.Y - dragEntry.Y + ty, fillColor);
                SetBorder(g, 2f, edge);
                g.pickingMode = PickingMode.Ignore;
                ghostLayer.Add(g);
            }
        }

        private void OnGridPointerUp(PointerUpEvent evt)
        {
            if (dragEntry == null || evt.pointerId != dragPointerId) return;
            if (gridHost.HasPointerCapture(evt.pointerId)) gridHost.ReleasePointer(evt.pointerId);
            InventoryEntry entry = dragEntry;
            bool wasDragging = dragging;
            dragEntry = null;
            dragging = false;
            if (wasDragging)
            {
                int hx;
                int hy;
                if (!CellUnderPointer(evt.localPosition, out hx, out hy))
                {
                    SetMessage("Dropped outside the grid. The item stays where it was.");
                }
                else
                {
                    int tx = hx - dragOffX;
                    int ty = hy - dragOffY;
                    if (inventory.TryMove(entry, tx, ty)) SetMessage("Moved to " + tx + "," + ty + ".");
                    else SetMessage("It does not fit there. The item stays where it was.");
                }
            }

            Redraw();
        }

        private void OnCellClicked(int x, int y)
        {
            if (selected == null)
            {
                SetMessage("Select an item first.");
            }
            else if (inventory.TryMoveCovering(selected, x, y))
            {
                SetMessage("Moved to " + selected.X + "," + selected.Y + ".");
            }
            else
            {
                SetMessage("It does not fit there. The item stays where it was.");
            }

            Redraw();
        }

        private void RotateSelected()
        {
            if (!uiBuilt || !IsOpen() || Busy()) return;
            if (selected == null) SetMessage("Select an item first.");
            else if (!selected.Item.CanRotate) SetMessage(selected.Item.DisplayName + " cannot rotate.");
            else if (!inventory.TryRotate(selected)) SetMessage("No room to rotate here.");
            else SetMessage("Rotated.");
            Redraw();
        }

        private void AutoStack()
        {
            if (Busy()) return;
            inventory.AutoStack();
            SetMessage("Auto-stack done.");
            Redraw();
        }

        private void AutoSort()
        {
            if (Busy()) return;
            List<InventoryEntry> overflow = inventory.AutoSort();
            foreach (InventoryEntry e in overflow) onFloor.Add(new KeyValuePair<ItemDefinition, int>(e.Item, e.Count));
            SetMessage("Auto-sort done" + (overflow.Count > 0 ? ", " + overflow.Count + " stack(s) did not fit and went to the floor list." : "."));
            Redraw();
        }

        private void ResetFromButton()
        {
            if (Busy()) return;
            ResetInventory();
            Redraw();
        }

        private void ShowConfirm(string text, System.Action onYes)
        {
            pendingConfirm = onYes;
            confirmLabel.text = text;
            confirmBox.style.display = DisplayStyle.Flex;
        }

        private void ConfirmYes()
        {
            System.Action a = pendingConfirm;
            pendingConfirm = null;
            confirmBox.style.display = DisplayStyle.None;
            if (a != null) a();
        }

        private void ConfirmNo()
        {
            pendingConfirm = null;
            confirmBox.style.display = DisplayStyle.None;
            SetMessage("Cancelled. Nothing changed.");
            Redraw();
        }

        private void Finish(LoadoutResult r)
        {
            foreach (KeyValuePair<ItemDefinition, int> p in r.Dropped) onFloor.Add(p);
            string text = r.Message;
            if (r.Dropped.Count > 0) text += " Dropped to the floor: " + DroppedText(r.Dropped) + ".";
            SetMessage(text);
            Redraw();
        }

        private void WearSelected()
        {
            if (Busy()) return;
            if (selected == null) { SetMessage("Select an item first."); Redraw(); return; }
            InventoryEntry entry = selected;
            LoadoutResult preview = loadout.PreviewWear(entry);
            if (!preview.Ok) { SetMessage(preview.Message); Redraw(); return; }
            if (!OverflowPolicy.NeedsPrompt(player.AutoDropOnCapacityLoss, preview.Dropped.Count)) { Finish(loadout.Wear(entry)); return; }
            ShowConfirm("Wearing " + entry.Item.DisplayName + " leaves no room for: " + DroppedText(preview.Dropped) + ". They would be dropped on the floor.",
                () => Finish(loadout.Wear(entry)));
        }

        private void UnequipSlot(string key)
        {
            if (Busy()) return;
            LoadoutResult preview = loadout.PreviewUnequip(key);
            if (!preview.Ok) { SetMessage(preview.Message); Redraw(); return; }
            ItemDefinition def = loadout.WornIn(key);
            if (!OverflowPolicy.NeedsPrompt(player.AutoDropOnCapacityLoss, preview.Dropped.Count)) { Finish(loadout.Unequip(key)); return; }
            ShowConfirm("Unequipping " + def.DisplayName + " removes its capacity. No room for: " + DroppedText(preview.Dropped) + ". They would be dropped on the floor.",
                () => Finish(loadout.Unequip(key)));
        }

        private void ChangeBaseCapacity(int delta)
        {
            if (Busy()) return;
            int target = Mathf.Max(0, loadout.BaseCapacity + delta);
            LoadoutResult preview = loadout.PreviewBaseCapacity(target);
            if (!OverflowPolicy.NeedsPrompt(player.AutoDropOnCapacityLoss, preview.Dropped.Count)) { Finish(loadout.SetBaseCapacity(target)); return; }
            ShowConfirm("Base capacity " + target + " leaves no room for: " + DroppedText(preview.Dropped) + ". They would be dropped on the floor.",
                () => Finish(loadout.SetBaseCapacity(target)));
        }
    }
}