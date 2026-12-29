using UnityEngine;
using UnityEngine.UI;

namespace Game031
{
    // Stepped (pixel art) corners in canvas units, independent of the panel aspect ratio.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DialoguePanel : MaskableGraphic
    {
        public float radius;
        [Min(1f)] public float pixelSize = 3f;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float p = Mathf.Max(1f, pixelSize);
            int maxSteps = Mathf.FloorToInt(Mathf.Min(rect.width, rect.height) * 0.5f / p);
            int steps = Mathf.Clamp(Mathf.RoundToInt(radius / p), 0, Mathf.Max(0, maxSteps));

            // Corner rows: thin strips, each cut back to follow a quarter circle.
            for (int row = 0; row < steps; row++)
            {
                float dy = steps - row - 0.5f;
                float inset = (steps - Mathf.Round(Mathf.Sqrt(steps * steps - dy * dy))) * p;
                float left = rect.xMin + inset, right = rect.xMax - inset;
                AddRect(mesh, left, rect.yMin + row * p, right, rect.yMin + (row + 1) * p);
                AddRect(mesh, left, rect.yMax - (row + 1) * p, right, rect.yMax - row * p);
            }
            AddRect(mesh, rect.xMin, rect.yMin + steps * p, rect.xMax, rect.yMax - steps * p);
        }

        private void AddRect(VertexHelper mesh, float xMin, float yMin, float xMax, float yMax)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(xMin, yMin), color, Vector2.zero);
            mesh.AddVert(new Vector3(xMin, yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(xMax, yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(xMax, yMin), color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
