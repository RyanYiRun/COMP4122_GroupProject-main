using System;
using System.Collections.Generic;
using COMP4122.UI.Contracts;
using UnityEngine;

namespace COMP4122.UI
{
    public sealed class MapRoutePreviewHarness : MonoBehaviour, IRunMapUiEvents, IRunMapUiCommands
    {
        private sealed class RouteLink
        {
            public readonly string From;
            public readonly string To;

            public RouteLink(string from, string to)
            {
                From = from;
                To = to;
            }
        }

        [SerializeField] private MapRoutePresenter presenter;
        [SerializeField] private Sprite playerIcon;
        [SerializeField] private bool previewOnPlay = true;

        private readonly HashSet<string> visitedNodeIds = new HashSet<string>();
        private readonly List<RouteLink> links = new List<RouteLink>
        {
            new RouteLink("start", "normal-1"),
            new RouteLink("start", "elite-1"),
            new RouteLink("start", "shop-1"),
            new RouteLink("normal-1", "normal-2"),
            new RouteLink("normal-1", "event-1"),
            new RouteLink("elite-1", "event-1"),
            new RouteLink("elite-1", "elite-2"),
            new RouteLink("shop-1", "event-1"),
            new RouteLink("shop-1", "shop-2"),
            new RouteLink("normal-2", "elite-2"),
            new RouteLink("normal-2", "event-2"),
            new RouteLink("event-1", "elite-2"),
            new RouteLink("event-1", "event-2"),
            new RouteLink("shop-2", "event-2"),
            new RouteLink("elite-2", "boss"),
            new RouteLink("event-2", "boss")
        };

        private string currentNodeId = "start";

        public event Action<MapRouteSnapshot> MapRouteOpened;
        public event Action MapRouteClosed;

        private void Start()
        {
            if (!previewOnPlay)
            {
                return;
            }

            if (presenter == null)
            {
                Debug.LogError("MapRoutePreviewHarness requires a MapRoutePresenter reference.", this);
                return;
            }

            presenter.Bind(this, this);
            MapRouteOpened?.Invoke(BuildPreviewMap());
        }

        public void SelectMapRouteNode(string nodeId)
        {
            if (string.IsNullOrWhiteSpace(nodeId))
            {
                Debug.LogError("Map route selection requires a node ID.", this);
                return;
            }

            bool isAvailable = false;
            for (int i = 0; i < links.Count; i++)
            {
                if (links[i].From == currentNodeId && links[i].To == nodeId)
                {
                    isAvailable = true;
                    break;
                }
            }

            if (!isAvailable)
            {
                Debug.LogError($"Preview map rejected unavailable route node '{nodeId}'.", this);
                return;
            }

            visitedNodeIds.Add(nodeId);
            currentNodeId = nodeId;
            MapRouteOpened?.Invoke(BuildPreviewMap());
        }

        private MapRouteSnapshot BuildPreviewMap()
        {
            var nodes = new List<MapRouteNodeViewData>
            {
                CreateNode("start", MapRouteNodeType.Start, "START", new Vector2(0.08f, 0.50f)),
                CreateNode("normal-1", MapRouteNodeType.NormalBattle, "NORMAL BATTLE", new Vector2(0.27f, 0.76f)),
                CreateNode("elite-1", MapRouteNodeType.EliteBattle, "ELITE BATTLE", new Vector2(0.27f, 0.50f)),
                CreateNode("shop-1", MapRouteNodeType.Shop, "SHOP", new Vector2(0.27f, 0.24f)),
                CreateNode("normal-2", MapRouteNodeType.NormalBattle, "NORMAL BATTLE", new Vector2(0.48f, 0.76f)),
                CreateNode("event-1", MapRouteNodeType.Event, "EVENT", new Vector2(0.48f, 0.50f)),
                CreateNode("shop-2", MapRouteNodeType.Shop, "SHOP", new Vector2(0.48f, 0.24f)),
                CreateNode("elite-2", MapRouteNodeType.EliteBattle, "ELITE BATTLE", new Vector2(0.70f, 0.66f)),
                CreateNode("event-2", MapRouteNodeType.Event, "EVENT", new Vector2(0.70f, 0.35f)),
                CreateNode("boss", MapRouteNodeType.Boss, "BOSS", new Vector2(0.91f, 0.50f))
            };

            var connections = new List<MapRouteConnectionViewData>();
            for (int i = 0; i < links.Count; i++)
            {
                RouteLink link = links[i];
                connections.Add(new MapRouteConnectionViewData(
                    link.From,
                    link.To,
                    visitedNodeIds.Contains(link.To)));
            }

            return new MapRouteSnapshot(nodes, connections);
        }

        private MapRouteNodeViewData CreateNode(string id, MapRouteNodeType type, string title, Vector2 position)
        {
            bool isCurrent = currentNodeId == id;
            bool isAvailable = false;
            for (int i = 0; i < links.Count; i++)
            {
                if (links[i].From == currentNodeId && links[i].To == id)
                {
                    isAvailable = true;
                    break;
                }
            }

            return new MapRouteNodeViewData(
                id,
                type,
                title,
                position,
                isAvailable,
                isCurrent,
                visitedNodeIds.Contains(id),
                type == MapRouteNodeType.Start ? playerIcon : null);
        }
    }
}
