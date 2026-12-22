using System.Collections.Generic;
using UnityEngine;

namespace Prototype3D
{
    /// <summary>
    /// ロボットが通った経路を「光の軌跡ライン」と「足跡ドット」で可視化する。
    /// 試行錯誤時にどこで曲がり損ねたか一目で分かる。
    /// </summary>
    public class RobotTrailVisualizer : MonoBehaviour
    {
        [SerializeField] private float lineHeight = 0.145f;
        [SerializeField] private float lineWidth = 0.11f;
        [SerializeField] private Color trailColor = new Color(0.22f, 0.88f, 1.0f, 0.85f);
        [SerializeField] private Color dotColor = new Color(0.55f, 0.96f, 1.0f, 0.95f);

        private LineRenderer lineRenderer;
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<GameObject> footprintDots = new List<GameObject>();
        private Material dotMaterial;

        private void Awake()
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
            lineRenderer.useWorldSpace = true;
            lineRenderer.startWidth = lineWidth;
            lineRenderer.endWidth = lineWidth;
            lineRenderer.numCornerVertices = 4;
            lineRenderer.numCapVertices = 4;
            lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lineRenderer.receiveShadows = false;

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null)
            {
                var lineMat = new Material(unlit);
                lineMat.SetColor("_BaseColor", trailColor);
                lineRenderer.material = lineMat;

                dotMaterial = new Material(unlit);
                dotMaterial.SetColor("_BaseColor", dotColor);
            }

            lineRenderer.positionCount = 0;
        }

        public void ResetTrail(Vector3 startWorldPos)
        {
            ClearTrail();
            AddPoint(startWorldPos, spawnDot: true);
        }

        public void AddPoint(Vector3 worldPos, bool spawnDot = true)
        {
            Vector3 p = new Vector3(worldPos.x, lineHeight, worldPos.z);
            if (points.Count > 0 && Vector3.Distance(points[points.Count - 1], p) < 0.05f)
            {
                return;
            }

            points.Add(p);
            lineRenderer.positionCount = points.Count;
            lineRenderer.SetPosition(points.Count - 1, p);

            if (spawnDot)
            {
                var dot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                dot.name = $"Footprint_{footprintDots.Count}";
                Destroy(dot.GetComponent<Collider>());
                dot.transform.SetParent(transform, true);
                dot.transform.position = p;
                dot.transform.localScale = new Vector3(0.22f, 0.015f, 0.22f);
                if (dotMaterial != null) dot.GetComponent<Renderer>().sharedMaterial = dotMaterial;
                footprintDots.Add(dot);
            }
        }

        public void ClearTrail()
        {
            points.Clear();
            if (lineRenderer != null) lineRenderer.positionCount = 0;

            foreach (var d in footprintDots)
            {
                if (d != null) Destroy(d);
            }
            footprintDots.Clear();
        }
    }
}
