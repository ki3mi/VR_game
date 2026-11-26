using UnityEngine;
using UnityEngine.UI;

namespace AndesSim
{
    // Shared UGUI surfaces for the training deck, terminal, and mobile controls.
    internal static class OperationsUI
    {
        internal static readonly Color Ink = new Color32(8, 18, 26, 255);
        internal static readonly Color Panel = new Color32(15, 30, 42, 255);
        internal static readonly Color Raised = new Color32(31, 58, 70, 255);
        internal static readonly Color Ivory = new Color32(244, 244, 231, 255);
        internal static readonly Color Mint = new Color32(98, 229, 203, 255);
        internal static readonly Color Amber = new Color32(255, 196, 97, 255);
        internal static readonly Color Muted = new Color32(159, 186, 193, 255);
        static Sprite cornerSprite;

        internal static void Round(Image image)
        {
            if (!cornerSprite)
            {
                const int side = 32;
                const float radius = 7f;
                var pixels = new Color32[side * side];
                for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + .5f - side * .5f) - (side * .5f - radius));
                    float dy = Mathf.Max(0f, Mathf.Abs(y + .5f - side * .5f) - (side * .5f - radius));
                    float alpha = Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * side + x] = new Color(1f, 1f, 1f, alpha);
                }
                var texture = new Texture2D(side, side, TextureFormat.RGBA32, false)
                {
                    name = "Andes / esquina UI", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                cornerSprite = Sprite.Create(texture, new Rect(0, 0, side, side), Vector2.one * .5f, 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(9, 9, 9, 9));
                cornerSprite.hideFlags = HideFlags.HideAndDontSave;
            }
            image.sprite = cornerSprite;
            image.type = Image.Type.Sliced;
        }

        internal static void Style(Button button, Color normal, bool bright)
        {
            var face = (Image)button.targetGraphic;
            Round(face);
            face.color = Color.white;
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = normal;
            colors.highlightedColor = Color.Lerp(normal, Color.white, .13f);
            colors.selectedColor = Color.Lerp(normal, bright ? Color.white : Mint, .24f);
            colors.pressedColor = Color.Lerp(normal, bright ? Ink : Mint, .24f);
            colors.disabledColor = new Color32(50, 61, 68, 210);
            colors.fadeDuration = .10f;
            button.colors = colors;
        }
    }

    internal sealed class OperationsButton : Button
    {
        float targetScale = 1;
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            targetScale = state == SelectionState.Pressed ? .965f : 1f;
            if (instant) transform.localScale = Vector3.one * targetScale;
        }

        void LateUpdate()
        {
            float scale = transform.localScale.x;
            if (!Mathf.Approximately(scale, targetScale))
                transform.localScale = Vector3.one * Mathf.MoveTowards(scale, targetScale, .42f * Time.unscaledDeltaTime);
        }
    }

    internal sealed class MenuScrim : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            float[] stops = { 0, .32f, .56f, 1f };
            Color32[] tones = {
                new Color32(6, 16, 24, 255), new Color32(6, 17, 25, 247),
                new Color32(6, 17, 25, 120), new Color32(5, 14, 21, 28)
            };
            for (int i = 0; i < stops.Length; i++)
            {
                float x = Mathf.Lerp(r.xMin, r.xMax, stops[i]);
                mesh.AddVert(new Vector3(x, r.yMin), tones[i], Vector2.zero);
                mesh.AddVert(new Vector3(x, r.yMax), tones[i], Vector2.up);
                if (i == 0) continue;
                int v = i * 2;
                mesh.AddTriangle(v - 2, v - 1, v);
                mesh.AddTriangle(v, v - 1, v + 1);
            }
        }
    }
}
