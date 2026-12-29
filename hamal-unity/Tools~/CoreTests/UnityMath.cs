// Yalnızca testler için: çekirdek kodun kullandığı UnityEngine matematik türlerinin küçük karşılıkları.
using System;
namespace UnityEngine
{
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => default; public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 up => new Vector3(0, 1, 0);
        public float magnitude => (float)Math.Sqrt(x * x + y * y + z * z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float f) => new Vector3(a.x * f, a.y * f, a.z * f);
        public static Vector3 operator *(float f, Vector3 a) => a * f;
        public static Vector3 operator /(Vector3 a, float f) => a * (1 / f);
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z));
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z; public float sqrMagnitude => Dot(this, this); public Vector3 normalized { get { float l = magnitude; return l > 1e-5f ? this / l : zero; } }
        public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 back => new Vector3(0, 0, -1); public static Vector3 right => new Vector3(1, 0, 0); public static Vector3 down => new Vector3(0, -1, 0); public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) { float s = Dot(n, n); return s < 1e-9f ? v : v - n * (Dot(v, n) / s); }
        public static Vector3 ClampMagnitude(Vector3 v, float m) { float l = v.magnitude; return l > m ? v * (m / l) : v; }
        public override string ToString() => $"({x:F2}, {y:F2}, {z:F2})";
    }
    public struct Vector2 { public float magnitude => (float)Math.Sqrt(x * x + y * y); public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } }
    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static Quaternion AngleAxis(float deg, Vector3 a) { a = a.normalized; float h = deg * Mathf.Deg2Rad / 2, s = Mathf.Sin(h); return new Quaternion(a.x * s, a.y * s, a.z * s, Mathf.Cos(h)); }
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static float Angle(Quaternion a, Quaternion b) => 2 * Mathf.Rad2Deg * Mathf.Acos(Mathf.Min(1, Mathf.Abs(a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w)));
        public static Quaternion RotateTowards(Quaternion a, Quaternion b, float deg) { float d = Angle(a, b); return d < 1e-3f ? b : Slerp(a, b, deg / d); }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            t = Mathf.Clamp01(t); float d = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w; if (d < 0) { b = new Quaternion(-b.x, -b.y, -b.z, -b.w); d = -d; }
            float p = 1 - t, q = t; if (d < .9995f) { float o = Mathf.Acos(d), s = Mathf.Sin(o); p = Mathf.Sin(p * o) / s; q = Mathf.Sin(q * o) / s; }
            var r = new Quaternion(a.x * p + b.x * q, a.y * p + b.y * q, a.z * p + b.z * q, a.w * p + b.w * q); float l = Mathf.Sqrt(r.x * r.x + r.y * r.y + r.z * r.z + r.w * r.w); return new Quaternion(r.x / l, r.y / l, r.z / l, r.w / l);
        }
        public static Quaternion LookRotation(Vector3 f, Vector3 u)
        {
            f = f.normalized; var r = Vector3.Cross(u, f).normalized; if (r.sqrMagnitude < .5f) r = Vector3.Cross(Mathf.Abs(f.y) < .9f ? Vector3.up : Vector3.forward, f).normalized; u = Vector3.Cross(f, r); float t = r.x + u.y + f.z;
            if (t > 0) { float s = Mathf.Sqrt(t + 1) * 2; return new Quaternion((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, s / 4); }
            if (r.x > u.y && r.x > f.z) { float s = Mathf.Sqrt(1 + r.x - u.y - f.z) * 2; return new Quaternion(s / 4, (u.x + r.y) / s, (f.x + r.z) / s, (u.z - f.y) / s); }
            if (u.y > f.z) { float s = Mathf.Sqrt(1 + u.y - r.x - f.z) * 2; return new Quaternion((u.x + r.y) / s, s / 4, (f.y + u.z) / s, (f.x - r.z) / s); }
            { float s = Mathf.Sqrt(1 + f.z - r.x - u.y) * 2; return new Quaternion((f.x + r.z) / s, (f.y + u.z) / s, s / 4, (r.y - u.x) / s); }
        }
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); var t = 2 * Vector3.Cross(u, v); return v + q.w * t + Vector3.Cross(u, t); }
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1);
        public static Color operator +(Color a, Color b) => new Color(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a);
        public static Color operator *(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a * f);
    }
    public static class Mathf
    {
        public static float MoveTowards(float a, float b, float d) => Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360); return d > 180 ? d - 360 : d; }
        public static int FloorToInt(float v) => (int)Math.Floor(v);

        public const float PI = (float)Math.PI; public static float Pow(float a, float b) => (float)Math.Pow(a, b);
        public const float Deg2Rad = (float)(Math.PI / 180), Rad2Deg = (float)(180 / Math.PI);
        public static float Min(float a, float b) => Math.Min(a, b); public static int Min(int a, int b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b); public static int Max(int a, int b) => Math.Max(a, b);
        public static float Abs(float a) => Math.Abs(a); public static float Sqrt(float a) => (float)Math.Sqrt(a); public static float Sign(float a) => a >= 0 ? 1 : -1;
        public static float Sin(float a) => (float)Math.Sin(a); public static float Cos(float a) => (float)Math.Cos(a); public static float Acos(float a) => (float)Math.Acos(a); public static float Atan2(float a, float b) => (float)Math.Atan2(a, b);
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v; public static float Clamp01(float v) => Clamp(v, 0, 1);
        public static float Exp(float a) => (float)Math.Exp(a); public static float Asin(float a) => (float)Math.Asin(a); public static float Repeat(float t, float l) => t - (float)Math.Floor(t / l) * l; public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3 - 2 * t); return a + (b - a) * t; }
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static int RoundToInt(float f) => (int)Math.Round(f);
    }
}
