using System;

namespace NprLab
{
    /// <summary>
    /// Share of pixels that jump in brightness once motion is removed. Pure code, no Unity types.
    /// Frames are row-major with row 0 at v = 0. Aux is 4 floats per pixel: motion u, motion v, eye depth, surface flag.
    /// </summary>
    public static class StabilityMeter
    {
        public struct Score { public double poppingShare, meanDifference; public int pixels; }

        public const float PopThreshold = 0.08f;
        const int Border = 2;

        public static Score Compare(float[] prevLum, float[] prevAux, float[] lum, float[] aux, int w, int h, float motionSignY = 1f)
        {
            int n = 0, pop = 0; double sum = 0;
            for (int y = Border; y < h - Border; y++)
            for (int x = Border; x < w - Border; x++)
            {
                int i = y * w + x;
                if (!Interior(aux, w, x, y)) continue;
                float px = x - aux[i * 4] * w, py = y - motionSignY * aux[i * 4 + 1] * h;   // motion = current - previous
                int ix = (int)Math.Floor(px), iy = (int)Math.Floor(py);
                if (ix < Border || iy < Border || ix >= w - Border - 1 || iy >= h - Border - 1) continue;
                int nx = (int)Math.Round(px), ny = (int)Math.Round(py);
                if (!Interior(prevAux, w, nx, ny)) continue;
                float dz = prevAux[(ny * w + nx) * 4 + 2], z = aux[i * 4 + 2];
                if (Math.Abs(dz - z) > 0.03f * z) continue;                                  // newly revealed surface
                float fx = px - ix, fy = py - iy; int j = iy * w + ix;
                float a = prevLum[j] + (prevLum[j + 1] - prevLum[j]) * fx;
                float b = prevLum[j + w] + (prevLum[j + w + 1] - prevLum[j + w]) * fx;
                float d = Math.Abs(a + (b - a) * fy - lum[i]);
                n++; sum += d; if (d > PopThreshold) pop++;
            }
            return new Score { pixels = n, poppingShare = n > 0 ? (double)pop / n : 0, meanDifference = n > 0 ? sum / n : 0 };
        }

        /// <summary>True when the pixel is a surface and no silhouette lies within two pixels.</summary>
        static bool Interior(float[] aux, int w, int x, int y)
        {
            int i = (y * w + x) * 4;
            if (aux[i + 3] < 0.5f) return false;
            float z = aux[i + 2], tol = 0.04f * z;
            return Near(aux, i + 8, z, tol) && Near(aux, i - 8, z, tol) && Near(aux, i + 8 * w, z, tol) && Near(aux, i - 8 * w, z, tol);
        }

        static bool Near(float[] aux, int k, float z, float tol) => aux[k + 3] > 0.5f && Math.Abs(aux[k + 2] - z) <= tol;

        public static bool Identical(float[] a, float[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (Math.Abs(a[i] - b[i]) > 1.5f / 255f) return false;
            return true;
        }
    }
}
