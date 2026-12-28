using UnityEngine;
using Overload.Core;

namespace Overload.Presentation
{
    public sealed class CameraJuice
    {
        readonly Camera camera;
        int width, height;
        float shake;
        bool shakeEnabled=true;
        public bool ShakeEnabled
        {
            get=>shakeEnabled;
            set { shakeEnabled=value; if(!value) { shake=0; Update(0); } }
        }
        public float Freeze { get; private set; }

        public CameraJuice(Camera main)
        {
            camera = main;
            var clear = new GameObject("Letterbox", typeof(Camera)).GetComponent<Camera>();
            clear.depth = camera.depth - 1;
            clear.clearFlags = CameraClearFlags.SolidColor;
            clear.cullingMask = 0;
            clear.backgroundColor = Color.black;
            camera.backgroundColor = Color.black;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.orthographic = true;
            camera.orthographicSize = 3.6f;
            Update(0);
        }

        public void Feed(EventKind kind, float stop)
        {
            if (kind == EventKind.PhaseThroughTriggered) Freeze = stop;
            if(!shakeEnabled) return;
            if(kind==EventKind.DrillImpact || kind==EventKind.BossPhaseChanged || kind==EventKind.BossDefeated) shake=.23f;
            if (kind == EventKind.WallImpact || kind == EventKind.PlayerDamaged || kind == EventKind.OverloadTriggered) shake = .12f;
        }

        public void Update(float dt)
        {
            if (width != Screen.width || height != Screen.height)
            {
                width = Screen.width;
                height = Screen.height;
                float ratio = width * 9f / (16 * Mathf.Max(1,height));
                float w = Mathf.Min(1,1/ratio), h = Mathf.Min(1,ratio);
                camera.rect = new Rect((1-w)/2,(1-h)/2,w,h);
            }
            Freeze = Mathf.Max(0, Freeze - dt);
            shake = Mathf.Max(0,shake-dt);
            camera.transform.position = new Vector3(6.4f + .2f*shake*Mathf.Sin(135*shake),3.6f,-10);
        }
    }
}
