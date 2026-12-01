using System.Collections.Generic;
using COMP4122.UI.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace COMP4122.UI
{
    public sealed class MapRoutePresenter : MonoBehaviour
    {
        private const int DashesPerConnection = 6;

        [SerializeField] private CanvasGroup panel;
        [SerializeField] private RectTransform mapArea;
        [SerializeField] private MapRouteNodeView[] nodeViews;
        [SerializeField] private Image[] connectionDashes;
        [SerializeField] private TMP_Text currentNodeText;
        [SerializeField] private Sprite normalBattleIcon;
        [SerializeField] private Sprite eliteBattleIcon;
        [SerializeField] private Sprite shopIcon;
        [SerializeField] private Sprite bossIcon;

        private IRunMapUiEvents events;
        private IRunMapUiCommands commands;
        private bool subscribed;
        private bool setupValid;

        private void Awake()
        {
            setupValid = panel != null &&
                         mapArea != null &&
                         nodeViews != null &&
                         nodeViews.Length > 0 &&
                         connectionDashes != null &&
                         currentNodeText != null &&
                         normalBattleIcon != null &&
                         eliteBattleIcon != null &&
                         shopIcon != null &&
                         bossIcon != null;

            if (setupValid)
            {
                for (int i = 0; i < nodeViews.Length; i++)
                {
                    if (nodeViews[i] == null || nodeViews[i].RectTransform == null)
                    {
                        setupValid = false;
                        break;
                    }
                }

                for (int i = 0; i < connectionDashes.Length; i++)
                {
                    if (connectionDashes[i] == null)
                    {
                        setupValid = false;
                        break;
                    }
                }
            }

            if (!setupValid)
            {
                Debug.LogError("MapRoutePresenter requires a panel, map area, node views, connection dashes, current-node text, and fallback icons.", this);
            }

            SetVisible(false);
        }

        public void Bind(IRunMapUiEvents eventSource, IRunMapUiCommands commandSource)
        {
            if (eventSource == null || commandSource == null)
            {
                Debug.LogError("MapRoutePresenter requires non-null map events and commands.", this);
                return;
            }

            Unsubscribe();
            events = eventSource;
            commands = commandSource;
            Subscribe();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled || events == null || subscribed)
            {
                return;
            }

            events.MapRouteOpened += HandleMapRouteOpened;
            events.MapRouteClosed += HandleMapRouteClosed;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed || events == null)
            {
                return;
            }

            events.MapRouteOpened -= HandleMapRouteOpened;
            events.MapRouteClosed -= HandleMapRouteClosed;
            subscribed = false;
        }

        private void HandleMapRouteOpened(MapRouteSnapshot snapshot)
        {
            SetVisible(false);

            if (!setupValid)
            {
                Debug.LogError("MapRoutePresenter cannot display the map because its UI references are invalid.", this);
                return;
            }

            if (snapshot == null || snapshot.Nodes == null || snapshot.Connections == null ||
                snapshot.Nodes.Count == 0 || snapshot.Nodes.Count > nodeViews.Length ||
                snapshot.Connections.Count * DashesPerConnection > connectionDashes.Length)
            {
                Debug.LogError("Map route snapshot has null or unsupported node/connection data.", this);
                return;
            }

            var nodesById = new Dictionary<string, MapRouteNodeViewData>();
            var positionsById = new Dictionary<string, Vector2>();
            MapRouteNodeViewData currentNode = null;
            for (int i = 0; i < snapshot.Nodes.Count; i++)
            {
                MapRouteNodeViewData node = snapshot.Nodes[i];
                if (node == null || string.IsNullOrWhiteSpace(node.Id) ||
                    string.IsNullOrWhiteSpace(node.Title) ||
                    node.Position.x < 0f || node.Position.x > 1f ||
                    node.Position.y < 0f || node.Position.y > 1f ||
                    nodesById.ContainsKey(node.Id))
                {
                    Debug.LogError($"Map route snapshot has an invalid or duplicate node at index {i}.", this);
                    return;
                }

                nodesById.Add(node.Id, node);
                positionsById.Add(node.Id, NormalizedToLocalPosition(node.Position));
                if (node.IsCurrent)
                {
                    if (currentNode != null)
                    {
                        Debug.LogError("Map route snapshot cannot have more than one current node.", this);
                        return;
                    }

                    currentNode = node;
                }
            }

            for (int i = 0; i < snapshot.Connections.Count; i++)
            {
                MapRouteConnectionViewData connection = snapshot.Connections[i];
                if (connection == null ||
                    string.IsNullOrWhiteSpace(connection.FromNodeId) ||
                    string.IsNullOrWhiteSpace(connection.ToNodeId) ||
                    !nodesById.ContainsKey(connection.FromNodeId) ||
                    !nodesById.ContainsKey(connection.ToNodeId) ||
                    connection.FromNodeId == connection.ToNodeId)
                {
                    Debug.LogError($"Map route snapshot has an invalid connection at index {i}.", this);
                    return;
                }
            }

            for (int i = 0; i < nodeViews.Length; i++)
            {
                if (i >= snapshot.Nodes.Count)
                {
                    nodeViews[i].Hide();
                    continue;
                }

                MapRouteNodeViewData node = snapshot.Nodes[i];
                if (!nodeViews[i].Bind(node, HandleNodeSelected, GetFallbackIcon(node.Type)))
                {
                    Debug.LogError($"Map route node view at index {i} could not be bound.", this);
                    return;
                }

                nodeViews[i].RectTransform.anchoredPosition = positionsById[node.Id];
            }

            for (int i = 0; i < connectionDashes.Length; i++)
            {
                connectionDashes[i].gameObject.SetActive(false);
            }

            for (int i = 0; i < snapshot.Connections.Count; i++)
            {
                MapRouteConnectionViewData connection = snapshot.Connections[i];
                DrawConnection(i, positionsById[connection.FromNodeId], positionsById[connection.ToNodeId], connection.IsVisited);
            }

            currentNodeText.text = currentNode == null
                ? "CHOOSE A ROUTE"
                : $"CURRENT: {currentNode.Title.ToUpperInvariant()}";
            SetVisible(true);
        }

        private void HandleMapRouteClosed()
        {
            SetVisible(false);
        }

        private void HandleNodeSelected(string nodeId)
        {
            if (commands == null)
            {
                Debug.LogError("MapRoutePresenter has no map command source.", this);
                return;
            }

            commands.SelectMapRouteNode(nodeId);
        }

        private Sprite GetFallbackIcon(MapRouteNodeType nodeType)
        {
            switch (nodeType)
            {
                case MapRouteNodeType.NormalBattle:
                    return normalBattleIcon;
                case MapRouteNodeType.EliteBattle:
                    return eliteBattleIcon;
                case MapRouteNodeType.Shop:
                    return shopIcon;
                case MapRouteNodeType.Boss:
                    return bossIcon;
                default:
                    return null;
            }
        }

        private Vector2 NormalizedToLocalPosition(Vector2 normalizedPosition)
        {
            Rect rect = mapArea.rect;
            return new Vector2(
                (normalizedPosition.x - 0.5f) * rect.width,
                (normalizedPosition.y - 0.5f) * rect.height);
        }

        private void DrawConnection(int connectionIndex, Vector2 start, Vector2 end, bool isVisited)
        {
            Vector2 delta = end - start;
            float length = delta.magnitude;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            Color color = isVisited
                ? new Color(0.96f, 0.73f, 0.30f, 0.95f)
                : new Color(0.88f, 0.79f, 0.61f, 0.75f);

            for (int i = 0; i < DashesPerConnection; i++)
            {
                Image dash = connectionDashes[connectionIndex * DashesPerConnection + i];
                RectTransform rect = dash.rectTransform;
                float fraction = (i + 0.5f) / DashesPerConnection;
                rect.anchoredPosition = start + delta * fraction;
                rect.sizeDelta = new Vector2(length / DashesPerConnection * 0.52f, 5f);
                rect.localRotation = Quaternion.Euler(0f, 0f, angle);
                dash.color = color;
                dash.gameObject.SetActive(true);
            }
        }

        private void SetVisible(bool visible)
        {
            if (panel == null)
            {
                return;
            }

            panel.alpha = visible ? 1f : 0f;
            panel.interactable = visible;
            panel.blocksRaycasts = visible;
        }
    }
}
