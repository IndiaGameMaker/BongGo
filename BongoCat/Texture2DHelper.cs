using UnityEngine;

namespace BongoCat;

public static class Texture2DHelper
{
	public static Texture2D CropTextureBackground(this Texture2D texture, Color backgroundColor)
	{
		Rect cropRect = GetCropRectangle(texture, backgroundColor);
		return CropTextureInternal(texture, cropRect);
	}

	private static Texture2D CropTextureInternal(Texture2D texture, Rect cropRect)
	{
		Texture2D texture2D = new Texture2D((int)cropRect.width, (int)cropRect.height);
		Color[] pixels = texture.GetPixels((int)cropRect.x, (int)cropRect.y, (int)cropRect.width, (int)cropRect.height);
		texture2D.SetPixels(pixels);
		texture2D.Apply();
		if (!Application.isEditor)
		{
			Object.Destroy(texture);
			return texture2D;
		}
		Object.DestroyImmediate(texture, allowDestroyingAssets: true);
		return texture2D;
	}

	private static Rect GetCropRectangle(Texture2D texture, Color color)
	{
		int minX = texture.width;
		int minY = texture.height;
		int maxX = 0;
		int maxY = 0;
		for (int x = 0; x < texture.width; x++)
		{
			for (int y = 0; y < texture.height; y++)
			{
				Color pixel = texture.GetPixel(x, y);
				if (pixel.a > 0f && pixel != color)
				{
					if (x < minX)
					{
						minX = x;
					}
					if (y < minY)
					{
						minY = y;
					}
					if (x > maxX)
					{
						maxX = x;
					}
					if (y > maxY)
					{
						maxY = y;
					}
				}
			}
		}
		return new Rect(minX, minY, maxX - minX, maxY - minY);
	}
}
