using UnityEngine;

namespace Hauntscope.UI.Common
{
    // A screen grab scaled on the GPU to a share-ready width and encoded as JPEG: photos and holiday postcards alike.
    public static class ScreenJpeg
    {
        public static byte[] Encode(Texture2D screen, int maxWidth, int quality)
        {
            var width = Mathf.Min(maxWidth, screen.width);
            var height = Mathf.RoundToInt(screen.height * (width / (float)screen.width));
            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            var photo = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                Graphics.Blit(screen, target);
                RenderTexture.active = target;
                photo.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                photo.Apply(false);
                return photo.EncodeToJPG(quality);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(photo);
            }
        }
    }
}
