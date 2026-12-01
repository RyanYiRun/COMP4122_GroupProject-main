using System.Collections.Generic;
using COMP4122.Flow.Contracts;
using UnityEngine;

namespace COMP4122.Flow
{
    /// <summary>
    /// shortcut: plain IMGUI route picker and run-over screen so the flow is playable before
    /// C builds the real map screen. Replace by binding C's view to IRunMapEvents/IRunMapCommands
    /// and removing this component.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TempRouteMapGui : MonoBehaviour
    {
        private const float ReferenceHeight = 720f;
        private const float ButtonWidth = 110f;
        private const float ButtonHeight = 34f;
        private const float RowSpacing = 44f;

        private RunFlowController flow;
        private MapViewData map;
        private RunSummaryViewData summary;
        private GUIStyle centered;

        private void Awake()
        {
            flow = GetComponent<RunFlowController>();
        }

        private void OnEnable()
        {
            if (flow == null)
            {
                return;
            }

            flow.MapOpened += HandleMapOpened;
            flow.MapClosed += HandleMapClosed;
            flow.RunEnded += HandleRunEnded;
        }

        private void OnDisable()
        {
            if (flow == null)
            {
                return;
            }

            flow.MapOpened -= HandleMapOpened;
            flow.MapClosed -= HandleMapClosed;
            flow.RunEnded -= HandleRunEnded;
        }

        private void HandleMapOpened(MapViewData data) => map = data;

        private void HandleMapClosed() => map = null;

        private void HandleRunEnded(RunSummaryViewData data)
        {
            map = null;
            summary = data;
        }

        private void OnGUI()
        {
            if (map == null && summary == null)
            {
                return;
            }

            float scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            centered ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = 14 };

            if (summary != null)
            {
                DrawSummary(width);
            }
            else
            {
                DrawMap(width);
            }
        }

        private void DrawSummary(float width)
        {
            Rect box = new Rect((width - 420f) / 2f, 220f, 420f, 230f);
            GUI.Box(box, summary.Won ? "VICTORY" : "RUN OVER");
            GUI.Label(new Rect(box.x + 20f, box.y + 35f, box.width - 40f, 110f),
                $"{summary.Message}\nNodes cleared: {summary.NodesCleared}", centered);

            if (GUI.Button(new Rect(box.x + 135f, box.y + 165f, 150f, 40f), "Back To Menu"))
            {
                flow.StartNewRun();
            }
        }

        private void DrawMap(float width)
        {
            // Starts below C's HUD bar; the message band fits three lines.
            float top = 110f;
            float height = (map.Rows + 1) * RowSpacing + 120f;
            GUI.Box(new Rect((width - 560f) / 2f, top, 560f, height), $"ACT {map.Act} / {map.TotalActs}  -  choose your route");

            if (!string.IsNullOrEmpty(map.Message))
            {
                GUI.Label(new Rect((width - 520f) / 2f, top + 20f, 520f, 66f), map.Message, centered);
            }

            // Boss row on top, entry row at the bottom, so the route reads upward.
            Dictionary<int, List<MapNodeViewData>> rows = new Dictionary<int, List<MapNodeViewData>>();
            foreach (MapNodeViewData node in map.Nodes)
            {
                if (!rows.TryGetValue(node.Row, out List<MapNodeViewData> row))
                {
                    rows[node.Row] = row = new List<MapNodeViewData>();
                }

                row.Add(node);
            }

            for (int r = map.Rows; r >= 0; r--)
            {
                if (!rows.TryGetValue(r, out List<MapNodeViewData> row))
                {
                    continue;
                }

                float y = top + 96f + ((map.Rows - r) * RowSpacing);
                float rowWidth = row.Count * (ButtonWidth + 12f);
                float x = (width - rowWidth) / 2f;

                foreach (MapNodeViewData node in row)
                {
                    GUI.enabled = node.Selectable;
                    string label = node.Visited ? $"[{node.Type}]" : node.Type.ToString();
                    if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), label))
                    {
                        flow.ChooseNode(node.Id);
                    }

                    x += ButtonWidth + 12f;
                }
            }

            GUI.enabled = true;
        }
    }
}
