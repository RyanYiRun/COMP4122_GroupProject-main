using System;
using System.Collections.Generic;

namespace COMP4122.Flow
{
    public sealed class MapNode
    {
        public int Id;
        public int Row;
        public int Column;
        public NodeType Type;
        public readonly List<int> Next = new List<int>(3);
        public readonly List<int> Previous = new List<int>(3);
    }

    /// <summary>
    /// One act: rows of 2-3 nodes, edges only between neighbouring rows, every last-row node
    /// leading to a single boss. Row 0 is the act's entry; the player may start on any of it.
    /// </summary>
    public sealed class ActMap
    {
        public readonly List<MapNode> Nodes = new List<MapNode>();
        public int Rows;
        public MapNode Boss;

        public MapNode Get(int id) => id >= 0 && id < Nodes.Count ? Nodes[id] : null;

        public IEnumerable<MapNode> Row(int row)
        {
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].Row == row)
                {
                    yield return Nodes[i];
                }
            }
        }
    }

    public static class MapGenerator
    {
        private const float BattleWeight = 50f;
        private const float EliteWeight = 15f;
        private const float EventWeight = 20f;

        public static ActMap Generate(int rows, Random random)
        {
            rows = Math.Max(2, rows);
            ActMap map = new ActMap { Rows = rows };
            List<List<MapNode>> grid = new List<List<MapNode>>(rows);

            for (int r = 0; r < rows; r++)
            {
                int width = random.Next(2, 4);
                List<MapNode> row = new List<MapNode>(width);
                for (int c = 0; c < width; c++)
                {
                    MapNode node = new MapNode { Id = map.Nodes.Count, Row = r, Column = c };
                    map.Nodes.Add(node);
                    row.Add(node);
                }

                grid.Add(row);
            }

            for (int r = 0; r < rows - 1; r++)
            {
                Connect(grid[r], grid[r + 1], random);
            }

            map.Boss = new MapNode { Id = map.Nodes.Count, Row = rows, Column = 0, Type = NodeType.Boss };
            map.Nodes.Add(map.Boss);
            foreach (MapNode last in grid[rows - 1])
            {
                Link(last, map.Boss);
            }

            for (int r = 0; r < rows; r++)
            {
                foreach (MapNode node in grid[r])
                {
                    node.Type = PickType(node, random);
                }
            }

            NormalizeTypes(grid, random);

            return map;
        }

        // Each node links to the proportional node below it, sometimes to a neighbour too,
        // then any node left without a parent is linked from its proportional parent.
        // Proportional mapping keeps the edges from crossing much, so routes stay readable.
        private static void Connect(List<MapNode> from, List<MapNode> to, Random random)
        {
            for (int i = 0; i < from.Count; i++)
            {
                int j = Proportional(i, from.Count, to.Count);
                Link(from[i], to[j]);

                if (random.NextDouble() < 0.5)
                {
                    int neighbour = j + (random.Next(2) == 0 ? -1 : 1);
                    if (neighbour >= 0 && neighbour < to.Count)
                    {
                        Link(from[i], to[neighbour]);
                    }
                }
            }

            for (int j = 0; j < to.Count; j++)
            {
                if (to[j].Previous.Count == 0)
                {
                    Link(from[Proportional(j, to.Count, from.Count)], to[j]);
                }
            }
        }

        private static int Proportional(int index, int count, int targetCount)
        {
            if (count <= 1)
            {
                return targetCount / 2;
            }

            return (int)Math.Round(index * (targetCount - 1) / (double)(count - 1));
        }

        private static void Link(MapNode a, MapNode b)
        {
            if (!a.Next.Contains(b.Id))
            {
                a.Next.Add(b.Id);
                b.Previous.Add(a.Id);
            }
        }

        private static NodeType PickType(MapNode node, Random random)
        {
            if (node.Row == 0)
            {
                return NodeType.Battle;
            }

            float elite = node.Row >= 2 ? EliteWeight : 0f;
            double roll = random.NextDouble() * (BattleWeight + elite + EventWeight);

            if ((roll -= BattleWeight) < 0)
            {
                return NodeType.Battle;
            }

            if ((roll -= elite) < 0)
            {
                return NodeType.Elite;
            }

            return NodeType.Event;
        }

        /// <summary>
        /// Keeps the random rolls from producing a map with no elite or no event, and stops
        /// elites from crowding the map: at most one per row, at most two per act.
        /// </summary>
        private static void NormalizeTypes(List<List<MapNode>> grid, Random random)
        {
            const int maxElitesPerMap = 2;
            int elites = 0;
            List<MapNode> eliteCandidates = new List<MapNode>();
            List<MapNode> eventCandidates = new List<MapNode>();

            for (int r = 0; r < grid.Count; r++)
            {
                int rowElites = 0;
                foreach (MapNode node in grid[r])
                {
                    if (node.Type == NodeType.Elite)
                    {
                        rowElites++;
                        elites++;
                        if (rowElites > 1 || elites > maxElitesPerMap)
                        {
                            node.Type = NodeType.Battle;
                            rowElites--;
                            elites--;
                        }
                    }

                    if (node.Type == NodeType.Event)
                    {
                        eventCandidates.Add(node);
                    }

                    if (node.Type == NodeType.Battle && r >= 2)
                    {
                        eliteCandidates.Add(node);
                    }
                }
            }

            if (elites == 0 && eliteCandidates.Count > 0)
            {
                eliteCandidates[random.Next(eliteCandidates.Count)].Type = NodeType.Elite;
            }

            if (eventCandidates.Count == 0)
            {
                List<MapNode> options = new List<MapNode>();
                for (int r = 1; r < grid.Count; r++)
                {
                    foreach (MapNode node in grid[r])
                    {
                        if (node.Type == NodeType.Battle)
                        {
                            options.Add(node);
                        }
                    }
                }

                if (options.Count > 0)
                {
                    options[random.Next(options.Count)].Type = NodeType.Event;
                }
            }
        }
    }
}
