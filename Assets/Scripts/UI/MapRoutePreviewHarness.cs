using System;
using System.Collections.Generic;
using COMP4122.Flow;
using COMP4122.Flow.Contracts;
using UnityEngine;

namespace COMP4122.UI
{
    public sealed class MapRoutePreviewHarness : MonoBehaviour, IRunMapEvents, IRunMapCommands
    {
        private sealed class PreviewNode
        {
            public readonly string Id;
            public readonly NodeType Type;
            public readonly int Row;
            public readonly int Column;
            public readonly string[] NextIds;

            public PreviewNode(string id, NodeType type, int row, int column, params string[] nextIds)
            {
                Id = id;
                Type = type;
                Row = row;
                Column = column;
                NextIds = nextIds;
            }
        }

        [SerializeField] private MapRoutePresenter presenter;
        [SerializeField] private bool previewOnPlay = true;

        private static readonly PreviewNode[] PreviewNodes =
        {
            new PreviewNode("start", NodeType.Battle, 0, 0, "normal-1", "elite-1", "shop-1"),
            new PreviewNode("normal-1", NodeType.Battle, 1, 0, "normal-2", "event-1"),
            new PreviewNode("elite-1", NodeType.Elite, 1, 1, "event-1"),
            new PreviewNode("shop-1", NodeType.Shop, 1, 2, "event-1", "shop-2"),
            new PreviewNode("normal-2", NodeType.Battle, 2, 0, "elite-2", "event-2"),
            new PreviewNode("event-1", NodeType.Event, 2, 1, "elite-2", "event-2"),
            new PreviewNode("shop-2", NodeType.Shop, 2, 2, "event-2"),
            new PreviewNode("elite-2", NodeType.Elite, 3, 0, "boss"),
            new PreviewNode("event-2", NodeType.Event, 3, 1, "boss"),
            new PreviewNode("boss", NodeType.Boss, 4, 0)
        };

        private readonly HashSet<string> visitedNodeIds = new HashSet<string>();
        private RunFlowController flow;
        private string currentNodeId;

        public event Action<MapViewData> MapOpened;
        public event Action MapClosed;
        public event Action<RunSummaryViewData> RunEnded;

        private void Awake()
        {
            if (presenter == null)
            {
                presenter = GetComponentInChildren<MapRoutePresenter>(true);
            }

            if (presenter == null)
            {
                Debug.LogError("MapRoutePreviewHarness requires a MapRoutePresenter reference.", this);
                return;
            }

            flow = FindObjectOfType<RunFlowController>();
            if (flow != null)
            {
                presenter.Bind(flow, flow);
                return;
            }

            if (previewOnPlay)
            {
                presenter.Bind(this, this);
            }
        }

        private void Start()
        {
            if (flow != null || !previewOnPlay || presenter == null)
            {
                return;
            }

            MapOpened?.Invoke(BuildPreviewMap());
        }

        public void ChooseNode(string nodeId)
        {
            if (string.IsNullOrWhiteSpace(nodeId))
            {
                Debug.LogError("Map route selection requires a node ID.", this);
                return;
            }

            if (!IsSelectable(nodeId))
            {
                Debug.LogError($"Preview map rejected unavailable route node '{nodeId}'.", this);
                return;
            }

            currentNodeId = nodeId;
            visitedNodeIds.Add(nodeId);
            MapClosed?.Invoke();
            if (nodeId == "boss")
            {
                RunEnded?.Invoke(new RunSummaryViewData(true, 1, visitedNodeIds.Count, "Preview complete."));
                return;
            }

            MapOpened?.Invoke(BuildPreviewMap());
        }

        public void StartNewRun()
        {
            currentNodeId = null;
            visitedNodeIds.Clear();
            MapOpened?.Invoke(BuildPreviewMap());
        }

        private bool IsSelectable(string nodeId)
        {
            if (currentNodeId == null)
            {
                return nodeId == PreviewNodes[0].Id;
            }

            for (int i = 0; i < PreviewNodes.Length; i++)
            {
                PreviewNode node = PreviewNodes[i];
                if (node.Id != currentNodeId)
                {
                    continue;
                }

                for (int j = 0; j < node.NextIds.Length; j++)
                {
                    if (node.NextIds[j] == nodeId)
                    {
                        return true;
                    }
                }

                return false;
            }

            return false;
        }

        private MapViewData BuildPreviewMap()
        {
            var nodes = new List<MapNodeViewData>(PreviewNodes.Length);
            for (int i = 0; i < PreviewNodes.Length; i++)
            {
                PreviewNode node = PreviewNodes[i];
                bool selectable = currentNodeId == null
                    ? node.Row == 0
                    : IsSelectable(node.Id);
                nodes.Add(new MapNodeViewData(
                    node.Id,
                    node.Type,
                    node.Row,
                    node.Column,
                    node.NextIds,
                    selectable,
                    visitedNodeIds.Contains(node.Id)));
            }

            return new MapViewData(1, FlowContent.Acts, 4, nodes, null);
        }
    }
}
