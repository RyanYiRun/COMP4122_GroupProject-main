using COMP4122.Flow.Contracts;
using UnityEngine;

namespace COMP4122.Flow
{
    /// <summary>
    /// shortcut: plain IMGUI run-over screen (Victory / Run Over + Back To Menu). C's RouteMap
    /// prefab now draws the map; replace this with a C-owned panel bound to IRunMapEvents.RunEnded.
    /// Added by RunFlowController so the run can never end without a way back to the menu.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RunOverGui : MonoBehaviour
    {
        private const float ReferenceHeight = 720f;

        private RunFlowController flow;
        private RunSummaryViewData summary;
        private GUIStyle centered;

        private void Awake()
        {
            flow = GetComponent<RunFlowController>();
        }

        private void OnEnable()
        {
            if (flow != null)
            {
                flow.RunEnded += HandleRunEnded;
            }
        }

        private void OnDisable()
        {
            if (flow != null)
            {
                flow.RunEnded -= HandleRunEnded;
            }
        }

        private void HandleRunEnded(RunSummaryViewData data)
        {
            summary = data;
        }

        private void OnGUI()
        {
            if (summary == null)
            {
                return;
            }

            float scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            centered ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = 14 };

            Rect box = new Rect((width - 420f) / 2f, 220f, 420f, 230f);
            GUI.Box(box, summary.Won ? "VICTORY" : "RUN OVER");
            GUI.Label(new Rect(box.x + 20f, box.y + 35f, box.width - 40f, 110f),
                $"{summary.Message}\nNodes cleared: {summary.NodesCleared}", centered);

            if (GUI.Button(new Rect(box.x + 135f, box.y + 165f, 150f, 40f), "Back To Menu"))
            {
                flow.StartNewRun();
            }
        }
    }
}
