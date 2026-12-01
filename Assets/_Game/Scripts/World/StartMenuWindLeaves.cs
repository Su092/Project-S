using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace S.World
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class StartMenuWindLeaves : MonoBehaviour
    {
        [Serializable]
        public struct Flight
        {
            public Vector3 takeoff;
            [FormerlySerializedAs("landing")] public Vector3 exit;
            public float height;
            public float length;
            [Range(0, 1)] public float phase;
            public Color color;
        }

        [SerializeField, Min(1)] float cycleSeconds = 5f;
        [SerializeField] Camera viewCamera;
        [SerializeField] Flight[] flights = Array.Empty<Flight>();
        [SerializeField] Renderer meadow;
        Mesh leaves;
        Vector3[] vertices;
        MaterialPropertyBlock grassProperties;
        float time;
        static readonly int WindSeconds = Shader.PropertyToID("_WindSeconds");
        static readonly int GrassGusts = Shader.PropertyToID("_GrassGusts");
        const int Points = 7;

        void OnEnable()
        {
            int count = flights.Length;
            vertices = new Vector3[count * Points];
            var colors = new Color[vertices.Length];
            var triangles = new int[count * 18];
            int[] leafFaces = { 0,1,2, 1,6,2, 6,3,2, 3,5,2, 5,4,2, 4,0,2 };
            for (int i = 0; i < count; i++)
            {
                for (int j = 0; j < Points; j++)
                    colors[i * Points + j] = Color.Lerp(flights[i].color, new Color(.99f,.75f,.68f), j == 4 || j == 5 ? .42f : .03f);
                for (int j = 0; j < leafFaces.Length; j++)
                    triangles[i * 18 + j] = i * Points + leafFaces[j];
            }
            leaves = new Mesh { name = "Windblown leaves" };
            leaves.MarkDynamic();
            leaves.vertices = vertices;
            leaves.colors = colors;
            leaves.triangles = triangles;
            GetComponent<MeshFilter>().sharedMesh = leaves;
            grassProperties = new MaterialPropertyBlock();
            Sample(0);
        }

        void Update()
        {
            time = Mathf.Repeat(time + Time.unscaledDeltaTime, cycleSeconds);
            Sample(time);
        }

        // The authored exit lies beyond the 16:9 shot. Extend it for wider windows.
        Vector3 OffscreenExit(Vector3 localExit)
        {
            if (!viewCamera) return localExit;
            Vector3 viewport = viewCamera.WorldToViewportPoint(transform.TransformPoint(localExit));
            if (viewport.x >= 1.08f) return localExit;
            viewport.x = 1.08f;
            return transform.InverseTransformPoint(viewCamera.ViewportToWorldPoint(viewport));
        }

        public void Sample(float seconds)
        {
            if (leaves == null) return;
            float cycle = seconds / cycleSeconds;
            for (int i = 0; i < flights.Length; i++)
            {
                Flight f = flights[i];
                float t = Mathf.Repeat(cycle + f.phase, 1);
                float arch = Mathf.Sin(Mathf.PI * t);
                float angle = t * Mathf.PI * 2;
                float drift = t - .038f * Mathf.Sin(angle);
                Vector3 center = Vector3.Lerp(f.takeoff, OffscreenExit(f.exit), drift);
                center.y += f.height * arch * (1f + .14f * Mathf.Sin(angle * 2 + i));
                center.z += .17f * f.height * arch * Mathf.Sin(angle + i);
                float size = f.length * Mathf.SmoothStep(0, 1, t * 13);
                Vector3 axis = Quaternion.AngleAxis(22f + 32f * Mathf.Sin(angle * 2 + i), Vector3.forward) * Vector3.right;
                Vector3 width = Quaternion.AngleAxis(50f * Mathf.Sin(3f * angle + i), axis) * Vector3.Cross(Vector3.forward, axis);
                Vector3 a = axis * size, b = width * size;
                int j = i * Points;
                vertices[j] = center - a * .52f - b * .17f;
                vertices[j+1] = center - a * .13f + b * .13f;
                vertices[j+2] = center + a * .02f + b * .018f - Vector3.forward * size * .025f;
                vertices[j+3] = center + a * .53f + b * .14f;
                vertices[j+4] = center - a * .14f - b * .11f;
                vertices[j+5] = center + a * .18f - b * .066f;
                vertices[j+6] = center + a * .19f + b * .18f;
            }
            leaves.vertices = vertices;
            leaves.RecalculateBounds();
            if (meadow)
            {
                meadow.GetPropertyBlock(grassProperties);
                grassProperties.SetFloat(GrassGusts, 1f);
                grassProperties.SetFloat(WindSeconds, seconds * 8f / cycleSeconds);
                meadow.SetPropertyBlock(grassProperties);
            }
        }

        void OnDisable()
        {
            if (!leaves) return;
            GetComponent<MeshFilter>().sharedMesh = null;
            if (Application.isPlaying) Destroy(leaves);
            else DestroyImmediate(leaves);
        }
    }
}
