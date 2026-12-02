using UnityEngine;

namespace COMP4122.Combat
{
    /// <summary>
    /// Keeps the whole arena visible at any aspect ratio. The camera is authored at 16:9
    /// (orthographic size 5.4 for a 19.2 x 10.8 playfield); on a taller screen that size
    /// crops the left and right edges, which is exactly where enemies spawn. This widens the
    /// view until the full playfield width fits, and never zooms in past the tuned height.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class ArenaCameraFit : MonoBehaviour
    {
        private const float HalfWidth = 9.6f;
        private const float HalfHeight = 5.4f;

        private Camera cachedCamera;
        private int frames;
        private bool logged;

        /// <summary>Adds the fit to the main camera once per run.</summary>
        public static void Install()
        {
            Camera main = Camera.main;
            if (main == null || main.GetComponent<ArenaCameraFit>() != null)
            {
                return;
            }

            main.gameObject.AddComponent<ArenaCameraFit>();
        }

        private void Awake()
        {
            cachedCamera = GetComponent<Camera>();
            Apply();
        }

        private void Update()
        {
            frames++;

            // The engine applies its own stored resolution after BeforeSceneLoad has run, so a
            // fullscreen build can still come up at a small size. Re-assert the native size on
            // the first few frames, then report what actually stuck.
            if (frames <= 3)
            {
                int w = Display.main.systemWidth;
                int h = Display.main.systemHeight;
                if (w > 0 && h > 0 && (Screen.width != w || Screen.height != h))
                {
                    Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
                }
            }

            Apply();
        }

        private void Apply()
        {
            if (cachedCamera == null || !cachedCamera.orthographic)
            {
                return;
            }

            float aspect = cachedCamera.aspect;
            if (aspect <= 0.01f)
            {
                return;
            }

            float needed = HalfWidth / aspect;
            cachedCamera.orthographicSize = Mathf.Max(HalfHeight, needed);

        }
    }
}
