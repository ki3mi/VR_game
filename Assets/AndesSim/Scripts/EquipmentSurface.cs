using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace AndesSim
{
    // Fixed-pixel typography on small physical screens and labels.
    internal sealed class EquipmentSurface
    {
        readonly RectTransform face;
        readonly Font font;

        public EquipmentSurface(Transform parent, string name, Vector3 local, float width,
            int pixels, int height, Font font)
        {
            this.font = font;
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            face = go.GetComponent<RectTransform>();
            face.SetParent(parent, false);
            face.sizeDelta = new Vector2(pixels, height);
            face.localPosition = local;
            face.localScale = Vector3.one * (width / pixels);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
        }

        public Image Rect(string name, float x, float y, float width, float height, Color tint)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var image = go.GetComponent<Image>();
            Position(image.rectTransform, x, y, width, height);
            image.raycastTarget = false;
            image.color = tint;
            return image;
        }

        public Text Type(string name, string value, int x, int y, int width, int height, int size, Color tint)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var label = go.GetComponent<Text>();
            Position(label.rectTransform, x, y, width, height);
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.color = tint;
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        void Position(RectTransform rect, float x, float y, float width, float height)
        {
            rect.SetParent(face, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }

    // Each bank of stationary keys, screws or vents uses a single mesh and renderer.
    internal sealed class EquipmentMesh
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<int> indices = new List<int>();

        public void Box(Vector3 p, Vector3 dimensions)
        {
            Vector3 x = Vector3.right * dimensions.x * .5f;
            Vector3 y = Vector3.up * dimensions.y * .5f;
            Vector3 z = Vector3.forward * dimensions.z * .5f;
            Face(p + z, x, y);
            Face(p - z, -x, y);
            Face(p + x, y, z);
            Face(p - x, y, -z);
            Face(p + y, z, x);
            Face(p - y, -z, x);
        }

        void Face(Vector3 c, Vector3 u, Vector3 v)
        {
            int i = vertices.Count;
            vertices.Add(c - u - v); vertices.Add(c + u - v);
            vertices.Add(c + u + v); vertices.Add(c - u + v);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Renderer Place(Transform parent, Mesh mesh, Material material, string name, Color color)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Tint(renderer, color);
            return renderer;
        }

        public static void Tint(Renderer renderer, Color color)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(properties);
        }
    }
}
