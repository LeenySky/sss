using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Skynet
{
    internal class CollapsibleSection
    {
        private const string ArrowDown = "\u25BC";
        private const string ArrowUp = "\u25B2";

        private readonly string title;
        private readonly UIDynamicButton headerButton;
        private readonly List<UIDynamic> children;
        private readonly JSONStorableBool expandedJSON;
        private bool expanded;
        private bool initialized;

        internal UIDynamicButton HeaderButton { get { return headerButton; } }
        internal bool Expanded { get { return expanded; } }

        internal CollapsibleSection(MVRScript plugin, string sectionTitle, string sectionId, bool rightSide, bool startExpanded, Font font, float height, List<UIDynamic> controlsList)
        {
            title = sectionTitle;
            expanded = startExpanded;
            children = new List<UIDynamic>();

            string keySource = string.IsNullOrEmpty(sectionId) ? sectionTitle : sectionId;
            string storableName = "Section_" + keySource.Replace(" ", "_") + "_Expanded";
            expandedJSON = new JSONStorableBool(storableName, startExpanded);
            expandedJSON.storeType = JSONStorableParam.StoreType.Full;
            expandedJSON.setCallbackFunction += OnExpandedRestored;
            plugin.RegisterBool(expandedJSON);

            headerButton = plugin.CreateButton(FormatLabel(), rightSide);
            headerButton.buttonText.fontSize = 34;
            headerButton.buttonText.fontStyle = FontStyle.Bold;
            if (font != null)
                headerButton.buttonText.font = font;

            headerButton.buttonText.color = Color.white;
            headerButton.buttonText.alignment = TextAnchor.MiddleLeft;
            ColorBlock cb = headerButton.button.colors;
            cb.normalColor = new Color(0f, 0f, 0f, 0f);
            cb.highlightedColor = new Color(1f, 1f, 1f, 0.08f);
            cb.pressedColor = new Color(1f, 1f, 1f, 0.15f);
            headerButton.button.colors = cb;

            LayoutElement le = headerButton.gameObject.GetComponent<LayoutElement>();
            if (le == null)
                le = headerButton.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            headerButton.button.onClick.AddListener(Toggle);

            controlsList.Add(headerButton);
        }

        internal void AddElement(UIDynamic element)
        {
            if (element == null) return;
            children.Add(element);
        }

        internal void ApplyInitialState()
        {
            bool targetExpanded = expandedJSON.val;
            initialized = false;

            if (expanded == targetExpanded)
            {
                expanded = !targetExpanded;
                headerButton.buttonText.text = FormatLabel();
                SetChildrenActive(expanded);
            }

            expanded = !targetExpanded;
            Toggle();
            initialized = true;
        }

        internal void RefreshVisibility()
        {
            bool tabActive = headerButton != null && headerButton.gameObject != null && headerButton.gameObject.activeSelf;
            headerButton.buttonText.text = FormatLabel();
            SetChildrenActive(tabActive && expanded);
        }

        internal void Toggle()
        {
            expanded = !expanded;
            expandedJSON.valNoCallback = expanded;
            headerButton.buttonText.text = FormatLabel();
            SetChildrenActive(expanded);
        }

        private void OnExpandedRestored(bool val)
        {
            if (!initialized) return;
            expanded = val;
            RefreshVisibility();
        }

        private void SetChildrenActive(bool active)
        {
            for (int i = 0; i < children.Count; i++)
            {
                UIDynamic child = children[i];
                if (child != null && child.gameObject != null)
                    child.gameObject.SetActive(active);
            }
        }

        private string FormatLabel()
        {
            string arrow = expanded ? ArrowUp : ArrowDown;
            return arrow + " " + title + " " + arrow;
        }
    }
}
