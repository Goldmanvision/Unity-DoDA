using System;
using System.Collections.Generic;
using DoDA.TestRoom;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DoDA.FoimsX
{
    /// <summary>
    /// How the personnel rows are ordered: as the source gives them, by name, or by workload from highest to lowest.
    /// </summary>
    public enum PersonnelSortMode { Source, Name, WorkloadDescending }

    /// <summary>
    /// The full-screen FOIMS-X overlay (UI Toolkit) with a Personnel directory.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class FoimsXOverlayController : MonoBehaviour
    {
        private const int MaxRows = 14;

        private static readonly string[] StatusClasses = { "fx-st-available", "fx-st-assigned", "fx-st-unavailable", "fx-st-unknown" };
        private static readonly string[] AssignClasses = { "fx-as-unassigned", "fx-as-assigned", "fx-as-invalid" };

        [Tooltip("FieldInputRouter this overlay reads input from.")]
        [SerializeField] private FieldInputRouter router;
        [Tooltip("StyleSheet applied to this overlay.")]
        [SerializeField] private StyleSheet styleSheet;

        private UIDocument document;
        private readonly PersonnelSampleSource source = new PersonnelSampleSource();
        private readonly PersonnelViewState view = new PersonnelViewState();
        private readonly List<InputAction> actions = new List<InputAction>();
        private readonly List<PersonRecordV1> display = new List<PersonRecordV1>();
        private PersonnelSortMode sortMode = PersonnelSortMode.Source;
        private int focusedIndex = -1;
        private string lastRejection = "";
        private bool overlayVisible;
        private bool uiBuilt;

        private VisualElement overlay;
        private Label infoLabel;
        private Label bannerLabel;
        private VisualElement columnHeaderRow;
        private Label truncatedLabel;
        private Label detailEmpty;
        private Label detailEmptyHint;
        private VisualElement detailBox;
        private Label detailName;
        private Label detailStatus;
        private Label detailAssignment;
        private Label detailTask;
        private VisualElement detailTaskRow;
        private Label skillValue;
        private Label workloadValue;
        private VisualElement skillFill;
        private VisualElement workloadFill;
        private Label footerDiag;

        private readonly List<VisualElement> rowElements = new List<VisualElement>();
        private readonly List<Label> rowMarkers = new List<Label>();
        private readonly List<Label> rowNames = new List<Label>();
        private readonly List<Label> rowStatuses = new List<Label>();
        private readonly List<Label> rowAssignments = new List<Label>();

        private void Awake()
        {
            document = GetComponent<UIDocument>();
            Bind("Up", "<Keyboard>/upArrow", () => MoveFocus(-1));
            Bind("Down", "<Keyboard>/downArrow", () => MoveFocus(1));
            Bind("PageUp", "<Keyboard>/pageUp", () => MoveFocus(-5));
            Bind("PageDown", "<Keyboard>/pageDown", () => MoveFocus(5));
            Bind("Home", "<Keyboard>/home", () => MoveFocusTo(0));
            Bind("End", "<Keyboard>/end", () => MoveFocusTo(int.MaxValue));
            InputAction enter = Bind("Select", "<Keyboard>/enter", SelectFocused);
            enter.AddBinding("<Keyboard>/numpadEnter");
            Bind("Clear", "<Keyboard>/backspace", ClearSelection);
            Bind("Sample1", "<Keyboard>/1", () => SetSample(PersonnelSampleSet.ValidRevision1));
            Bind("Sample2", "<Keyboard>/2", () => SetSample(PersonnelSampleSet.Empty));
            Bind("Sample3", "<Keyboard>/3", () => SetSample(PersonnelSampleSet.InvalidVersion));
            Bind("Sample4", "<Keyboard>/4", () => SetSample(PersonnelSampleSet.MixedTriple));
            Bind("Sample5", "<Keyboard>/5", () => SetSample(PersonnelSampleSet.ValidRevision2));
            Bind("Sort", "<Keyboard>/6", CycleSort);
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
            if (!uiBuilt) { Debug.LogError("FOIMS-X overlay: UIDocument root not available."); return; }
            Acquire();
            SetOverlayVisible(router != null && router.Mode == FieldInputMode.UI && router.UiOwner == FieldInputRouter.OwnerFoimsX);
        }

        private void OnDisable()
        {
            if (router != null) router.ModeChanged -= OnModeChanged;
            foreach (InputAction a in actions) a.Disable();
        }

        private void OnDestroy()
        {
            foreach (InputAction a in actions) a.Dispose();
        }

        private InputAction Bind(string actionName, string path, Action handler)
        {
            var a = new InputAction(actionName, InputActionType.Button, path);
            a.performed += ctx => handler();
            actions.Add(a);
            return a;
        }

        private void OnModeChanged(FieldInputMode mode)
        {
            SetOverlayVisible(mode == FieldInputMode.UI && router != null && router.UiOwner == FieldInputRouter.OwnerFoimsX);
        }

        private void SetOverlayVisible(bool visible)
        {
            overlayVisible = visible;
            if (uiBuilt) overlay.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (InputAction a in actions)
            {
                if (visible) a.Enable(); else a.Disable();
            }
            if (visible) Redraw();
        }

        private static Label AddLabel(VisualElement parent, string text, params string[] classes)
        {
            var l = new Label(text);
            foreach (string c in classes) l.AddToClassList(c);
            parent.Add(l);
            return l;
        }

        private static VisualElement AddBox(VisualElement parent, params string[] classes)
        {
            var e = new VisualElement();
            foreach (string c in classes) e.AddToClassList(c);
            parent.Add(e);
            return e;
        }

        private static Label AddKeyValue(VisualElement parent, string key, out VisualElement rowElement)
        {
            rowElement = AddBox(parent, "fx-kv");
            AddLabel(rowElement, key, "fx-key");
            return AddLabel(rowElement, "", "fx-value");
        }

        private static VisualElement AddBar(VisualElement parent, string key, string fillClass, out Label valueLabel)
        {
            VisualElement row = AddBox(parent, "fx-kv");
            AddLabel(row, key, "fx-key");
            VisualElement track = AddBox(row, "fx-bar");
            VisualElement fill = AddBox(track, "fx-bar-fill", fillClass);
            valueLabel = AddLabel(row, "", "fx-bar-value");
            return fill;
        }

        private void TryBuildUi()
        {
            if (uiBuilt || document == null) return;
            VisualElement root = document.rootVisualElement;
            if (root == null) return;

            if (styleSheet != null) root.styleSheets.Add(styleSheet);
            root.style.flexGrow = 1f;
            root.pickingMode = PickingMode.Ignore;

            overlay = new VisualElement();
            overlay.name = "foimsx-overlay";
            overlay.AddToClassList("fx-overlay");
            overlay.style.display = DisplayStyle.None;
            root.Add(overlay);

            AddLabel(overlay, "FOIMS-X STRATEGIC INTERFACE", "fx-header");
            infoLabel = AddLabel(overlay, "", "fx-info");
            bannerLabel = AddLabel(overlay, "", "fx-banner");

            VisualElement body = AddBox(overlay, "fx-body");

            VisualElement listPanel = AddBox(body, "fx-panel", "fx-list-panel");
            AddLabel(listPanel, "PERSONNEL DIRECTORY", "fx-panel-title");
            columnHeaderRow = AddBox(listPanel, "fx-row");
            AddLabel(columnHeaderRow, "", "fx-cell-marker");
            AddLabel(columnHeaderRow, "NAME", "fx-cell-name", "fx-colhead-text");
            AddLabel(columnHeaderRow, "STATUS", "fx-cell-status", "fx-colhead-text");
            AddLabel(columnHeaderRow, "ASSIGNMENT", "fx-cell-assign", "fx-colhead-text");

            for (int i = 0; i < MaxRows; i++)
            {
                int index = i;
                VisualElement row = AddBox(listPanel, "fx-row");
                rowMarkers.Add(AddLabel(row, "", "fx-cell-marker"));
                rowNames.Add(AddLabel(row, "", "fx-cell-name"));
                rowStatuses.Add(AddLabel(row, "", "fx-cell-status"));
                rowAssignments.Add(AddLabel(row, "", "fx-cell-assign"));
                row.RegisterCallback<PointerDownEvent>(evt => OnRowClicked(index));
                rowElements.Add(row);
            }
            truncatedLabel = AddLabel(listPanel, "", "fx-truncated");

            VisualElement detailPanel = AddBox(body, "fx-panel", "fx-detail-panel");
            AddLabel(detailPanel, "SELECTED PERSON", "fx-panel-title");
            detailEmpty = AddLabel(detailPanel, "NO AGENT SELECTED", "fx-empty");
            detailEmptyHint = AddLabel(detailPanel, "", "fx-empty-hint");
            detailBox = AddBox(detailPanel, "fx-detail-box");
            detailName = AddLabel(detailBox, "", "fx-detail-name");
            VisualElement unusedRow;
            detailStatus = AddKeyValue(detailBox, "STATUS", out unusedRow);
            detailAssignment = AddKeyValue(detailBox, "ASSIGNMENT", out unusedRow);
            detailTask = AddKeyValue(detailBox, "TASK", out detailTaskRow);
            skillFill = AddBar(detailBox, "SKILL", "fx-bar-skill", out skillValue);
            workloadFill = AddBar(detailBox, "WORKLOAD", "fx-bar-workload", out workloadValue);

            VisualElement footer = AddBox(overlay, "fx-footer");
            AddLabel(footer, "UP/DOWN FOCUS   PGUP/PGDN +-5   HOME/END   ENTER SELECT   BACKSPACE CLEAR   CLICK SELECT   TAB OR F1 CLOSE", "fx-footer-text");
            AddLabel(footer, "TEST: 1 VALID R1   2 EMPTY   3 BAD VERSION   4 MIXED TRIPLE   5 VALID R2   6 SORT", "fx-footer-text");
            footerDiag = AddLabel(footer, "", "fx-diag");

            uiBuilt = true;
        }

        private void SetSample(PersonnelSampleSet set)
        {
            if (!overlayVisible) return;
            source.Active = set;
            Acquire();
        }

        private void Acquire()
        {
            PersonnelSnapshotV1 snap = source.Acquire();
            view.UpdateFromSnapshot(snap);
            lastRejection = (snap != null && !snap.IsValid) ? snap.ValidationReason.ToString() : "";
            Redraw();
        }

        private void BuildDisplay()
        {
            display.Clear();
            if (view.LastAccepted == null) return;
            display.AddRange(view.LastAccepted.Records);
            switch (sortMode)
            {
                case PersonnelSortMode.Name:
                    display.Sort((a, b) =>
                    {
                        int c = string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
                        return c != 0 ? c : string.CompareOrdinal(a.PersonIdText, b.PersonIdText);
                    });
                    break;
                case PersonnelSortMode.WorkloadDescending:
                    display.Sort((a, b) =>
                    {
                        int c = b.Workload.CompareTo(a.Workload);
                        return c != 0 ? c : string.CompareOrdinal(a.PersonIdText, b.PersonIdText);
                    });
                    break;
            }
        }

        private int VisibleRowCount()
        {
            return Mathf.Min(display.Count, MaxRows);
        }

        private void MoveFocus(int delta)
        {
            if (!overlayVisible) return;
            int count = VisibleRowCount();
            if (count <= 0) return;
            if (focusedIndex < 0) focusedIndex = 0;
            focusedIndex = Mathf.Clamp(focusedIndex + delta, 0, count - 1);
            Redraw();
        }

        private void MoveFocusTo(int index)
        {
            if (!overlayVisible) return;
            int count = VisibleRowCount();
            if (count <= 0) return;
            focusedIndex = Mathf.Clamp(index, 0, count - 1);
            Redraw();
        }

        private void SelectFocused()
        {
            if (!overlayVisible) return;
            if (focusedIndex < 0 || focusedIndex >= VisibleRowCount()) return;
            view.SelectById(display[focusedIndex].PersonIdText);
            Redraw();
        }

        private void ClearSelection()
        {
            if (!overlayVisible) return;
            view.ClearSelection();
            Redraw();
        }

        private void OnRowClicked(int index)
        {
            if (!overlayVisible || index < 0 || index >= VisibleRowCount()) return;
            focusedIndex = index;
            view.SelectById(display[index].PersonIdText);
            Redraw();
        }

        private void CycleSort()
        {
            if (!overlayVisible) return;
            sortMode = (PersonnelSortMode)(((int)sortMode + 1) % 3);
            BuildDisplay();
            int sel = IndexOfSelected();
            if (sel >= 0 && sel < MaxRows) focusedIndex = sel;
            Redraw();
        }

        private int IndexOfSelected()
        {
            if (!view.HasSelection) return -1;
            for (int i = 0; i < display.Count; i++)
            {
                if (display[i].PersonIdText == view.SelectedPersonIdText) return i;
            }
            return -1;
        }

        private static string StatusName(int status)
        {
            switch (status)
            {
                case 0: return "AVAILABLE";
                case 1: return "ASSIGNED";
                case 2: return "UNAVAILABLE";
                default: return "UNKNOWN";
            }
        }

        private static int StatusIndex(int status)
        {
            return (status >= 0 && status <= 2) ? status : 3;
        }

        private static string AssignName(PersonAssignmentClassification c)
        {
            switch (c)
            {
                case PersonAssignmentClassification.Unassigned: return "UNASSIGNED";
                case PersonAssignmentClassification.Assigned: return "ASSIGNED";
                default: return "INVALID";
            }
        }

        private static void ApplyClass(VisualElement e, string[] all, int index)
        {
            foreach (string c in all) e.RemoveFromClassList(c);
            e.AddToClassList(all[index]);
        }

        private static void Show(VisualElement e, bool show)
        {
            e.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static void SetBar(VisualElement fill, Label valueLabel, int value, bool highWarning)
        {
            float pct = Mathf.Clamp(value, 0, 100);
            fill.style.width = new Length(pct, LengthUnit.Percent);
            fill.EnableInClassList("fx-bar-high", highWarning && pct >= 80f);
            valueLabel.text = value.ToString();
        }

        private void Redraw()
        {
            if (!uiBuilt) return;

            BuildDisplay();
            int count = VisibleRowCount();
            if (count == 0) focusedIndex = -1;
            else focusedIndex = Mathf.Clamp(focusedIndex < 0 ? 0 : focusedIndex, 0, count - 1);

            if (view.LastAccepted != null)
            {
                infoLabel.text = "REVISION " + view.LastAccepted.RevisionText
                    + "   STRATEGIC MINUTES " + view.LastAccepted.StrategicMinutesText
                    + "   RECORDS " + view.LastAccepted.Count
                    + "   SORT " + sortMode
                    + "   SAMPLE SET " + source.Active;
            }
            else
            {
                infoLabel.text = "NO ACCEPTED SNAPSHOT   SAMPLE SET " + source.Active;
            }

            string banner = "";
            switch (view.Kind)
            {
                case PersonnelViewStateKind.Unavailable: banner = "[DIRECTORY UNAVAILABLE]  AWAITING SNAPSHOT"; break;
                case PersonnelViewStateKind.InvalidVersion: banner = "[SNAPSHOT VERSION ERROR]  DIRECTORY OFFLINE"; break;
                case PersonnelViewStateKind.Empty: banner = "[NO PERSONNEL RECORDS]  DIRECTORY EMPTY"; break;
                case PersonnelViewStateKind.Stale: banner = "[STALE]  REJECTED: " + lastRejection + "  SHOWING LAST ACCEPTED SNAPSHOT"; break;
                case PersonnelViewStateKind.SelectedPersonDisappeared: banner = "[SELECTED PERSON NO LONGER LISTED]  " + view.PreviousSelectedPersonIdText; break;
            }
            bannerLabel.text = banner;
            Show(bannerLabel, banner.Length > 0);

            Show(columnHeaderRow, count > 0);
            for (int i = 0; i < MaxRows; i++)
            {
                bool visible = i < count;
                Show(rowElements[i], visible);
                if (!visible) continue;

                PersonRecordV1 rec = display[i];
                bool focused = i == focusedIndex;
                bool selected = view.HasSelection && rec.PersonIdText == view.SelectedPersonIdText;

                rowElements[i].EnableInClassList("fx-row-focused", focused);
                rowMarkers[i].text = (focused ? ">" : " ") + (selected ? "*" : " ");
                rowNames[i].text = rec.DisplayName.ToUpperInvariant();
                rowStatuses[i].text = StatusName(rec.Status);
                ApplyClass(rowStatuses[i], StatusClasses, StatusIndex(rec.Status));
                PersonAssignmentClassification ac = rec.GetAssignmentClassification();
                rowAssignments[i].text = AssignName(ac);
                ApplyClass(rowAssignments[i], AssignClasses, (int)ac);
            }
            if (display.Count > MaxRows)
            {
                truncatedLabel.text = "[DIRECTORY TRUNCATED]  SHOWING " + MaxRows + " OF " + display.Count;
                Show(truncatedLabel, true);
            }
            else
            {
                Show(truncatedLabel, false);
            }

            PersonRecordV1 sel = view.HasSelection ? view.SelectedRecord : null;
            Show(detailBox, sel != null);
            Show(detailEmpty, sel == null);
            Show(detailEmptyHint, sel == null);
            if (sel == null)
            {
                bool gone = view.Kind == PersonnelViewStateKind.SelectedPersonDisappeared;
                detailEmpty.text = gone ? "SELECTED PERSON NO LONGER LISTED" : "NO AGENT SELECTED";
                detailEmptyHint.text = gone ? view.PreviousSelectedPersonIdText : "PRESS ENTER OR CLICK A ROW TO INSPECT";
            }
            else
            {
                detailName.text = sel.DisplayName.ToUpperInvariant() + "  (" + sel.PersonIdText + ")";
                detailStatus.text = StatusName(sel.Status);
                ApplyClass(detailStatus, StatusClasses, StatusIndex(sel.Status));
                PersonAssignmentClassification ac = sel.GetAssignmentClassification();
                detailAssignment.text = AssignName(ac);
                ApplyClass(detailAssignment, AssignClasses, (int)ac);
                bool assigned = ac == PersonAssignmentClassification.Assigned;
                Show(detailTaskRow, assigned);
                if (assigned) detailTask.text = sel.CurrentTaskTitle.ToUpperInvariant();
                SetBar(skillFill, skillValue, sel.Skill, false);
                SetBar(workloadFill, workloadValue, sel.Workload, true);
            }

            bool pw = InputSystem.actions != null;
            footerDiag.text = "INPUT: PROJECT-WIDE ACTIONS " + (pw ? "ASSIGNED" : "NOT ASSIGNED (MOUSE CLICKS MAY NOT REACH THE UI)");
        }
    }
}
