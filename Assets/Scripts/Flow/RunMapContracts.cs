using System;
using System.Collections.Generic;

namespace COMP4122.Flow.Contracts
{
    /// <summary>Presentation-only map node. Id is the stable key sent back to B.</summary>
    public sealed class MapNodeViewData
    {
        public string Id { get; }
        public NodeType Type { get; }
        public int Row { get; }
        public int Column { get; }
        public IReadOnlyList<string> NextIds { get; }
        public bool Selectable { get; }
        public bool Visited { get; }

        public MapNodeViewData(string id, NodeType type, int row, int column, IReadOnlyList<string> nextIds, bool selectable, bool visited)
        {
            Id = id;
            Type = type;
            Row = row;
            Column = column;
            NextIds = nextIds;
            Selectable = selectable;
            Visited = visited;
        }
    }

    /// <summary>The whole act map plus an optional message (event outcome, unlock notice).</summary>
    public sealed class MapViewData
    {
        public int Act { get; }
        public int TotalActs { get; }
        public int Rows { get; }
        public IReadOnlyList<MapNodeViewData> Nodes { get; }
        public string Message { get; }

        public MapViewData(int act, int totalActs, int rows, IReadOnlyList<MapNodeViewData> nodes, string message)
        {
            Act = act;
            TotalActs = totalActs;
            Rows = rows;
            Nodes = nodes;
            Message = message;
        }
    }

    public sealed class RunSummaryViewData
    {
        public bool Won { get; }
        public int ActReached { get; }
        public int NodesCleared { get; }
        public string Message { get; }

        public RunSummaryViewData(bool won, int actReached, int nodesCleared, string message)
        {
            Won = won;
            ActReached = actReached;
            NodesCleared = nodesCleared;
            Message = message;
        }
    }

    /// <summary>
    /// B publishes the map whenever the player must pick the next node, closes it when a node
    /// starts, and publishes a summary once when the run ends.
    /// </summary>
    public interface IRunMapEvents
    {
        event Action<MapViewData> MapOpened;
        event Action MapClosed;
        event Action<RunSummaryViewData> RunEnded;
    }

    /// <summary>UI forwards intent only; B validates the route and owns run restarts.</summary>
    public interface IRunMapCommands
    {
        void ChooseNode(string nodeId);
        void StartNewRun();
    }
}
