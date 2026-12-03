using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

// CPU - Burst + Job System - 18-19ms, jumps to 28-29ms

[BurstCompile(CompileSynchronously = true)]
public struct NewtonJob : IJobParallelFor
{
    [WriteOnly] public NativeArray<Color32> Output;

    public int W, H, Iters;
    public double Cx, Cy, Scale;
    public Color32 Col0, Col1, Col2;

    private const double S3 = 0.8660254037844386;
    private const double Tol = 1e-6;

    public void Execute(int index)
    {
        int x = index % W;
        int y = index / W;

        double zr = Cx + (x - W * 0.5) * 2 * Scale / H;
        double zi = Cy + (y - H * 0.5) * 2 * Scale / H;

        double logTol = Math.Log(1.0 / Tol);
        double ln2 = Math.Log(2.0);

        int root = -1;
        double nu = 0;

        for (int i = 0; i < Iters; i++)
        {
            double z2R = zr * zr - zi * zi;
            double z2I = 2 * zr * zi;
            double z3R = z2R * zr - z2I * zi;
            double z3I = z2R * zi + z2I * zr;

            double nr = 2 * z3R + 1, ni = 2 * z3I;
            double dr = 3 * z2R, di = 3 * z2I;
            double den = dr * dr + di * di;
            if (den < 1e-20) break;

            zr = (nr * dr + ni * di) / den;
            zi = (ni * dr - nr * di) / den;

            for (int r = 0; r < 3; r++)
            {
                double rx = r == 0 ? 1.0 : -0.5;
                double ry = r == 0 ? 0.0 : (r == 1 ? S3 : -S3);
                double ex = zr - rx, ey = zi - ry;
                double d2 = ex * ex + ey * ey;
                if (d2 < Tol * Tol)
                {
                    root = r;
                    double ratio = Math.Log(1.0 / Math.Max(Math.Sqrt(d2), 1e-300)) / logTol;
                    nu = i - Math.Log(Math.Max(ratio, 1.0)) / ln2;
                    break;
                }
            }
            if (root >= 0) break;
        }

        Color32 c;
        if (root < 0)
        {
            c = new Color32(0, 0, 0, 255);
        }
        else
        {
            double v = 1.1 - nu * 0.09;
            v = v < 0.08 ? 0.08 : (v > 1 ? 1 : v);
            v = v * v * (3 - 2 * v) * 0.9 + 0.1 * v;
            Color32 b = root == 0 ? Col0 : (root == 1 ? Col1 : Col2);
            c = new Color32((byte)(b.r * v), (byte)(b.g * v), (byte)(b.b * v), 255);
        }
        Output[index] = c;
    }
}

public class NewtonFractalBurst : MonoBehaviour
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

        var job = new NewtonJob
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

        job.Schedule(_w * _h, 1024).Complete();
        _tex.Apply(false);
    }

    void OnGUI()
    {
        if (!targetRenderer && _tex)
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _tex, ScaleMode.StretchToFill, false);
    }
}