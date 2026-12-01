using System;
using COMP4122.UI.Contracts;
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

        public bool Bind(MapRouteNodeViewData node, Action<string> onSelectionRequested, Sprite fallbackIcon)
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
            nodeButton.interactable = node.IsAvailable;
            badgeImage.color = GetNodeColor(node.Type, node.IsAvailable, node.IsCurrent, node.IsVisited);
            selectionFrame.enabled = node.IsCurrent || node.IsAvailable;
            selectionFrame.color = node.IsCurrent
                ? new Color(0.96f, 0.73f, 0.30f, 1f)
                : new Color(0.96f, 0.73f, 0.30f, 0.45f);

            Sprite icon = node.Icon != null ? node.Icon : fallbackIcon;
            if (icon != null)
            {
                iconImage.sprite = icon;
                iconImage.enabled = true;
                iconImage.color = node.IsAvailable || node.IsCurrent
                    ? Color.white
                    : new Color(0.72f, 0.72f, 0.72f, 0.72f);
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

        private static Color GetNodeColor(MapRouteNodeType type, bool isAvailable, bool isCurrent, bool isVisited)
        {
            Color color;
            switch (type)
            {
                case MapRouteNodeType.Start:
                    color = new Color(0.16f, 0.20f, 0.27f, 1f);
                    break;
                case MapRouteNodeType.NormalBattle:
                    color = new Color(0.56f, 0.30f, 0.25f, 1f);
                    break;
                case MapRouteNodeType.EliteBattle:
                    color = new Color(0.68f, 0.25f, 0.24f, 1f);
                    break;
                case MapRouteNodeType.Shop:
                    color = new Color(0.63f, 0.46f, 0.20f, 1f);
                    break;
                case MapRouteNodeType.Event:
                    color = new Color(0.68f, 0.55f, 0.25f, 1f);
                    break;
                case MapRouteNodeType.Boss:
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

        private static Color GetMarkerColor(MapRouteNodeType type)
        {
            return type == MapRouteNodeType.Boss
                ? new Color(1f, 0.91f, 0.98f, 1f)
                : new Color(1f, 0.93f, 0.79f, 1f);
        }

        private static string GetMarker(MapRouteNodeType type)
        {
            switch (type)
            {
                case MapRouteNodeType.NormalBattle:
                    return "N";
                case MapRouteNodeType.EliteBattle:
                    return "E";
                case MapRouteNodeType.Shop:
                    return "$";
                case MapRouteNodeType.Event:
                    return "?";
                case MapRouteNodeType.Boss:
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
