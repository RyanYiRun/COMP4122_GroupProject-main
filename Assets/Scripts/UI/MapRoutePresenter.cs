using System;
using System.Collections.Generic;
using COMP4122.Flow;
using COMP4122.Flow.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace COMP4122.UI
{
    public sealed class MapRoutePresenter : MonoBehaviour
    {
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private RectTransform mapArea;
        [SerializeField] private MapRouteNodeView[] nodeViews;
        [SerializeField] private Image[] connectionDashes;
        [SerializeField] private TMP_Text currentNodeText;
        [SerializeField] private Sprite normalBattleIcon;
        [SerializeField] private Sprite eliteBattleIcon;
        [SerializeField] private Sprite shopIcon;
        [SerializeField] private Sprite bossIcon;
        [SerializeField] private Sprite eventIcon;

        private IRunMapEvents events;
        private IRunMapCommands commands;
        private bool subscribed;
        private bool setupValid;
        private void Awake()
        {
            setupValid = panel != null &&
                         mapArea != null &&
                         nodeViews != null &&
                         nodeViews.Length > 0 &&
                         connectionDashes != null &&
                         connectionDashes.Length > 0 &&
                         currentNodeText != null;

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
                Debug.LogError("MapRoutePresenter requires a panel, map area, node views, connection images, current-node text, and fallback icons.", this);
            }

            SetVisible(false);
        }

        public void Bind(IRunMapEvents eventSource, IRunMapCommands commandSource)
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

            events.MapOpened += HandleMapOpened;
            events.MapClosed += HandleMapClosed;
            events.RunEnded += HandleRunEnded;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed || events == null)
            {
                return;
            }

            events.MapOpened -= HandleMapOpened;
            events.MapClosed -= HandleMapClosed;
            events.RunEnded -= HandleRunEnded;
            subscribed = false;
        }

        private void HandleMapOpened(MapViewData map)
        {
            SetVisible(false);

            if (!setupValid)
            {
                Debug.LogError("MapRoutePresenter cannot display the map because its UI references are invalid.", this);
                return;
            }

            if (map == null || map.Nodes == null || map.Nodes.Count == 0 || map.Rows < 1)
            {
                Debug.LogError("Map event contained null or empty map data.", this);
                return;
            }

            var nodesById = new Dictionary<string, MapNodeViewData>(map.Nodes.Count);
            var rows = new List<MapNodeViewData>[map.Rows + 1];
            MapNodeViewData currentNode = null;
            for (int i = 0; i < map.Nodes.Count; i++)
            {
                MapNodeViewData node = map.Nodes[i];
                if (node == null ||
                    string.IsNullOrWhiteSpace(node.Id) ||
                    node.Row < 0 ||
                    node.Row > map.Rows ||
                    node.Column < 0 ||
                    node.NextIds == null ||
                    nodesById.ContainsKey(node.Id))
                {
                    Debug.LogError($"Map event contained an invalid or duplicate node at index {i}.", this);
                    return;
                }

                nodesById.Add(node.Id, node);
                if (rows[node.Row] == null)
                {
                    rows[node.Row] = new List<MapNodeViewData>();
                }

                rows[node.Row].Add(node);
                if (node.Visited && (currentNode == null || node.Row > currentNode.Row))
                {
                    currentNode = node;
                }
            }

            var positionsById = new Dictionary<string, Vector2>(map.Nodes.Count);
            for (int row = 0; row < rows.Length; row++)
            {
                List<MapNodeViewData> rowNodes = rows[row];
                if (rowNodes == null)
                {
                    continue;
                }

                rowNodes.Sort((left, right) => left.Column.CompareTo(right.Column));
                for (int i = 0; i < rowNodes.Count; i++)
                {
                    float x = 0.08f + 0.84f * row / map.Rows;
                    float y = 0.2f + 0.6f * (i + 1f) / (rowNodes.Count + 1f);
                    positionsById.Add(rowNodes[i].Id, NormalizedToLocalPosition(new Vector2(x, y)));
                }
            }

            int connectionCount = 0;
            for (int i = 0; i < map.Nodes.Count; i++)
            {
                MapNodeViewData node = map.Nodes[i];
                var uniqueNextIds = new HashSet<string>();
                for (int j = 0; j < node.NextIds.Count; j++)
                {
                    string nextId = node.NextIds[j];
                    if (string.IsNullOrWhiteSpace(nextId) ||
                        !nodesById.TryGetValue(nextId, out MapNodeViewData nextNode) ||
                        nextNode.Row != node.Row + 1 ||
                        !uniqueNextIds.Add(nextId))
                    {
                        Debug.LogError($"Map event contained an invalid connection from node '{node.Id}'.", this);
                        return;
                    }

                    connectionCount++;
                }
            }

            if (connectionCount > connectionDashes.Length)
            {
                Debug.LogError($"Map requires {connectionCount} connection images, but only {connectionDashes.Length} are assigned.", this);
                return;
            }

            if (!EnsureNodeViewCapacity(map.Nodes.Count))
            {
                return;
            }

            for (int i = 0; i < nodeViews.Length; i++)
            {
                if (i >= map.Nodes.Count)
                {
                    nodeViews[i].Hide();
                    continue;
                }

                MapNodeViewData node = map.Nodes[i];
                bool isCurrent = currentNode != null && node.Id == currentNode.Id;
                if (!nodeViews[i].Bind(node, isCurrent, HandleNodeSelected, GetFallbackIcon(node.Type)))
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

            int connectionIndex = 0;
            for (int i = 0; i < map.Nodes.Count; i++)
            {
                MapNodeViewData node = map.Nodes[i];
                for (int j = 0; j < node.NextIds.Count; j++)
                {
                    string nextId = node.NextIds[j];
                    DrawConnection(
                        connectionIndex++,
                        positionsById[node.Id],
                        positionsById[nextId],
                        nodesById[nextId].Visited);
                }
            }

            string status = currentNode == null
                ? $"ACT {map.Act}/{map.TotalActs} - CHOOSE A ROUTE"
                : $"ACT {map.Act}/{map.TotalActs} - CURRENT: {GetNodeLabel(currentNode.Type)}";
            currentNodeText.text = string.IsNullOrWhiteSpace(map.Message)
                ? status
                : map.Message + "\n" + status;
            SetVisible(true);
        }

        private bool EnsureNodeViewCapacity(int required)
        {
            if (nodeViews.Length >= required)
            {
                return true;
            }

            MapRouteNodeView template = nodeViews[0];
            var expanded = new MapRouteNodeView[required];
            Array.Copy(nodeViews, expanded, nodeViews.Length);
            for (int i = nodeViews.Length; i < required; i++)
            {
                MapRouteNodeView clone = Instantiate(template, mapArea, false);
                clone.gameObject.name = $"Route Node Runtime {i + 1}";
                clone.Hide();
                expanded[i] = clone;
            }

            nodeViews = expanded;
            return true;
        }

        private void HandleMapClosed()
        {
            SetVisible(false);
        }

        private void HandleRunEnded(RunSummaryViewData summary)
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

            commands.ChooseNode(nodeId);
        }

        private Sprite GetFallbackIcon(NodeType nodeType)
        {
            switch (nodeType)
            {
                case NodeType.Battle:
                    return normalBattleIcon;
                case NodeType.Elite:
                    return eliteBattleIcon;
                case NodeType.Shop:
                    return shopIcon;
                case NodeType.Event:
                    return eventIcon;
                case NodeType.Boss:
                    return bossIcon;
                default:
                    return null;
            }
        }

        private static string GetNodeLabel(NodeType nodeType)
        {
            switch (nodeType)
            {
                case NodeType.Battle:
                    return "BATTLE";
                case NodeType.Elite:
                    return "ELITE";
                case NodeType.Shop:
                    return "SHOP";
                case NodeType.Event:
                    return "EVENT";
                case NodeType.Boss:
                    return "BOSS";
                default:
                    return nodeType.ToString().ToUpperInvariant();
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
            Image line = connectionDashes[connectionIndex];
            Vector2 delta = end - start;
            RectTransform rect = line.rectTransform;
            rect.anchoredPosition = (start + end) * 0.5f;
            rect.sizeDelta = new Vector2(delta.magnitude, 5f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            line.color = isVisited
                ? new Color(0.96f, 0.73f, 0.30f, 0.95f)
                : new Color(0.88f, 0.79f, 0.61f, 0.75f);
            line.raycastTarget = false;
            line.gameObject.SetActive(true);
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
