using System;
using UnityEditor;
using UnityEngine;

namespace Game031.Editor
{
    // One colour per logical pixel, leaving the full-size source intact.
    sealed class IslandPixelGrid : AssetPostprocessor
    {
        const int Width = 640, Height = 360;

        public override uint GetVersion() => 2;

        static int Brightness(Color32 c) => 3 * c.r + 6 * c.g + c.b;

        void OnPostprocessTexture(Texture2D texture)
        {
            if (assetPath != "Assets/031/Assets/Island.png") return;
            int w = texture.width, h = texture.height;
            if (w < Width || h < Height) return;
            var source = texture.GetPixels32();
            var pixels = new Color32[Width * Height];
            var samples = new Color32[(w / Width + 1) * (h / Height + 1)];
            var order = System.Collections.Generic.Comparer<Color32>.Create(
                (a, b) => Brightness(a).CompareTo(Brightness(b)));
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                // A median keeps outlines crisp and rejects isolated noise.
                int count = 0;
                for (int j = y * h / Height; j < (y + 1) * h / Height; j++)
                for (int i = x * w / Width; i < (x + 1) * w / Width; i++)
                    samples[count++] = source[j * w + i];
                Array.Sort(samples, 0, count, order);
                pixels[y * Width + x] = samples[count / 2];
            }
            texture.Reinitialize(Width, Height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }
    }
}
