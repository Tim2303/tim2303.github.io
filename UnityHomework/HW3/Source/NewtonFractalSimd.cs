using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

// CPU - Burst + Job System + SIMD (double4: 4 пикселя за раз)
// 16.7ms/frame, jumps to 19-20ms/frame

[BurstCompile(CompileSynchronously = true)]
public struct NewtonSimdJob : IJobParallelFor
{
    [WriteOnly, NativeDisableParallelForRestriction]
    public NativeArray<Color32> Output;

    public int W, H, Iters;
    public double Cx, Cy, Scale;
    public Color32 Col0, Col1, Col2;

    private const double S3 = 0.8660254037844386;
    private const double Tol = 1e-6;

    public void Execute(int index)
    {
        int groupsPerRow = (W + 3) >> 2;
        int y = index / groupsPerRow;
        int x0 = (index - y * groupsPerRow) << 2;

        double4 px = x0 + new double4(0, 1, 2, 3);
        double4 zr = Cx + (px - W * 0.5) * (2 * Scale / H);
        double4 zi = new double4(Cy + (y - H * 0.5) * 2 * Scale / H);

        double logTol = math.log(1.0 / Tol);
        double ln2 = math.log(2.0);

        int4 root = new int4(-1);
        double4 nu = new double4(0.0);
        bool4 active = new bool4(true);

        for (int i = 0; i < Iters; i++)
        {
            if (!math.any(active)) break;

            // z = (2 z^3 + 1) / (3 z^2)
            double4 z2R = zr * zr - zi * zi;
            double4 z2I = 2 * zr * zi;
            double4 z3R = z2R * zr - z2I * zi;
            double4 z3I = z2R * zi + z2I * zr;

            double4 nr = 2 * z3R + 1, ni = 2 * z3I;
            double4 dr = 3 * z2R, di = 3 * z2I;
            double4 den = dr * dr + di * di;

            bool4 upd = active & (den >= 1e-20);
            double4 newZr = (nr * dr + ni * di) / den;
            double4 newZi = (ni * dr - nr * di) / den;
            zr = math.select(zr, newZr, upd);
            zi = math.select(zi, newZi, upd);
            active = upd;

            for (int r = 0; r < 3; r++)
            {
                double rx = r == 0 ? 1.0 : -0.5;
                double ry = r == 0 ? 0.0 : (r == 1 ? S3 : -S3);
                double4 ex = zr - rx, ey = zi - ry;
                double4 d2 = ex * ex + ey * ey;
                bool4 hit = active & (d2 < Tol * Tol);

                if (math.any(hit))
                {
                    double4 ratio = math.log(1.0 / math.max(math.sqrt(d2), 1e-300)) / logTol;
                    double4 nuHit = (double)i - math.log(math.max(ratio, 1.0)) / ln2;
                    nu = math.select(nu, nuHit, hit);
                    root = math.select(root, new int4(r), hit);
                    active = active & !hit;
                }
            }
        }

        for (int k = 0; k < 4; k++)
        {
            int x = x0 + k;
            if (x >= W) break;

            Color32 c;
            int rt = root[k];
            if (rt < 0)
            {
                c = new Color32(0, 0, 0, 255);
            }
            else
            {
                double v = 1.1 - nu[k] * 0.09;
                v = v < 0.08 ? 0.08 : (v > 1 ? 1 : v);
                v = v * v * (3 - 2 * v) * 0.9 + 0.1 * v;
                Color32 b = rt == 0 ? Col0 : (rt == 1 ? Col1 : Col2);
                c = new Color32((byte)(b.r * v), (byte)(b.g * v), (byte)(b.b * v), 255);
            }
            Output[y * W + x] = c;
        }
    }
}

public class NewtonFractalSimd : MonoBehaviour
{
    public Renderer targetRenderer;

    public int textureWidth = 1024;
    public int textureHeight = 1024;
    [Range(1, 8)] public int resolutionDivider = 2;

    public int maxIter = 60;

    private readonly double _cx = 0;
    private readonly double _cy = 0;
    private readonly double _scale = 1.6;

    private Texture2D _tex;
    private int _w, _h, _lastW, _lastH;
    private bool _dirty = true;

    private static readonly Color32 Col0 = new Color32( 40, 140, 255, 255);   // синий
    private static readonly Color32 Col1 = new Color32(255, 150,  50, 255);   // оранжевый
    private static readonly Color32 Col2 = new Color32(230,  60, 170, 255);   // розовый

    void Update()
    {
        int needW, needH;
        if (targetRenderer)
        {
            needW = Mathf.Max(16, textureWidth);
            needH = Mathf.Max(16, textureHeight);
        }
        else
        {
            needW = Mathf.Max(16, Screen.width / resolutionDivider);
            needH = Mathf.Max(16, Screen.height / resolutionDivider);
        }

        if (!_tex || needW != _lastW || needH != _lastH)
        {
            _lastW = _w = needW;
            _lastH = _h = needH;
            if (_tex) Destroy(_tex);
            _tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
            _tex.filterMode = FilterMode.Bilinear;
            _tex.wrapMode = TextureWrapMode.Clamp;
            _dirty = true;
        }

        if (targetRenderer)
            targetRenderer.material.mainTexture = _tex;

        if (_dirty)
        {
            Render();
            // _dirty = false;
        }
    }

    void Render()
    {
        NativeArray<Color32> data = _tex.GetRawTextureData<Color32>();

        var job = new NewtonSimdJob
        {
            Output = data,
            W = _w,
            H = _h,
            Iters = maxIter,
            Cx = _cx,
            Cy = _cy,
            Scale = _scale,
            Col0 = Col0,
            Col1 = Col1,
            Col2 = Col2,
        };

        int groupsPerRow = (_w + 3) / 4;
        job.Schedule(_h * groupsPerRow, 64).Complete();
        _tex.Apply(false);
    }

    void OnGUI()
    {
        if (!targetRenderer && _tex)
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _tex, ScaleMode.StretchToFill, false);
    }
}