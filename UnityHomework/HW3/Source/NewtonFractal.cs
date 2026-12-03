using System;
using System.Threading.Tasks;
using UnityEngine;

// CPU - no optimizations: 34-40ms/frame

public class NewtonFractal : MonoBehaviour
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
    private Color32[] _pixels;
    private int _w, _h, _lastW, _lastH;
    private bool _dirty = true;
    private Vector2 _lastUV;
    private bool _lastUVValid;

    private static readonly double[] RootX = { 1.0, -0.5, -0.5 };
    private static readonly double[] RootY = { 0.0, 0.8660254037844386, -0.8660254037844386 };

    private static readonly Color32[] Palette =
    {
        new Color32( 40, 140, 255, 255),   // синий
        new Color32(255, 150,  50, 255),   // оранжевый
        new Color32(230,  60, 170, 255),   // розовый
    };

    void Update()
    {
        // Нужный размер текстуры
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
            _pixels = new Color32[_w * _h];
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
        int w = _w, h = _h, iters = maxIter;
        double sx = _cx, sy = _cy, sc = _scale;
        Color32[] px = _pixels;
        const double tol = 1e-6;
        double logTol = Math.Log(1.0 / tol);

        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                double zr = sx + (x - w * 0.5) * 2 * sc / h;
                double zi = sy + (y - h * 0.5) * 2 * sc / h;

                int root = -1;
                double nu = 0;

                for (int i = 0; i < iters; i++)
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
                        double ex = zr - RootX[r], ey = zi - RootY[r];
                        double d2 = ex * ex + ey * ey;
                        if (d2 < tol * tol)
                        {
                            root = r;
                            double ratio = Math.Log(1.0 / Math.Max(Math.Sqrt(d2), 1e-300)) / logTol;
                            nu = i - Math.Log(Math.Max(ratio, 1.0), 2);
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
                    Color32 b = Palette[root];
                    c = new Color32((byte)(b.r * v), (byte)(b.g * v), (byte)(b.b * v), 255);
                }
                px[y * w + x] = c;
            }
        });

        _tex.SetPixels32(_pixels);
        _tex.Apply(false);
    }

    void OnGUI()
    {
        if (!targetRenderer && _tex)
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _tex, ScaleMode.StretchToFill, false);
    }
}
