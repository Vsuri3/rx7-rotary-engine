// Runs the build. Usage: rotary <project folder> numbers | parts [names...] | balance | rotor | engine | check | motion | web
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

public static partial class Program
{
    public static string Root;
    public static string CadFile(string name) { return Path.Combine(Root, "cad", name); }
    public static string PartFile(Part p) { return CadFile(p.Name + ".SLDPRT"); }

    static int Main(string[] a)
    {
        Root = Path.GetFullPath(a[0]); List<string> args = new List<string>(a); args.RemoveAt(0); string what = args[0]; args.RemoveAt(0);
        Geo.Solve(); Shop.Define(); Engine.Define();
        if (what == "numbers") { Geo.Print(); return 0; }
        Kit.Connect(); Kit.Sw.CommandInProgress = true;
        try
        {
            if (what == "parts") BuildParts(args);
            if (what == "balance") Balance();
            if (what == "rotor") Engine.BuildRotor();
            if (what == "engine") Engine.BuildEngine();
            if (what == "check") Engine.Check(args);
            if (what == "motion") Engine.Motion();
            if (what == "retime") Engine.Retime();
            if (what == "web") Engine.Web();
        }
        catch (Exception ex) { Kit.Note(ex.ToString()); }
        finally { Kit.Sw.CommandInProgress = false; }
        Console.WriteLine("Problems: " + Kit.Problems.Count); foreach (string s in Kit.Problems) Console.WriteLine("  " + s);
        return Kit.Problems.Count == 0 ? 0 : 1;
    }

    // Closes a document this program made earlier, so it can be saved over. Leaves everything else alone.
    public static void CloseOurs(string path) { IModelDoc2 d = (IModelDoc2)Kit.Sw.GetOpenDocumentByName(path); if (d != null) Kit.Sw.CloseDoc(d.GetTitle()); }

    static void BuildParts(List<string> only)
    {
        int n = 0;
        foreach (Part p in Shop.All)
        {
            n++; if (only.Count > 0 && !only.Exists(delegate(string s) { return p.Name.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0; })) continue;
            Kit.Current = p.Name; int before = Kit.Problems.Count; CloseOurs(PartFile(p));
            System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew(); Kit.NewPart(); IModelDoc2 d = Kit.Doc; Quiet(d, true);
            try
            {
                p.Build(); d.ForceRebuild3(false);
                IPartDoc pd = (IPartDoc)d; string db; pd.SetMaterialPropertyName2("", "SOLIDWORKS Materials", p.Material);
                if (pd.GetMaterialPropertyName2("", out db) != p.Material) Kit.Note("material not applied: " + p.Material);
                d.MaterialPropertyValues = new double[] { p.Color[0], p.Color[1], p.Color[2], 0.9, 1, 0.4, 0.3, 0, 0 };
                d.Extension.get_CustomPropertyManager("").Add3("Description", 30, p.Title, 1);
                int b = Kit.Bodies(); if (b != 1) Kit.Note("has " + b + " solid bodies, expected 1");
                IMassProperty mp = (IMassProperty)d.Extension.CreateMassProperty();
                Console.WriteLine("[{0}/{1}] {2}  {3:0.0} g  {4:0.0} s{5}", n, Shop.All.Count, p.Name, mp.Mass * 1000, clock.Elapsed.TotalSeconds, Kit.Problems.Count == before ? "" : "  <-- CHECK");
                Quiet(d, false); Kit.Look(); Kit.Save(PartFile(p));
                Shot(d, Path.Combine(Root, "images", "parts", p.Name + ".png"), 1400);
            }
            catch (Exception ex) { Kit.Note(ex.Message); }
            Kit.Sw.CloseDoc(d.GetTitle());
        }
    }

    static double[] MassOf(string file, int type)
    {
        int e = 0, w = 0; bool open = Kit.Sw.GetOpenDocumentByName(file) != null; IModelDoc2 d = (IModelDoc2)Kit.Sw.OpenDoc6(file, type, 1, "", ref e, ref w);
        IMassProperty mp = (IMassProperty)d.Extension.CreateMassProperty(); double[] c = (double[])mp.CenterOfMass; double[] r = { mp.Mass, c[0] * 1000, c[1] * 1000, c[2] * 1000 };
        if (!open) Kit.Sw.CloseDoc(d.GetTitle()); return r;
    }
    static double sign = 1;
    static double Coupling(Part p, double z0)
    {
        int e = 0, w = 0; IModelDoc2 d = (IModelDoc2)Kit.Sw.OpenDoc6(PartFile(p), 1, 1, "", ref e, ref w); IMassProperty mp = (IMassProperty)d.Extension.CreateMassProperty();
        double[] c = (double[])mp.CenterOfMass, i = (double[])mp.GetMomentOfInertia(0); double m = mp.Mass, inside = i[5] * 1e6, y = c[1] * 1000, z = c[2] * 1000; Kit.Sw.CloseDoc(d.GetTitle());
        // The shaft goes first: its front lobe is up, so its own term must be positive. That settles which sign convention SolidWorks uses.
        if (p == Shop.Shaft) sign = Math.Sign(inside);
        return m * y * (z + z0) + sign * inside;
    }
    // Two rotors on opposite lobes cancel sideways but still rock the engine end to end. The counterweights must supply the opposite couple.
    static void Balance()
    {
        double[] r = MassOf(CadFile("Rotor_Assembly.SLDASM"), 2);
        double lobe = Math.PI * Shop.LobeR * Shop.LobeR * 59.5 * 7.7e-6;                       // kg, steel lobe
        double z = 65 + r[3], couple = Geo.Ecc * (r[0] * z + lobe * 55.75), ring = 2.0 / 3 * (Math.Pow(75, 3) - Math.Pow(30, 3)) * 7.8e-6;
        Console.WriteLine("Rotor with seals {0:0.000} kg, centre of mass {1:0.000}, {2:0.000}, {3:0.000} mm; lobe {4:0.000} kg", r[0], r[1], r[2], r[3], lobe);
        double t = 15; for (int i = 0; i < 50; i++) t = couple / (ring * (Engine.WeightZ + t / 2));
        Console.WriteLine("Rocking couple {0:0} kg mm2, counterweight thickness needed {1:0.00} mm (built with {2:0.00})", couple, t, Shop.WeightT);
        // Independent check: add up mass x height x distance for the parts as SolidWorks measures them. Balanced means close to zero.
        double left = Coupling(Shop.Shaft, 0) + Coupling(Shop.FrontWeight, Engine.WeightZ) + Coupling(Shop.Flywheel, -Engine.WeightZ) + 2 * Geo.Ecc * r[0] * z;
        Console.WriteLine("Left over after the counterweights: {0:0} of {1:0} kg mm2 ({2:0.0}%)", left, 2 * couple, 100 * Math.Abs(left) / (2 * couple));
    }

    // No redrawing while a part is being sketched.
    static void Quiet(IModelDoc2 d, bool on) { IModelView v = (IModelView)d.ActiveView; if (v != null) v.EnableGraphicsUpdate = !on; d.FeatureManager.EnableFeatureTree = !on; }

    // Saves the view as a PNG on plain white, cropped to the model.
    public static void Shot(IModelDoc2 d, string png, int size)
    {
        if (!d.Extension.InsertScene(Path.Combine(Path.GetDirectoryName(Kit.Sw.GetExecutablePath() + "\\"), @"data\graphics\Scenes\Studio\Plain White.p2s"))) Console.WriteLine("   (scene not applied)"); d.ClearSelection2(true); d.ViewZoomtofit2(); ((IModelView)d.ActiveView).ZoomByFactor(0.62); d.GraphicsRedraw2();
        string bmp = Path.ChangeExtension(png, "bmp"); Directory.CreateDirectory(Path.GetDirectoryName(png)); d.SaveBMP(bmp, size * 3 / 2, size * 3 / 2);
        using (Bitmap b = new Bitmap(bmp)) using (Bitmap c = Crop(b)) c.Save(png, System.Drawing.Imaging.ImageFormat.Png);
        File.Delete(bmp);
    }
    // Trims the empty edges. The model is whatever differs from the background colour at the same height on the left edge.
    static Bitmap Crop(Bitmap b)
    {
        int x0 = b.Width, x1 = 0, y0 = b.Height, y1 = 0;
        for (int y = 0; y < b.Height; y += 4) for (int x = 0; x < b.Width; x += 4)
        { Color c = b.GetPixel(x, y); int lo = Math.Min(c.R, Math.Min(c.G, c.B)), hi = Math.Max(c.R, Math.Max(c.G, c.B)); if (lo < 150 || hi - lo > 40) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); } }
        if (x1 <= x0) return new Bitmap(b);
        x0 = Math.Max(0, x0 - 40); y0 = Math.Max(0, y0 - 40); x1 = Math.Min(b.Width - 1, x1 + 40); y1 = Math.Min(b.Height - 1, y1 + 40);
        return b.Clone(new Rectangle(x0, y0, x1 - x0, y1 - y0), b.PixelFormat);
    }
}