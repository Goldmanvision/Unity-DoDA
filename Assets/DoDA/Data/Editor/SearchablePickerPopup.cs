using System;
using System.Collections.Generic;
using DoDA.Data;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace DoDA.EditorTools
{
    /// <summary>
    /// Popup window with a search box and a scrolling list of choices. Typing filters the list, Enter picks the first match, Esc closes it, and clicking a row picks that row.
    /// </summary>
    public sealed class SearchablePickerPopup : PopupWindowContent
    {
        private const float RowHeight = 20f;
        private const float SearchHeight = 26f;

        private readonly List<RosePickerItem> items;
        private readonly string currentId;
        private readonly float width;
        private readonly Action<string> onPick;
        private readonly SearchField searchField = new SearchField();
        private string query = string.Empty;
        private Vector2 scroll;
        private bool focusPending = true;
        private GUIStyle rowStyle;
        private GUIStyle selectedStyle;

        /// <summary>
        /// Creates the popup. The row whose id equals currentId is shown in bold, and currentId can be null for none, for example with a mixed selection. onPick receives the chosen id.
        /// </summary>
        public SearchablePickerPopup(List<RosePickerItem> items, string currentId, float width, Action<string> onPick)
        {
            this.items = items;
            this.currentId = currentId;
            this.width = width;
            this.onPick = onPick;
        }

        /// <summary>The width of the field with a minimum of 280, and a fixed height of 320.</summary>
        public override Vector2 GetWindowSize()
        {
            return new Vector2(Mathf.Max(width, 280f), 320f);
        }

        /// <summary>Draws the search box and the filtered list and handles the Esc and Enter keys.</summary>
        public override void OnGUI(Rect rect)
        {
            if (rowStyle == null)
            {
                rowStyle = new GUIStyle(EditorStyles.toolbarButton);
                rowStyle.alignment = TextAnchor.MiddleLeft;
                rowStyle.fixedHeight = 0f;
                selectedStyle = new GUIStyle(rowStyle);
                selectedStyle.fontStyle = FontStyle.Bold;
            }

            Event e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                e.Use();
                editorWindow.Close();
                return;
            }

            List<RosePickerItem> filtered = RoseVaseEditorLogic.Filter(items, query);

            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && filtered.Count > 0)
            {
                e.Use();
                Pick(filtered[0]);
                return;
            }

            if (focusPending)
            {
                searchField.SetFocus();
                focusPending = false;
            }

            query = searchField.OnGUI(new Rect(4f, 4f, rect.width - 8f, 18f), query);

            Rect listRect = new Rect(0f, SearchHeight, rect.width, rect.height - SearchHeight);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, Mathf.Max(filtered.Count, 1) * RowHeight);
            RosePickerItem chosen = null;

            scroll = GUI.BeginScrollView(listRect, scroll, viewRect);
            if (filtered.Count == 0)
            {
                GUI.Label(new Rect(6f, 0f, viewRect.width - 6f, RowHeight), "No matches");
            }

            for (int i = 0; i < filtered.Count; i++)
            {
                Rect row = new Rect(0f, i * RowHeight, viewRect.width, RowHeight);
                bool selected = currentId != null && string.Equals(filtered[i].Id, currentId, StringComparison.Ordinal);
                if (GUI.Button(row, filtered[i].Label, selected ? selectedStyle : rowStyle))
                {
                    chosen = filtered[i];
                }
            }

            GUI.EndScrollView();

            if (chosen != null)
            {
                Pick(chosen);
            }
        }

        /// <summary>Reports the chosen id and closes the popup.</summary>
        private void Pick(RosePickerItem item)
        {
            onPick(item.Id);
            editorWindow.Close();
        }
    }
}
