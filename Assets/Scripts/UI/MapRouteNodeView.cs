using System;
using COMP4122.Flow;
using COMP4122.Flow.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace COMP4122.UI
{
    public sealed class MapRouteNodeView : MonoBehaviour
    {
        [SerializeField] private Button nodeButton;
        [SerializeField] private Image badgeImage;
        [SerializeField] private Image selectionFrame;
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text markerText;

        private string nodeId;
        private Action<string> selectionRequested;

        public RectTransform RectTransform => transform as RectTransform;

        private void Awake()
        {
            if (nodeButton == null || badgeImage == null || selectionFrame == null ||
                iconImage == null || markerText == null || RectTransform == null)
            {
                Debug.LogError("MapRouteNodeView requires a button, badge, selection frame, icon image, and marker text.", this);
                return;
            }

            nodeButton.targetGraphic = badgeImage;
            nodeButton.onClick.AddListener(HandleClicked);
        }

        public bool Bind(MapNodeViewData node, bool isCurrent, Action<string> onSelectionRequested, Sprite fallbackIcon)
        {
            if (node == null)
            {
                Debug.LogError("MapRouteNodeView cannot display a null map node.", this);
                return false;
            }

            if (string.IsNullOrWhiteSpace(node.Id))
            {
                Debug.LogError("Map route nodes require a stable ID.", this);
                return false;
            }

            if (onSelectionRequested == null)
            {
                Debug.LogError("MapRouteNodeView requires a route-selection callback.", this);
                return false;
            }

            if (nodeButton == null || badgeImage == null || selectionFrame == null ||
                iconImage == null || markerText == null)
            {
                Debug.LogError("MapRouteNodeView has missing references and cannot display a map node.", this);
                return false;
            }

            nodeId = node.Id;
            selectionRequested = onSelectionRequested;
            nodeButton.interactable = node.Selectable;
            badgeImage.color = GetNodeColor(node.Type, node.Selectable, isCurrent, node.Visited);
            selectionFrame.enabled = isCurrent || node.Selectable;
            selectionFrame.color = isCurrent
                ? new Color(0.96f, 0.73f, 0.30f, 1f)
                : new Color(0.96f, 0.73f, 0.30f, 0.45f);

            if (fallbackIcon != null)
            {
                iconImage.sprite = fallbackIcon;
                iconImage.enabled = true;
                Color iconColor = node.Type == NodeType.Elite
                    ? new Color(0.72f, 0.42f, 0.95f, 1f)
                    : Color.white;
                iconImage.color = node.Selectable || isCurrent
                    ? iconColor
                    : new Color(iconColor.r * 0.72f, iconColor.g * 0.72f, iconColor.b * 0.72f, 0.72f);
                markerText.gameObject.SetActive(false);
            }
            else
            {
                iconImage.sprite = null;
                iconImage.enabled = false;
                markerText.text = GetMarker(node.Type);
                markerText.color = GetMarkerColor(node.Type);
                markerText.gameObject.SetActive(true);
            }

            gameObject.SetActive(true);
            return true;
        }

        public void Hide()
        {
            if (nodeButton != null)
            {
                nodeButton.interactable = false;
            }

            gameObject.SetActive(false);
        }

        private void HandleClicked()
        {
            if (string.IsNullOrWhiteSpace(nodeId) || selectionRequested == null)
            {
                Debug.LogError("MapRouteNodeView was clicked before it was bound to a route node.", this);
                return;
            }

            nodeButton.interactable = false;
            selectionRequested.Invoke(nodeId);
        }

        private static Color GetNodeColor(NodeType type, bool isAvailable, bool isCurrent, bool isVisited)
        {
            Color color;
            switch (type)
            {
                case NodeType.Battle:
                    color = new Color(0.56f, 0.30f, 0.25f, 1f);
                    break;
                case NodeType.Elite:
                    color = new Color(0.68f, 0.25f, 0.24f, 1f);
                    break;
                case NodeType.Shop:
                    color = new Color(0.63f, 0.46f, 0.20f, 1f);
                    break;
                case NodeType.Event:
                    color = new Color(0.68f, 0.55f, 0.25f, 1f);
                    break;
                case NodeType.Boss:
                    color = new Color(0.44f, 0.24f, 0.51f, 1f);
                    break;
                default:
                    color = Color.white;
                    break;
            }

            if (isCurrent)
            {
                return Color.Lerp(color, new Color(0.96f, 0.73f, 0.30f, 1f), 0.42f);
            }

            if (isVisited)
            {
                return Color.Lerp(color, new Color(0.18f, 0.22f, 0.28f, 1f), 0.45f);
            }

            return isAvailable ? color : Color.Lerp(color, new Color(0.18f, 0.22f, 0.28f, 1f), 0.55f);
        }

        private static Color GetMarkerColor(NodeType type)
        {
            return type == NodeType.Boss
                ? new Color(1f, 0.91f, 0.98f, 1f)
                : new Color(1f, 0.93f, 0.79f, 1f);
        }

        private static string GetMarker(NodeType type)
        {
            switch (type)
            {
                case NodeType.Battle:
                    return "N";
                case NodeType.Elite:
                    return "E";
                case NodeType.Shop:
                    return "$";
                case NodeType.Event:
                    return "?";
                case NodeType.Boss:
                    return "B";
                default:
                    return "S";
            }
        }

        private void OnDestroy()
        {
            if (nodeButton != null)
            {
                nodeButton.onClick.RemoveListener(HandleClicked);
            }
        }
    }
}
