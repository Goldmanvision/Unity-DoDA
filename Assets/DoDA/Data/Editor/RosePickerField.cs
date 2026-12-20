using System;
using System.Collections.Generic;
using DoDA.Data;
using UnityEditor;
using UnityEngine;

namespace DoDA.EditorTools
{
    /// <summary>
    /// Draws a dropdown field for a string property that opens a searchable picker. Used for evidence ids and vase type ids.
    /// </summary>
    public static class RosePickerField
    {
        /// <summary>
        /// Draws the field. A multi-object selection with different values shows as mixed. A none choice is added at the top of the list, and picking a choice writes its id to every target.
        /// </summary>
        public static void Draw(
            string label,
            SerializedProperty prop,
            List<RosePickerItem> items,
            string noneLabel,
            UnityEngine.Object[] targets,
            Action repaint)
        {
            Rect row = EditorGUILayout.GetControlRect();
            Rect field = EditorGUI.PrefixLabel(row, new GUIContent(label));
            bool mixed = prop.hasMultipleDifferentValues;
            string text = mixed ? "\u2014 (mixed)" : DisplayText(prop.stringValue, items, noneLabel);

            if (EditorGUI.DropdownButton(field, new GUIContent(text), FocusType.Keyboard))
            {
                string path = prop.propertyPath;
                List<RosePickerItem> list = new List<RosePickerItem>();
                list.Add(new RosePickerItem(string.Empty, noneLabel));
                list.AddRange(items);
                Action<string> apply = id => ApplyString(targets, path, id, repaint);
                PopupWindow.Show(field, new SearchablePickerPopup(list, mixed ? null : prop.stringValue, field.width, apply));
            }
        }

        /// <summary>
        /// The text for the button: the none label when empty, the label of the matching choice, or the id followed by (not in rules).
        /// </summary>
        private static string DisplayText(string value, List<RosePickerItem> items, string noneLabel)
        {
            if (string.IsNullOrEmpty(value))
            {
                return noneLabel;
            }

            foreach (RosePickerItem item in items)
            {
                if (string.Equals(item.Id, value, StringComparison.Ordinal))
                {
                    return item.Label;
                }
            }

            return value + " (not in rules)";
        }

        /// <summary>
        /// Writes the string to the property at path on every target and then repaints. Does nothing when the property is not found.
        /// </summary>
        private static void ApplyString(UnityEngine.Object[] targets, string path, string value, Action repaint)
        {
            SerializedObject so = new SerializedObject(targets);
            SerializedProperty p = so.FindProperty(path);
            if (p == null)
            {
                return;
            }

            so.Update();
            p.stringValue = value;
            so.ApplyModifiedProperties();

            if (repaint != null)
            {
                repaint();
            }
        }
    }
}
