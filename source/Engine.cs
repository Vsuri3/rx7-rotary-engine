// Puts the parts together from the front plate to the back, then checks fit and motion.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

public class Spot { public Part P; public double[] Pos, Rot; public string Group; public int Step; public IComponent2 C; }

public static class Engine
{
    public const double WeightZ = 163;    // where the counterweights start, front and rear
    public static List<Spot> Rotor = new List<Spot>(), Stack = new List<Spot>();
    public static string[] Steps = {
        "Build the rotors", "Front side housing", "First rotor housing", "First rotor", "Eccentric shaft", "Intermediate housing", "Second rotor housing",
        "Second rotor", "Rear side housing", "Tension bolts", "Flywheel and pulley", "Spark plugs" };

    // Rotation about Z by a, after an optional half turn about Y. Rows are where the part's X, Y and Z axes end up.
    static double[] Rot(double a, bool flip) { double c = Math.Cos(a), s = Math.Sin(a), f = flip ? -1 : 1; return new double[] { f * c, f * s, 0, -s, c, 0, 0, 0, f }; }
    static void Put(List<Spot> l, string g, int step, Part p, double x, double y, double z, double a, bool flip)
    { Spot s = new Spot(); s.P = p; s.Pos = new double[] { x, y, z }; s.Rot = Rot(a, flip); s.Group = g; s.Step = step; l.Add(s); p.Qty += l == Rotor ? 2 : 1; }

    public static void Define()
    {
        double t = 120 * Geo.Deg;
        Put(Rotor, "rotor", 1, Shop.RotorBody, 0, 0, 0, 0, false); Put(Rotor, "rotor", 1, Shop.RotorBearing, 0, 0, 0, 0, false); Put(Rotor, "rotor", 1, Shop.RotorGear, 0, 0, 0, 0, false);
        for (int k = 0; k < 3; k++)
        {
            foreach (Part p in new Part[] { Shop.ApexSpring, Shop.Apex, Shop.ApexCorner }) Put(Rotor, "rotor", 1, p, 0, 0, 0, k * t, false);
            foreach (bool far in new bool[] { false, true }) { Put(Rotor, "rotor", 1, Shop.Corner, 0, 0, 0, k * t, far); Put(Rotor, "rotor", 1, Shop.Side, 0, 0, 0, k * t, far); }
        }
        foreach (bool far in new bool[] { false, true }) { Put(Rotor, "rotor", 1, Shop.OilIn, 0, 0, 0, 0, far); Put(Rotor, "rotor", 1, Shop.OilOut, 0, 0, 0, 0, far); }

        double half = Shop.MidT / 2, face = half + Shop.W;                 // 25 and 105
        Action<bool, int> gear = delegate(bool rear, int step)
        {
            double s = rear ? -1 : 1, z = s * face;
            Put(Stack, "block", step, Shop.FixedGear, 0, 0, z, 0, rear); Put(Stack, "block", step, Shop.MainBearing, 0, 0, z, 0, rear);
            for (int k = 0; k < 8; k++) { double a = (22.5 + 45 * k) * Geo.Deg; Put(Stack, "block", step, Shop.GearBolt, 44 * Math.Cos(a), 44 * Math.Sin(a), z + s * (Shop.IronT + 10), 0, rear); }
        };
        Action<double, int> water = delegate(double z, int step) { Put(Stack, "block", step, Shop.WaterIn, 0, 0, z, 0, false); Put(Stack, "block", step, Shop.WaterOut, 0, 0, z, 0, false); };
        Put(Stack, "block", 2, Shop.FrontIron, 0, 0, face, 0, false); gear(false, 2); water(face, 2);
        foreach (double a in Geo.DowelAt) { double[] p = Geo.Wall(a, Geo.Band); Put(Stack, "block", 2, Shop.Dowel, p[0], p[1], 0, 0, false); }
        Put(Stack, "block", 3, Shop.RotorHousing, 0, 0, 65, 0, false);
        Put(Stack, "shaft", 5, Shop.Shaft, 0, 0, 0, 0, false);
        Put(Stack, "block", 6, Shop.MidIron, 0, 0, 0, 0, false); water(half - 2, 6); water(-half, 6);
        Put(Stack, "block", 7, Shop.RotorHousing, 0, 0, -65, 0, false);
        Put(Stack, "block", 9, Shop.RearIron, 0, 0, -face, 0, false); gear(true, 9); water(-face - 2, 9);
        foreach (double a in Geo.BoltAt()) { double[] p = Geo.Wall(a, Geo.Band); Put(Stack, "block", 10, Shop.Bolt, p[0], p[1], -face - Shop.IronT, 0, false); }
        double w = Shop.WeightT;
        Put(Stack, "shaft", 11, Shop.FrontWeight, 0, 0, WeightZ, 0, false); Put(Stack, "shaft", 11, Shop.Pulley, 0, 0, WeightZ + w, 0, false); Put(Stack, "shaft", 11, Shop.FrontNut, 0, 0, WeightZ + w + 22, 0, false);
        Put(Stack, "shaft", 11, Shop.Flywheel, 0, 0, -WeightZ, 0, false); Put(Stack, "shaft", 11, Shop.RearNut, 0, 0, -WeightZ - w - 22.4, 0, false);
        foreach (double z in new double[] { 65, -65 }) foreach (double y in new double[] { 24, -24 }) Put(Stack, "block", 12, Shop.Plug, 97.1, y, z, 0, false);
    }

    // Where a rotor is when the shaft has turned by th (radians). The rotor itself turns by th / 3.
    static double[] RotorAt(bool rear, double th)
    { double c = th + (rear ? Math.PI : 0); double[] r = Rot(c / 3, rear); return Pack(r, new double[] { -Geo.Ecc * Math.Sin(c), Geo.Ecc * Math.Cos(c), rear ? -65 : 65 }); }
    static double[] Pack(double[] rot, double[] pos) { double[] t = new double[16]; for (int i = 0; i < 9; i++) t[i] = rot[i]; for (int i = 0; i < 3; i++) t[9 + i] = pos[i] / 1000; t[12] = 1; return t; }

    // ---------- SolidWorks assemblies ----------
    static void Open(string path, int type) { int e = 0, w = 0; Kit.Sw.DocumentVisible(false, type); Kit.Sw.OpenDoc6(path, type, 1, "", ref e, ref w); Kit.Sw.DocumentVisible(true, type); }
    static IModelDoc2 NewAssembly(List<string> files, List<double[]> at)
    {
        foreach (string f in new HashSet<string>(files)) Open(f, f.EndsWith("ASM") ? 2 : 1);
        IModelDoc2 d = (IModelDoc2)Kit.Sw.NewDocument(Kit.Sw.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplateAssembly), 0, 0, 0);
        double[] t = new double[16 * files.Count]; string[] cs = new string[files.Count];
        for (int i = 0; i < files.Count; i++) { at[i].CopyTo(t, 16 * i); cs[i] = ""; }
        IAssemblyDoc asm = (IAssemblyDoc)d; asm.AddComponents3(files.ToArray(), t, cs);
        int got = asm.GetComponentCount(true); if (got != files.Count) Kit.Note("has " + got + " pieces, expected " + files.Count);
        return d;
    }
    static IComponent2[] Tops(IModelDoc2 d)   // in the order they were added
    { List<IComponent2> l = new List<IComponent2>(); for (IFeature f = (IFeature)d.FirstFeature(); f != null; f = (IFeature)f.GetNextFeature()) if (f.GetTypeName2() == "Reference") l.Add((IComponent2)f.GetSpecificFeature2()); return l.ToArray(); }
    static void Fix(IModelDoc2 d, IEnumerable<IComponent2> cs, bool fix)
    { d.ClearSelection2(true); foreach (IComponent2 c in cs) c.Select4(true, null, false); if (fix) ((IAssemblyDoc)d).FixComponent(); else ((IAssemblyDoc)d).UnfixComponent(); d.ClearSelection2(true); }

    public static void BuildRotor()
    {
        Kit.Current = "Rotor_Assembly"; string file = Program.CadFile("Rotor_Assembly.SLDASM"); Program.CloseOurs(EngineFile); Program.CloseOurs(file);
        List<string> f = new List<string>(); List<double[]> at = new List<double[]>(); foreach (Spot s in Rotor) { f.Add(Program.PartFile(s.P)); at.Add(Pack(s.Rot, s.Pos)); }
        IModelDoc2 d = NewAssembly(f, at); IComponent2[] c = Tops(d); Fix(d, c, true);
        // One picture per layer: bare rotor, bearing and gear, apex seals, corner and side seals, oil seals
        Part[][] layer = { new Part[] { Shop.RotorBody }, new Part[] { Shop.RotorBearing, Shop.RotorGear }, new Part[] { Shop.ApexSpring, Shop.Apex, Shop.ApexCorner }, new Part[] { Shop.Corner, Shop.Side }, new Part[] { Shop.OilIn, Shop.OilOut } };
        Kit.Doc = d; Kit.Look();
        foreach (IComponent2 x in c) x.Visible = 0;
        for (int k = 0; k < layer.Length; k++) { for (int i = 0; i < c.Length; i++) if (Array.IndexOf(layer[k], Rotor[i].P) >= 0) c[i].Visible = 1; Program.Shot(d, Path.Combine(Program.Root, "images", "assembly", "rotor_" + (k + 1) + ".png"), 1400); }
        Console.WriteLine("Rotor clashes: " + Clashes(d, true)); Kit.Save(file); Kit.Sw.CloseDoc(d.GetTitle());
    }

    static string EngineFile { get { return Program.CadFile("00_13B_Rotary_Engine.SLDASM"); } }
    public static void BuildEngine()
    {
        Kit.Current = "engine"; Program.CloseOurs(EngineFile);
        List<string> f = new List<string>(); List<double[]> at = new List<double[]>();
        foreach (Spot s in Stack) { f.Add(Program.PartFile(s.P)); at.Add(Pack(s.Rot, s.Pos)); }
        for (int r = 0; r < 2; r++) { f.Add(Program.CadFile("Rotor_Assembly.SLDASM")); at.Add(RotorAt(r == 1, 0)); }
        IModelDoc2 d = NewAssembly(f, at); IComponent2[] c = Tops(d); if (c.Length != f.Count) { Kit.Note("tree shows " + c.Length); return; }
        for (int i = 0; i < Stack.Count; i++) Stack[i].C = c[i];
        IComponent2 front = c[Stack.Count], rear = c[Stack.Count + 1], shaft = Stack.Find(delegate(Spot s) { return s.P == Shop.Shaft; }).C;
        List<IComponent2> still = new List<IComponent2>(), turning = new List<IComponent2>(); foreach (Spot s in Stack) (s.Group == "block" ? still : turning).Add(s.C);
        Fix(d, c, true);

        // The build, one picture per step
        Kit.Doc = d; d.ShowNamedView2("*Isometric", 7); d.ViewZoomtofit2(); foreach (IComponent2 x in c) x.Visible = 0;
        for (int step = 2; step <= 12; step++)
        {
            foreach (Spot s in Stack) if (s.Step == step) s.C.Visible = 1; if (step == 4) front.Visible = 1; if (step == 8) rear.Visible = 1;
            View(d, -0.62, 0.42, -1); Program.Shot(d, Path.Combine(Program.Root, "images", "assembly", "step_" + step.ToString("00") + ".png"), 1400);
        }
        View(d, 0.75, 0.45, 1); Program.Shot(d, Path.Combine(Program.Root, "images", "engine_front.png"), 1600);

        // Mates: the shaft spins in the main bearings, each rotor spins on its lobe, and a 3:1 gear mate ties rotor to shaft
        List<IComponent2> move = new List<IComponent2>(turning); move.Add(front); move.Add(rear); Fix(d, move, false);
        IComponent2 bearing = Stack.Find(delegate(Spot s) { return s.P == Shop.MainBearing; }).C;
        IEntity journal = Round(shaft, Shop.JournalR, 0, 1);
        Mate(d, "Shaft in main bearing", Round(bearing, Shop.JournalR + 0.03, 0, 0), journal, 1, 1, 1);
        MatePlanes(d, "Shaft end position", Stack.Find(delegate(Spot s) { return s.P == Shop.MidIron; }).C, shaft);
        foreach (IComponent2 x in turning) if (x != shaft) { d.ClearSelection2(true); x.Select4(false, null, false); shaft.Select4(true, null, false); int err; object m = ((IAssemblyDoc)d).AddMate5(16, 2, false, 0, 0, 0, 1, 1, 0, 0, 0, false, false, 0, out err); if (m == null) Kit.Note("lock mate failed " + err); }
        IComponent2[] rs = { front, rear };
        for (int r = 0; r < 2; r++)
        {
            string n = r == 0 ? "Front" : "Rear"; IComponent2 sleeve = null;
            foreach (object o in (object[])rs[r].GetChildren()) if (((IComponent2)o).Name2.Contains("Rotor_Bearing")) sleeve = (IComponent2)o;
            IEntity inside = Round(sleeve, Shop.LobeR + 0.05, 0, 0);
            Mate(d, n + " rotor on its lobe", Round(shaft, Shop.LobeR, r == 0 ? Geo.Ecc : -Geo.Ecc, 0), inside, 1, 1, 1);
            SideMate(d, rs[r], shaft, r == 1);
        }
        Timing(d, true);
        d.ForceRebuild3(false);
        Console.WriteLine("Mate errors: " + MateErrors(d));
        Kit.Look(); Kit.Save(EngineFile);
    }
    // Holds a rotor in its own chamber. SolidWorks may put a distance mate on the wrong side, so check where the rotor ended up and flip if needed.
    static void SideMate(IModelDoc2 d, IComponent2 rotor, IComponent2 shaft, bool rear)
    {
        string name = (rear ? "Rear" : "Front") + " rotor side position"; double want = rear ? -65 : 65;
        foreach (bool flip in new bool[] { true, false })
        {
            IFeature old = (IFeature)((IAssemblyDoc)d).FeatureByName(name); if (old != null) { d.ClearSelection2(true); old.Select2(false, 0); d.Extension.DeleteSelection2(0); }
            Place(rotor, RotorAt(rear, 0)); d.ClearSelection2(true); PlaneOf(rotor, 0).Select2(false, 1); PlaneOf(shaft, 0).Select2(true, 1); int err;
            object m = ((IAssemblyDoc)d).AddMate5(5, 2, flip, 0.065, 0.065, 0.065, 1, 1, 0, 0, 0, false, false, 0, out err); d.ClearSelection2(true); if (m == null) { Kit.Note(name + ": mate failed " + err); return; }
            NameLast(d, name); d.ForceRebuild3(false); if (Math.Abs(SideOf(rotor) - want) < 0.01) return;
        }
        Kit.Note(name + ": rotor sits at " + SideOf(rotor));
    }
    static double SideOf(IComponent2 c) { return ((double[])c.Transform2.ArrayData)[11] * 1000; }
    // Ties each rotor to its fixed gear, 51 teeth to 34, just as in the real engine. SolidWorks measures a gear mate against the moving
    // centre line, so a plain 3:1 mate to the shaft would turn the rotors at 4/3 of its speed instead of 1/3.
    static void Timing(IModelDoc2 d, bool flip)
    {
        ((IAssemblyDoc)d).ResolveAllLightWeightComponents(false); IComponent2[] rotor = new IComponent2[2], bearing = new IComponent2[2];
        foreach (IComponent2 c in Tops(d)) { int k = ((double[])c.Transform2.ArrayData)[8] > 0 ? 0 : 1; if (c.Name2.Contains("Rotor_Assembly")) rotor[k] = c; if (c.Name2.Contains("Main_Bearing")) bearing[k] = c; }
        for (int k = 0; k < 2; k++)
        {
            string name = (k == 0 ? "Front" : "Rear") + " rotor gear timing 51:34"; IFeature old = (IFeature)((IAssemblyDoc)d).FeatureByName((k == 0 ? "Front" : "Rear") + " rotor 1:3 timing") ?? (IFeature)((IAssemblyDoc)d).FeatureByName(name);
            if (old != null) { d.ClearSelection2(true); old.Select2(false, 0); d.Extension.DeleteSelection2(0); }
            IComponent2 sleeve = null; foreach (object o in (object[])rotor[k].GetChildren()) if (((IComponent2)o).Name2.Contains("Rotor_Bearing")) sleeve = (IComponent2)o;
            d.ClearSelection2(true); SelectData sd = (SelectData)((ISelectionMgr)d.SelectionManager).CreateSelectData(); sd.Mark = 1; Round(sleeve, Shop.LobeR + 0.05, 0, 0).Select4(false, sd); Round(bearing[k], Shop.JournalR + 0.03, 0, 0).Select4(true, sd); int err;
            object m = ((IAssemblyDoc)d).AddMate5(10, 2, flip, 0, 0, 0, Geo.RotorTeeth, Geo.FixedTeeth, 0, 0, 0, false, false, 0, out err); d.ClearSelection2(true); if (m == null || err != 1) Kit.Note(name + ": mate failed, error " + err); else NameLast(d, name);
        }
        d.ForceRebuild3(false);
    }
    // Swaps the timing mates in the saved engine, tests them, and saves only if the rotors keep time.
    public static void Retime()
    {
        foreach (bool flip in new bool[] { true, false })
        {
            Program.CloseOurs(EngineFile); int e = 0, w = 0; IModelDoc2 d = (IModelDoc2)Kit.Sw.OpenDoc6(EngineFile, 2, 1, "", ref e, ref w); if (d == null) { Kit.Note("could not open the engine, error " + e + " warning " + w); return; } Console.WriteLine("open: " + e + "/" + w + ", " + Tops(d).Length + " top pieces"); Kit.Doc = d; ((IAssemblyDoc)d).ResolveAllLightWeightComponents(false); IComponent2 shaft = null; foreach (IComponent2 x in Tops(d)) if (x.Name2.Contains("Eccentric_Shaft")) shaft = x;
            foreach (string n in new string[] { "Front rotor 1:3 timing", "Rear rotor 1:3 timing" }) { IFeature g = (IFeature)((IAssemblyDoc)d).FeatureByName(n); if (g != null) { d.ClearSelection2(true); g.Select2(false, 0); d.Extension.DeleteSelection2(0); } }
            foreach (IComponent2 x in Tops(d)) if (x.Name2.Contains("Rotor_Assembly")) SideMate(d, x, shaft, ((double[])x.Transform2.ArrayData)[8] < 0);
            Timing(d, flip); int before = Kit.Problems.Count; Motion();
            if (Kit.Problems.Count == before) { Console.WriteLine("Good with flip = " + flip + ", mate errors " + MateErrors(d)); Kit.Look(); Kit.Save(EngineFile); return; }
            if (flip) Kit.Problems.RemoveRange(before, Kit.Problems.Count - before);
        }
    }
    static int MateErrors(IModelDoc2 d)
    {
        int bad = 0; for (IFeature f = (IFeature)d.FirstFeature(); f != null; f = (IFeature)f.GetNextFeature()) if (f.GetTypeName2() == "MateGroup")
            for (IFeature s = (IFeature)f.GetFirstSubFeature(); s != null; s = (IFeature)s.GetNextSubFeature()) { bool warn; int e = s.GetErrorCode2(out warn); if (e != 0) { bad++; Console.WriteLine("   mate " + s.Name + " code " + e); } }
        return bad;
    }
    static IFeature PlaneOf(IComponent2 c, int which) { int n = 0; for (IFeature f = (IFeature)c.FirstFeature(); f != null; f = (IFeature)f.GetNextFeature()) if (f.GetTypeName2() == "RefPlane") { if (n == which) return f; n++; } throw new Exception("no plane in " + c.Name2); }
    // Cylinder of radius r running along Z whose axis sits at height y in the part.
    static IEntity Round(IComponent2 c, double r, double y, int unused)
    {
        object info; foreach (object b in (object[])c.GetBodies3(0, out info)) foreach (object o in (object[])((IBody2)b).GetFaces())
        { ISurface s = (ISurface)((IFace2)o).GetSurface(); if (!s.IsCylinder()) continue; double[] p = (double[])s.CylinderParams; if (Math.Abs(p[5]) > 0.999 && Math.Abs(p[6] * 1000 - r) < 0.005 && Math.Abs(p[1] * 1000 - y) < 0.01 && Math.Abs(p[0]) < 1e-5) return (IEntity)o; }
        throw new Exception("no " + r + " mm cylinder on " + c.Name2);
    }
    static void NameLast(IModelDoc2 d, string name)
    { IFeature last = null; for (IFeature f = (IFeature)d.FirstFeature(); f != null; f = (IFeature)f.GetNextFeature()) if (f.GetTypeName2() == "MateGroup") for (IFeature s = (IFeature)f.GetFirstSubFeature(); s != null; s = (IFeature)s.GetNextSubFeature()) last = s; if (last != null) last.Name = name; }
    static void Mate(IModelDoc2 d, string name, IEntity a, IEntity b, int type, double num, double den)
    {
        d.ClearSelection2(true); SelectData sd = (SelectData)((ISelectionMgr)d.SelectionManager).CreateSelectData(); sd.Mark = 1; a.Select4(false, sd); b.Select4(true, sd); int err;
        object m = ((IAssemblyDoc)d).AddMate5(type, 2, false, 0, 0, 0, num, den, 0, 0, 0, false, false, 0, out err); d.ClearSelection2(true);
        if (m == null || err != 1) Kit.Note(name + ": mate failed, error " + err); else NameLast(d, name);
    }
    static void MatePlanes(IModelDoc2 d, string name, IComponent2 a, IComponent2 b)
    { d.ClearSelection2(true); PlaneOf(a, 0).Select2(false, 1); PlaneOf(b, 0).Select2(true, 1); int err; object m = ((IAssemblyDoc)d).AddMate5(0, 2, false, 0, 0, 0, 1, 1, 0, 0, 0, false, false, 0, out err); if (m == null || err != 1) Kit.Note(name + ": mate failed, error " + err); else NameLast(d, name); }

    // Looks at the model from direction (x, y, z) with Y up.
    static void View(IModelDoc2 d, double x, double y, double z)
    {
        double l = Math.Sqrt(x * x + y * y + z * z); x /= l; y /= l; z /= l; double h = Math.Sqrt(x * x + z * z), rx = z / h, rz = -x / h, ux = -y * x / h, uy = h, uz = -y * z / h;
        double[] t = { rx, ux, x, 0, uy, y, rz, uz, z, 0, 0, 0, 1, 0, 0, 0 };
        ((IModelView)d.ActiveView).Orientation3 = (MathTransform)((IMathUtility)Kit.Sw.GetMathUtility()).CreateTransform(t); d.ViewZoomtofit2();
    }

    // ---------- checks ----------
    static int Clashes(IModelDoc2 d, bool list)
    {
        IInterferenceDetectionMgr m = ((IAssemblyDoc)d).InterferenceDetectionManager; m.TreatCoincidenceAsInterference = false; m.TreatSubAssembliesAsComponents = false;
        object[] found = m.GetInterferences() as object[]; int n = 0;
        if (found != null) foreach (object o in found)
        {
            IInterference it = (IInterference)o; double v = it.Volume * 1e9; if (v < 0.05) continue; n++; if (!list || n > 12) continue;
            string s = ""; foreach (object c in (object[])it.Components) s += "  " + ((IComponent2)c).Name2; Console.WriteLine("    {0:0.00} mm3 {1}", v, s);
        }
        m.Done(); return n;
    }
    static void Place(IComponent2 c, double[] t) { c.Transform2 = (MathTransform)((IMathUtility)Kit.Sw.GetMathUtility()).CreateTransform(t); }

    // Turns the shaft through one full turn and looks for clashes at every step. Works on a copy without mates; saves no CAD.
    public static void Check(List<string> args)
    {
        Kit.Current = "check"; int step = args.Count > 0 ? int.Parse(args[0]) : 10;
        List<string> f = new List<string>(); List<double[]> at = new List<double[]>(); foreach (Spot s in Stack) { f.Add(Program.PartFile(s.P)); at.Add(Pack(s.Rot, s.Pos)); }
        for (int r = 0; r < 2; r++) { f.Add(Program.CadFile("Rotor_Assembly.SLDASM")); at.Add(RotorAt(r == 1, 0)); }
        IModelDoc2 d = NewAssembly(f, at); IComponent2[] c = Tops(d); Fix(d, c, true); int n = Stack.Count; List<IComponent2> move = new List<IComponent2>();
        for (int i = 0; i < c.Length; i++) if (i >= n || Stack[i].Group == "shaft") move.Add(c[i]); Fix(d, move, false);
        Action<double, double> turn = delegate(double th, double off)
        {
            for (int i = 0; i < n; i++) if (Stack[i].Group == "shaft") Place(c[i], Pack(Rot(th, false), Stack[i].Pos));
            for (int r = 0; r < 2; r++) { double[] t = RotorAt(r == 1, th); if (off != 0) { double[] q = Rot((th + r * Math.PI) / 3 + off, r == 1); for (int k = 0; k < 9; k++) t[k] = q[k]; } Place(c[n + r], t); }
        };
        StringBuilder csv = new StringBuilder("shaft_deg,rotor_deg,front_chamber_A_cc,front_chamber_B_cc,front_chamber_C_cc,clashes\n"); int total = 0;
        for (int a = 0; a < 360; a += step)
        {
            double th = -a * Geo.Deg; turn(th, 0); int k = Clashes(d, true); total += k; csv.Append(a).Append(",").Append((a / 3.0).ToString("0.00", CultureInfo.InvariantCulture));
            for (int j = 0; j < 3; j++) csv.Append(",").Append((Geo.ChamberArea(th / 3 + j * 120 * Geo.Deg) * Geo.Width / 1000 + Geo.TubVolume).ToString("0.0", CultureInfo.InvariantCulture));
            csv.Append(",").Append(k).Append("\n"); Console.WriteLine("shaft {0} deg: {1} clashes", a, k);
        }
        turn(0, 3 * Geo.Deg); int bad = Clashes(d, false); Console.WriteLine("Rotors deliberately mistimed by 3 degrees: " + bad + " clashes (should not be 0)"); if (bad == 0) Kit.Note("the check missed a deliberate fault");
        if (total > 0) Kit.Note(total + " clashes in the sweep");
        File.WriteAllText(Program.CadFile("motion_and_clash_sweep.csv"), csv.ToString()); Kit.Sw.CloseDoc(d.GetTitle());
    }
    // Drives the mated engine by its shaft and checks that each rotor follows at one third of the speed.
    public static void Motion()
    {
        int e = 0, w = 0; IModelDoc2 d = (IModelDoc2)Kit.Sw.OpenDoc6(EngineFile, 2, 1, "", ref e, ref w); IComponent2[] c = Tops(d); IComponent2 shaft = null; List<IComponent2> rotors = new List<IComponent2>();
        foreach (IComponent2 x in c) { if (x.Name2.Contains("Eccentric_Shaft")) shaft = x; if (x.Name2.Contains("Rotor_Assembly")) rotors.Add(x); }
        Func<IComponent2, double> ang = delegate(IComponent2 x) { double[] t = (double[])x.Transform2.ArrayData; return Math.Atan2(-t[3], t[4]) / Geo.Deg; };
        double s0 = ang(shaft), a0 = ang(rotors[0]), b0 = ang(rotors[1]), worst = 0; Func<double, double> wrap = delegate(double v) { while (v > 180) v -= 360; while (v < -180) v += 360; return v; };
        for (int k = 1; k <= 6; k++)
        {
            bool ok = shaft.SetTransformAndSolve3((MathTransform)((IMathUtility)Kit.Sw.GetMathUtility()).CreateTransform(Pack(Rot(s0 * Geo.Deg - k * 20 * Geo.Deg, false), new double[3])), true);
            double ds = wrap(ang(shaft) - s0), da = wrap(ang(rotors[0]) - a0), db = wrap(ang(rotors[1]) - b0); worst = Math.Max(worst, Math.Max(Math.Abs(da - ds / 3), Math.Abs(db - ds / 3))); if (!ok || Math.Abs(ds + k * 20) > 0.05) worst = 99;
            double[] p = (double[])rotors[0].Transform2.ArrayData; Console.WriteLine("Mated engine: shaft {0:0.00} deg, front rotor {1:0.00}, rear rotor {2:0.00}, front rotor centre {3:0.00} mm off the shaft", ds, da, db, 1000 * Math.Sqrt(p[9] * p[9] + p[10] * p[10]));
        }
        shaft.SetTransformAndSolve3((MathTransform)((IMathUtility)Kit.Sw.GetMathUtility()).CreateTransform(Pack(Rot(s0 * Geo.Deg, false), new double[3])), true);
        if (worst > 0.05) { Kit.Note("rotor timing is wrong in the mated assembly"); return; }
        List<double> at = new List<double>(); foreach (IComponent2 x in rotors) at.Add(SideOf(x)); at.Sort(); Console.WriteLine("Rotors sit at " + at[0].ToString("0.00") + " and " + at[1].ToString("0.00") + " mm"); if (Math.Abs(at[0] + 65) > 0.01 || Math.Abs(at[1] - 65) > 0.01) Kit.Note("a rotor is in the wrong chamber");
        int hit = Clashes(d, true); Console.WriteLine("Clashes in the mated engine: " + hit); if (hit > 0) Kit.Note(hit + " clashes in the mated engine");
    }
    // ---------- meshes for the website ----------
    public static void Web()
    {
        StringBuilder o = new StringBuilder("window.ROTARY={\"parts\":["); CultureInfo ci = CultureInfo.InvariantCulture; int tris = 0; bool first = true;
        foreach (Part p in Shop.All)
        {
            int e = 0, w = 0; IModelDoc2 d = (IModelDoc2)Kit.Sw.OpenDoc6(Program.PartFile(p), 1, 1, "", ref e, ref w); float[] t = (float[])((IPartDoc)d).GetTessTriangles(true);
            Dictionary<string, int> seen = new Dictionary<string, int>(); List<short> pos = new List<short>(); List<int> idx = new List<int>();
            for (int i = 0; i + 8 < t.Length; i += 9)
            {
                int[] k = new int[3];
                for (int j = 0; j < 3; j++)
                {
                    short x = (short)Math.Round(t[i + 3 * j] * 1e5), y = (short)Math.Round(t[i + 3 * j + 1] * 1e5), z = (short)Math.Round(t[i + 3 * j + 2] * 1e5); string key = x + "," + y + "," + z;   // 0.01 mm
                    if (!seen.TryGetValue(key, out k[j])) { k[j] = pos.Count / 3; seen[key] = k[j]; pos.Add(x); pos.Add(y); pos.Add(z); }
                }
                if (k[0] != k[1] && k[1] != k[2] && k[0] != k[2]) idx.AddRange(k);
            }
            if (pos.Count / 3 > 65535) Kit.Note(p.Name + " mesh too big");
            byte[] pb = new byte[pos.Count * 2], ib = new byte[idx.Count * 2]; Buffer.BlockCopy(pos.ToArray(), 0, pb, 0, pb.Length); ushort[] us = new ushort[idx.Count]; for (int i = 0; i < us.Length; i++) us[i] = (ushort)idx[i]; Buffer.BlockCopy(us, 0, ib, 0, ib.Length);
            tris += idx.Count / 3; Kit.Sw.CloseDoc(d.GetTitle()); Console.WriteLine("{0}: {1} triangles", p.Name, idx.Count / 3);
            o.Append(first ? "" : ",").Append("{\"id\":\"").Append(p.Name).Append("\",\"title\":\"").Append(p.Title).Append("\",\"about\":\"").Append(p.About).Append("\",\"mat\":\"").Append(p.Material).Append("\",\"qty\":").Append(p.Qty)
                .AppendFormat(ci, ",\"rgb\":[{0},{1},{2}]", p.Color[0], p.Color[1], p.Color[2]).Append(",\"pos\":\"").Append(Convert.ToBase64String(pb)).Append("\",\"idx\":\"").Append(Convert.ToBase64String(ib)).Append("\"}"); first = false;
        }
        o.Append("],\"rotor\":["); Spots(o, Rotor); o.Append("],\"stack\":["); Spots(o, Stack); o.Append("],\"steps\":[\"").Append(string.Join("\",\"", Steps)).Append("\"],\"flank\":["); for (int i = 0; i <= 60; i++) o.Append(i == 0 ? "" : ",").Append(Geo.Flank(2 * i * Geo.Deg, 0).ToString("0.###", ci)); o.AppendFormat(ci, "],\"recess\":{0:0.##}}};", Geo.TubVolume);
        Directory.CreateDirectory(Path.Combine(Program.Root, "web")); File.WriteAllText(Path.Combine(Program.Root, "web", "rotary-model.js"), o.ToString()); Console.WriteLine(tris + " triangles, " + o.Length / 1024 + " KB");
    }
    static void Spots(StringBuilder o, List<Spot> l)
    {
        for (int i = 0; i < l.Count; i++)
        {
            Spot s = l[i]; List<string> n = new List<string>(); foreach (double v in s.Pos) n.Add(v.ToString("0.###", CultureInfo.InvariantCulture)); foreach (double v in s.Rot) n.Add(v.ToString("0.#####", CultureInfo.InvariantCulture));
            o.Append(i == 0 ? "" : ",").Append("[").Append(Shop.All.IndexOf(s.P)).Append(",\"").Append(s.Group).Append("\",").Append(s.Step).Append(",").Append(string.Join(",", n.ToArray())).Append("]");
        }
    }
}
