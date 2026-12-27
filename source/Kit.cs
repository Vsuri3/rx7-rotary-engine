// The basic SolidWorks operations every part is made from. Lengths are millimetres.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

// Front = XY plane (normal Z), Top = XZ plane (normal Y), Right = YZ plane (normal X).
public enum Pl { Front, Top, Right }

public static class Kit
{
    public static ISldWorks Sw;
    public static IModelDoc2 Doc;
    static Pl plane;
    static double[] toSketch;
    public static List<string> Problems = new List<string>();
    public static string Current = "";

    public static void Connect()
    {
        Sw = (ISldWorks)Marshal.GetActiveObject("SldWorks.Application");
        Sw.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate, false);
    }
    static double M(double mm) { return mm / 1000.0; }
    public static void Note(string s) { Problems.Add(Current + ": " + s); Console.WriteLine("   !! " + Current + ": " + s); }

    public static void NewPart()
    {
        Doc = (IModelDoc2)Sw.NewDocument(Sw.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplatePart), 0, 0, 0);
        if (Doc == null) throw new Exception("Could not create a new part");
    }
    static IFeature RefPlane(int index)
    {
        int n = 0;
        for (IFeature f = (IFeature)Doc.FirstFeature(); f != null; f = (IFeature)f.GetNextFeature())
            if (f.GetTypeName2() == "RefPlane") { if (n == index) return f; n++; }
        throw new Exception("Reference plane not found");
    }
    static void Begin(Pl p)
    {
        plane = p;
        Doc.ClearSelection2(true);
        RefPlane((int)p).Select2(false, 0);
        Doc.SketchManager.InsertSketch(true);
        Doc.SketchManager.AddToDB = true;
        toSketch = (double[])((ISketch)Doc.SketchManager.ActiveSketch).ModelToSketchTransform.ArrayData;
    }
    // (u,v) are model coordinates in the sketch plane: Front=(x,y), Top=(x,z), Right=(z,y).
    static double[] S(double u, double v)
    {
        double[] m = plane == Pl.Front ? new double[] { M(u), M(v), 0 } : plane == Pl.Top ? new double[] { M(u), 0, M(v) } : new double[] { 0, M(v), M(u) };
        double[] t = toSketch, r = new double[3];
        for (int i = 0; i < 3; i++) r[i] = m[0] * t[i] + m[1] * t[3 + i] + m[2] * t[6 + i] + t[9 + i];
        return r;
    }
    public static void Line(double u1, double v1, double u2, double v2)
    { double[] a = S(u1, v1), b = S(u2, v2); if (Doc.SketchManager.CreateLine(a[0], a[1], 0, b[0], b[1], 0) == null) Note("line failed"); }
    public static void Poly(params double[] p)
    { int n = p.Length / 2; for (int i = 0; i < n; i++) { int j = (i + 1) % n; Line(p[2 * i], p[2 * i + 1], p[2 * j], p[2 * j + 1]); } }
    public static void Rect(double u1, double v1, double u2, double v2) { Poly(u1, v1, u2, v1, u2, v2, u1, v2); }
    // Rectangle with rounded corners.
    public static void Slot(double u1, double v1, double u2, double v2, double r)
    {
        double k = r * (1 - Math.Sqrt(0.5));
        Line(u1 + r, v1, u2 - r, v1); Arc(u2 - r, v1, u2 - k, v1 + k, u2, v1 + r); Line(u2, v1 + r, u2, v2 - r); Arc(u2, v2 - r, u2 - k, v2 - k, u2 - r, v2);
        Line(u2 - r, v2, u1 + r, v2); Arc(u1 + r, v2, u1 + k, v2 - k, u1, v2 - r); Line(u1, v2 - r, u1, v1 + r); Arc(u1, v1 + r, u1 + k, v1 + k, u1 + r, v1);
    }
    public static void Circ(double u, double v, double r)
    { double[] c = S(u, v); if (Doc.SketchManager.CreateCircleByRadius(c[0], c[1], 0, M(r)) == null) Note("circle failed"); }
    // Arc from (u1,v1) to (u2,v2) passing through (um,vm).
    public static void Arc(double u1, double v1, double um, double vm, double u2, double v2)
    { double[] a = S(u1, v1), m = S(um, vm), b = S(u2, v2); if (Doc.SketchManager.Create3PointArc(a[0], a[1], 0, b[0], b[1], 0, m[0], m[1], 0) == null) Note("arc failed"); }
    // Smooth curve through the points. Repeat the first point at the end to close it.
    public static void Spline(double[] p)
    {
        double[] q = new double[p.Length / 2 * 3];
        for (int i = 0; i < p.Length / 2; i++) { double[] s = S(p[2 * i], p[2 * i + 1]); q[3 * i] = s[0]; q[3 * i + 1] = s[1]; q[3 * i + 2] = 0; }
        if (Doc.SketchManager.CreateSpline2(q, true) == null) Note("spline failed");
    }
    public static void Axis(double u1, double v1, double u2, double v2)
    { double[] a = S(u1, v1), b = S(u2, v2); Doc.SketchManager.CreateCenterLine(a[0], a[1], 0, b[0], b[1], 0); }

    static void Finish(IFeature f, string name)
    {
        Doc.SketchManager.AddToDB = false;
        if (f != null) { f.Name = name; return; }
        Note("feature failed: " + name);
        if (Doc.SketchManager.ActiveSketch != null) Doc.SketchManager.InsertSketch(true);
    }
    static void Span(double a, double b, out bool both, out bool neg, out double d1, out double d2, out double off, out int t0)
    {
        both = a < 0 && b > 0; neg = b <= 0;
        d1 = both ? b : b - a; d2 = both ? -a : 0; off = both ? 0 : (neg ? -b : a);
        t0 = (!both && off > 0) ? (int)swStartConditions_e.swStartOffset : 0;
    }
    // Solid added between two heights along the plane's normal.
    public static void Boss(string name, Pl p, double h1, double h2, Action draw)
    {
        double a = Math.Min(h1, h2), b = Math.Max(h1, h2);
        bool both, neg; double d1, d2, off; int t0; Span(a, b, out both, out neg, out d1, out d2, out off, out t0);
        Begin(p); draw();
        Finish((IFeature)Doc.FeatureManager.FeatureExtrusion3(!both, false, neg, 0, 0, M(d1), M(d2), false, false, false, false, 0, 0,
            false, false, false, false, true, false, true, t0, M(off), neg), name);
    }
    // Material removed between two heights. A cut's default direction is the reverse of a boss.
    public static void Cut(string name, Pl p, double h1, double h2, Action draw)
    {
        double a = Math.Min(h1, h2), b = Math.Max(h1, h2);
        bool both, neg; double d1, d2, off; int t0; Span(a, b, out both, out neg, out d1, out d2, out off, out t0);
        Begin(p); draw();
        Finish((IFeature)Doc.FeatureManager.FeatureCut4(!both, false, both ? true : !neg, 0, 0, M(d1), M(d2), false, false, false, false, 0, 0,
            false, false, false, false, false, false, true, false, false, false, t0, M(off), neg, false), name);
    }
    // Spin a closed profile around the centreline drawn with Axis().
    public static void Revolve(string name, Pl p, bool cut, Action draw)
    {
        Begin(p); draw();
        Finish((IFeature)Doc.FeatureManager.FeatureRevolve2(true, true, false, cut, false, false, 0, 0, 2 * Math.PI, 0, false, false, 0, 0, 0, 0, 0, true, false, true), name);
    }
    // Turned part along Z: pairs of (z, radius).
    public static void TurnZ(string name, bool cut, params double[] p)
    { Revolve(name, Pl.Right, cut, delegate { Poly(p); Axis(-400, 0, 400, 0); }); }
    // Turned part along X: pairs of (x, radius).
    public static void TurnX(string name, bool cut, params double[] p)
    { Revolve(name, Pl.Front, cut, delegate { Poly(p); Axis(-400, 0, 400, 0); }); }

    public static int Bodies() { object[] b = (object[])((IPartDoc)Doc).GetBodies2(0, true); return b == null ? 0 : b.Length; }
    public static void Look() { Doc.ShowNamedView2("*Isometric", 7); Doc.ViewZoomtofit2(); }
    public static bool Save(string path)
    {
        int e = 0, w = 0;
        bool ok = Doc.Extension.SaveAs3(path, 0, (int)swSaveAsOptions_e.swSaveAsOptions_Silent, null, null, ref e, ref w);
        if (!ok) Note("save failed, error " + e);
        return ok;
    }
}
