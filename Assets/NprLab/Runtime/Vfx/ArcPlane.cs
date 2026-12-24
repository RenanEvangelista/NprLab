using UnityEngine;

namespace NprLab
{
    public static class ArcPlane
    {
        /// <summary>
        /// Tilts the plane of an arc around the blade until it is at least this open to the camera (0 edge on, 1 face on).
        /// The blade stays in the plane, so the arc still starts at the real edge. All vectors in the same space; axis and blade are unit vectors.
        /// </summary>
        public static Vector3 Open(Vector3 axis, Vector3 blade, Vector3 toCamera, float opening)
        {
            toCamera = toCamera.normalized;
            var face = toCamera - blade * Vector3.Dot(toCamera, blade);        // the most open axis that keeps the blade
            float most = face.magnitude, now = Vector3.Dot(axis, toCamera);
            if (most < 1e-3f || Mathf.Abs(now) >= opening) return axis;
            face /= most;
            if (now < 0f) face = -face;
            if (most <= opening) return face;
            float turn = Mathf.Acos(opening / most);                           // from the most open axis
            var side = axis - face * Vector3.Dot(axis, face);
            return side.sqrMagnitude < 1e-8f ? axis : face * Mathf.Cos(turn) + side.normalized * Mathf.Sin(turn);
        }
    }
}
