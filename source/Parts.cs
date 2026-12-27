// Every part of the engine, each built from scratch and saved as its own SolidWorks file.
using System;
using System.Collections.Generic;

public class Part
{
    public string Name, Title, Material, About; public double[] Color; public Action Build; public int Qty;
}

public static class Shop
{
    public static List<Part> All = new List<Part>();
    static double[] Iron = { 0.27, 0.29, 0.32 }, Alloy = { 0.80, 0.82, 0.84 }, Steel = { 0.70, 0.73, 0.76 }, Rotor = { 0.50, 0.53, 0.56 }, Bronze = { 0.78, 0.58, 0.30 },
        Red = { 0.78, 0.10, 0.12 }, Gold = { 0.93, 0.72, 0.16 }, Orange = { 0.92, 0.42, 0.12 }, Blue = { 0.13, 0.42, 0.68 }, Teal = { 0.12, 0.54, 0.55 }, Dark = { 0.13, 0.14, 0.16 }, White = { 0.93, 0.93, 0.90 };
    const string CastIron = "Gray Cast Iron", Al = "6061 Alloy", St = "Alloy Steel", Mild = "Plain Carbon Steel", Bz = "Tin Bearing Bronze", Rub = "Silicon Rubber";

    public static Part FrontIron, RotorHousing, MidIron, RearIron, Shaft, RotorBody, RotorGear, RotorBearing, FixedGear, MainBearing, Apex, ApexCorner, ApexSpring, Corner, Side,
        OilIn, OilOut, WaterIn, WaterOut, Dowel, Bolt, GearBolt, Plug, FrontWeight, Pulley, Flywheel, FrontNut, RearNut;

    // Main sizes that more than one part shares
    public const double IronT = 40, MidT = 50, W = Geo.Width;          // side housings, intermediate housing, rotor housing
    public const double JournalR = 21.5, LobeR = 37, Side0 = 0.15;     // shaft; clearance each side of the rotor
    public const double RW = W / 2 - Side0, SealZ = W / 2 - 0.05;      // rotor half width; seals reach almost to the plates
    public const double CornerY = 94.5, SlotFloor = 94, SealFoot = 96.5;
    public const double WeightT = 23.5;                                // counterweight thickness, from the balance calculation in Program.cs

    static Part Def(string name, string title, string mat, double[] col, string about, Action build)
    { Part p = new Part(); p.Name = All.Count.ToString("00").Replace("00", "01"); All.Add(p); p.Name = All.Count.ToString("00") + "_" + name; p.Title = title; p.Material = mat; p.Color = col; p.About = about; p.Build = build; return p; }

    // ---------- drawing helpers ----------
    static double[] WallLine(double from, double to, double d, int n)
    { double[] o = new double[2 * (n + 1)]; for (int i = 0; i <= n; i++) { double[] p = Geo.Wall(from + (to - from) * i / n, d); o[2 * i] = p[0]; o[2 * i + 1] = p[1]; } return o; }
    static void WallLoop(double d) { double[] p = WallLine(0, 2 * Math.PI, d, 90); p[p.Length - 2] = p[0]; p[p.Length - 1] = p[1]; Kit.Spline(p); }
    static void Join(double[] a, double[] b)   // closes two open curves that run the same way
    { int n = a.Length, m = b.Length; Kit.Spline(a); Kit.Spline(b); Kit.Line(a[0], a[1], b[0], b[1]); Kit.Line(a[n - 2], a[n - 1], b[m - 2], b[m - 1]); }
    static void Hex(double x, double y, double flats)
    { double[] h = new double[12]; for (int k = 0; k < 6; k++) { h[2 * k] = x + flats / Math.Sqrt(3) * Math.Cos(k * Math.PI / 3); h[2 * k + 1] = y + flats / Math.Sqrt(3) * Math.Sin(k * Math.PI / 3); } Kit.Poly(h); }
    static void Ring(double cx, double cy, double r, double hole, int n, double start) { for (int k = 0; k < n; k++) Kit.Circ(cx + r * Math.Cos(start + 2 * Math.PI * k / n), cy + r * Math.Sin(start + 2 * Math.PI * k / n), hole); }
    static void BoltHoles(double r) { foreach (double a in Geo.BoltAt()) { double[] p = Geo.Wall(a, Geo.Band); Kit.Circ(p[0], p[1], r); } }
    static void DowelHoles(double r) { foreach (double a in Geo.DowelAt) { double[] p = Geo.Wall(a, Geo.Band); Kit.Circ(p[0], p[1], r); } }
    static void PassageShapes(bool intakeSide) { foreach (double[] s in Geo.Passages(intakeSide)) Join(WallLine(s[0], s[1], 9, 5), WallLine(s[0], s[1], 25, 5)); }

    // Intake port: opens into the side of the chamber, then runs out to the port side of the engine. s = +1 or -1 is the way into the metal, f = the face.
    static void IntakePort(string tag, double f, double s)
    {
        double a = 42 * Geo.Deg, b = 74 * Geo.Deg; double[] o = WallLine(a, b, -3.5, 8), i = new double[18];
        for (int k = 0; k <= 8; k++) { double x = o[2 * k], y = o[2 * k + 1], l = Math.Sqrt(x * x + y * y); i[2 * k] = x * 79 / l; i[2 * k + 1] = y * 79 / l; }
        Kit.Cut("Intake port " + tag, Pl.Front, f, f + s * 20, delegate { Join(o, i); });
        Kit.Cut("Intake runner " + tag, Pl.Right, -200, -76, delegate { Kit.Slot(Math.Min(f + s * 5, f + s * 20), 32, Math.Max(f + s * 5, f + s * 20), 60, 5); });
    }
    static void CoolantFace(string tag, double f, double s)
    {
        Kit.Cut("Coolant pockets " + tag, Pl.Front, f, f + s * 13, delegate { PassageShapes(false); });
        Kit.Cut("Inner coolant seal groove " + tag, Pl.Front, f, f + s * 2, delegate { WallLoop(3.5); WallLoop(6); });
        Kit.Cut("Outer coolant seal groove " + tag, Pl.Front, f, f + s * 2, delegate { WallLoop(27.5); WallLoop(30); });
    }
    // Front and rear side housings. z = 0 is the face the rotor runs against, s = the way out of the engine.
    static void EndIron(double s, bool threaded)
    {
        Kit.Boss("Plate", Pl.Front, 0, s * IronT, delegate { WallLoop(Geo.OuterEdge); Kit.Circ(0, 0, 36.05); });
        Kit.Boss("Intake flange", Pl.Right, -136, -100, delegate { Kit.Slot(Math.Min(s * 1, s * 27), 22, Math.Max(s * 1, s * 27), 72, 4); });
        IntakePort("", 0, s); CoolantFace("", 0, s);
        Kit.Cut("Pockets between the ribs", Pl.Front, s * (IronT - 12), s * IronT, delegate
        {
            for (int k = 0; k < 10; k++)
            {
                double a = (k * 36 + 4) * Geo.Deg, b = (k * 36 + 32) * Geo.Deg; double[] o = WallLine(a, b, 2, 8), i = new double[18];
                for (int j = 0; j <= 8; j++) { double x = o[2 * j], y = o[2 * j + 1], l = Math.Sqrt(x * x + y * y); i[2 * j] = x * 62 / l; i[2 * j + 1] = y * 62 / l; }
                Join(o, i);
            }
        });
        if (threaded) Kit.Cut("Tension bolt threads", Pl.Front, 0, s * 30, delegate { BoltHoles(5); }); else Kit.Cut("Tension bolt holes", Pl.Front, 0, s * IronT, delegate { BoltHoles(5.5); });
        Kit.Cut("Dowel holes", Pl.Front, 0, s * 22, delegate { DowelHoles(6.02); });
        Kit.Cut("Gear bolt threads", Pl.Front, s * 24, s * IronT, delegate { Ring(0, 0, 44, 3, 8, 22.5 * Geo.Deg); });
        Kit.Cut("Manifold stud holes", Pl.Right, -140, -122, delegate { Kit.Circ(s * 14, 66.5, 3); Kit.Circ(s * 14, 26.5, 3); });
    }

    public static void Define()
    {
        FrontIron = Def("Front_Side_Housing", "Front side housing", CastIron, Iron, "Cast iron plate that closes the front of the first chamber. The rotor slides against its flat face, and the intake port opens through it.", delegate { EndIron(1, true); });

        RotorHousing = Def("Rotor_Housing", "Rotor housing", Al, Alloy, "The figure-eight-like chamber the rotor turns in. The curve is an epitrochoid, so all three rotor tips touch it all the time. Coolant runs through the slots around it.", delegate
        {
            Kit.Boss("Body", Pl.Front, -W / 2, W / 2, delegate { WallLoop(Geo.OuterEdge); WallLoop(Geo.Tip + Geo.WallGap); });
            Kit.Boss("Exhaust flange", Pl.Right, -138, -104, delegate { Kit.Slot(-34, -74, 34, -18, 6); });
            Kit.Cut("Exhaust port", Pl.Right, -200, -60, delegate { Kit.Slot(-22, -61, 22, -29, 9); });
            Kit.Cut("Exhaust stud holes", Pl.Right, -140, -120, delegate { foreach (double z in new double[] { -28, 28 }) foreach (double y in new double[] { -67, -24 }) Kit.Circ(z, y, 3.4); });
            Kit.Cut("Coolant passages", Pl.Front, -W / 2, W / 2, delegate { PassageShapes(true); });
            Kit.Cut("Tension bolt holes", Pl.Front, -W / 2, W / 2, delegate { BoltHoles(5.5); });
            Kit.Cut("Dowel holes", Pl.Front, -W / 2, W / 2, delegate { DowelHoles(6.02); });
            Kit.Cut("Leading plug hole", Pl.Right, 80, 97, delegate { Kit.Circ(0, -24, 5); });
            Kit.Cut("Trailing plug hole", Pl.Right, 80, 97, delegate { Kit.Circ(0, 24, 2); });
            Kit.Cut("Spark plug threads", Pl.Right, 96.5, 117, delegate { Kit.Circ(0, 24, 7.05); Kit.Circ(0, -24, 7.05); });
            Kit.Cut("Spark plug pockets", Pl.Right, 116, 150, delegate { Kit.Circ(0, 24, 13.5); Kit.Circ(0, -24, 13.5); });
        });

        MidIron = Def("Intermediate_Housing", "Intermediate housing", CastIron, Iron, "The wall between the two chambers. Its centre hole is only just big enough for the shaft's round lobe to pass through, because it has to slide over it during assembly.", delegate
        {
            Kit.Boss("Plate", Pl.Front, -MidT / 2, MidT / 2, delegate { WallLoop(Geo.OuterEdge); Kit.Circ(0, 0, 37.5); });
            Kit.Boss("Intake flange", Pl.Right, -136, -100, delegate { Kit.Slot(-24, 22, 24, 72, 4); });
            IntakePort("front", MidT / 2, -1); IntakePort("rear", -MidT / 2, 1); CoolantFace("front", MidT / 2, -1); CoolantFace("rear", -MidT / 2, 1);
            Kit.Cut("Tension bolt holes", Pl.Front, -MidT / 2, MidT / 2, delegate { BoltHoles(5.5); });
            Kit.Cut("Dowel holes", Pl.Front, -MidT / 2, MidT / 2, delegate { DowelHoles(6.02); });
            Kit.Cut("Manifold stud holes", Pl.Right, -140, -122, delegate { Kit.Circ(0, 66.5, 3); Kit.Circ(0, 26.5, 3); });
        });

        RearIron = Def("Rear_Side_Housing", "Rear side housing", CastIron, Iron, "Closes the back of the second chamber. The long tension bolts go in from this side.", delegate { EndIron(-1, false); });

        Shaft = Def("Eccentric_Shaft", "Eccentric shaft", St, Steel, "The rotary's crankshaft. Its two round lobes sit 15 mm off centre, on opposite sides, so a push on a rotor turns the shaft.", delegate
        {
            Kit.Boss("Middle", Pl.Front, -30, 30, delegate { Kit.Circ(0, 0, 22); });
            Kit.Boss("Front lobe", Pl.Front, 26, 85.5, delegate { Kit.Circ(0, Geo.Ecc, LobeR); });
            Kit.Boss("Rear lobe", Pl.Front, -85.5, -26, delegate { Kit.Circ(0, -Geo.Ecc, LobeR); });
            Kit.Boss("Front main journal", Pl.Front, 80, 161, delegate { Kit.Circ(0, 0, JournalR); });
            Kit.Boss("Rear main journal", Pl.Front, -161, -80, delegate { Kit.Circ(0, 0, JournalR); });
            Kit.TurnZ("Front nose", false, 160, 0, 160, 18, 224, 18, 226, 16, 226, 0);
            Kit.TurnZ("Rear nose", false, -160, 0, -160, 18, -226, 18, -228, 16, -228, 0);
            Kit.Cut("Oil gallery", Pl.Front, -240, 200, delegate { Kit.Circ(0, 0, 4); });
            Kit.Cut("Front lobe oil hole", Pl.Top, 0, 60, delegate { Kit.Circ(0, 56, 2.5); });
            Kit.Cut("Rear lobe oil hole", Pl.Top, -60, 0, delegate { Kit.Circ(0, -56, 2.5); });
        });

        RotorBody = Def("Rotor", "Rotor", CastIron, Rotor, "Does the job of three pistons at once. Each of its three curved faces makes its own chamber, and the scooped recess sets the 9.0:1 compression ratio.", delegate
        {
            double t = 120 * Geo.Deg;
            Kit.Boss("Three-sided body", Pl.Front, -RW, RW, delegate
            {
                double[][] f = new double[3][]; for (int k = 0; k < 3; k++) f[k] = Geo.FlankLine(0, t, 30, 0, k * t);
                for (int k = 0; k < 3; k++) { int n = f[k].Length; f[k][n - 2] = f[(k + 1) % 3][0]; f[k][n - 1] = f[(k + 1) % 3][1]; }
                for (int k = 0; k < 3; k++) Kit.Spline(f[k]);
                Kit.Circ(0, 0, 39.5);
            });
            Kit.Cut("Seat for the internal gear", Pl.Front, 22, 45, delegate { Kit.Circ(0, 0, 50); });
            Kit.Cut("Combustion recesses", Pl.Front, -Geo.TubWidth / 2, Geo.TubWidth / 2, delegate
            {
                double h = Geo.TubFloor, x = Geo.TubHalf, u = 18, top = h + u * 1.1;
                for (int k = 0; k < 3; k++)
                {
                    double a = (60 + 120 * k) * Geo.Deg; List<double> q = new List<double>();
                    foreach (double[] c in new double[][] { new double[] { -x, h }, new double[] { x, h }, new double[] { x + u, top }, new double[] { -x - u, top } }) q.AddRange(Geo.Turn(c, a));
                    Kit.Poly(q.ToArray());
                }
            });
            Kit.Cut("Cooling cavities", Pl.Front, -29, 18, delegate
            {
                for (int k = 0; k < 3; k++) foreach (double s in new double[] { 3, 63 })
                {
                    double a = s * Geo.Deg, b = (s + 54) * Geo.Deg; double[] o = Geo.FlankLine(a, b, 8, 14.5, k * t), i = new double[18];
                    for (int j = 0; j <= 8; j++) { double x = o[2 * j], y = o[2 * j + 1], l = Math.Sqrt(x * x + y * y); i[2 * j] = x * 44 / l; i[2 * j + 1] = y * 44 / l; }
                    Join(o, i);
                }
            });
            Kit.Cut("Oil windows into the cavities", Pl.Front, -45, -28, delegate { for (int k = 0; k < 3; k++) foreach (double s in new double[] { 18, 42, 78, 102 }) { double[] p = Geo.Polar(47, s * Geo.Deg + k * t); Kit.Circ(p[0], p[1], 3.2); } });
            Kit.Cut("Apex seal slots", Pl.Front, -45, 45, delegate { for (int k = 0; k < 3; k++) { List<double> q = new List<double>(); foreach (double[] c in new double[][] { new double[] { -1.03, SlotFloor }, new double[] { 1.03, SlotFloor }, new double[] { 1.03, 110 }, new double[] { -1.03, 110 } }) q.AddRange(Geo.Turn(c, k * t)); Kit.Poly(q.ToArray()); } });
            foreach (int s in new int[] { 1, -1 })
            {
                string tag = s > 0 ? " (gear side)" : " (far side)";
                Kit.Cut("Side seal grooves" + tag, Pl.Front, s * 36.5, s * 45, delegate { double e = 2.2 * Geo.Deg; for (int k = 0; k < 3; k++) Join(Geo.FlankLine(e, t - e, 20, 4.47, k * t), Geo.FlankLine(e, t - e, 20, 5.53, k * t)); });
                Kit.Cut("Corner seal bores" + tag, Pl.Front, s * 32, s * 45, delegate { for (int k = 0; k < 3; k++) { double[] p = Geo.Polar(CornerY, k * t); Kit.Circ(p[0], p[1], 5.5); } });
                Kit.Cut("Inner oil seal groove" + tag, Pl.Front, s * 34.5, s * 45, delegate { Kit.Circ(0, 0, 52.9); Kit.Circ(0, 0, 55.6); });
                Kit.Cut("Outer oil seal groove" + tag, Pl.Front, s * 34.5, s * 45, delegate { Kit.Circ(0, 0, 58.9); Kit.Circ(0, 0, 61.6); });
            }
        });

        RotorGear = Def("Rotor_Internal_Gear", "Rotor gear", St, Gold, "Ring gear with 51 teeth on the inside, fixed in the rotor. It rolls around the 34-tooth fixed gear and keeps the rotor pointing the right way.", delegate
        { Kit.Boss("Gear ring", Pl.Front, 22, 39.5, delegate { Kit.Circ(0, 0, 50); Kit.Poly(Geo.Teeth(Geo.RotorTeeth, 1.5 * Geo.Ecc * 2 - Geo.Module, 3 * Geo.Ecc + 1.2 * Geo.Module, 0.06, Math.PI)); }); });

        RotorBearing = Def("Rotor_Bearing", "Rotor bearing", Bz, Bronze, "Plain bearing pressed into the rotor. It runs on the shaft's lobe with a thin film of oil.", delegate { Kit.Boss("Sleeve", Pl.Front, -39, 20, delegate { Kit.Circ(0, 0, 39.5); Kit.Circ(0, 0, LobeR + 0.05); }); });

        FixedGear = Def("Stationary_Gear", "Stationary gear", St, Gold, "34 teeth, bolted to the side housing, and it never turns. The rotor's gear rolls around it. It also holds the shaft's main bearing.", delegate
        {
            Kit.Boss("Fixed teeth", Pl.Front, -17, -1, delegate { Kit.Poly(Geo.Teeth(Geo.FixedTeeth, 2 * Geo.Ecc - 1.2 * Geo.Module, 2 * Geo.Ecc + Geo.Module, -0.06, 0)); });
            Kit.Boss("Neck", Pl.Front, -1, 0.5, delegate { Kit.Circ(0, 0, 2 * Geo.Ecc - 1.2 * Geo.Module); });
            Kit.Boss("Body", Pl.Front, 0.5, IronT, delegate { Kit.Circ(0, 0, 36); });
            Kit.Boss("Flange", Pl.Front, IronT, IronT + 10, delegate { Kit.Circ(0, 0, 52); Ring(0, 0, 44, 3.3, 8, 22.5 * Geo.Deg); });
            Kit.Cut("Bearing bore", Pl.Front, -30, 60, delegate { Kit.Circ(0, 0, 24.5); });
        });

        MainBearing = Def("Main_Bearing", "Main bearing", Bz, Bronze, "Sleeve inside the stationary gear that carries the shaft.", delegate { Kit.Boss("Sleeve", Pl.Front, -16, 48, delegate { Kit.Circ(0, 0, 24.5); Kit.Circ(0, 0, JournalR + 0.03); }); });

        Apex = Def("Apex_Seal", "Apex seal", CastIron, Red, "The famous one. A 2 mm wide strip at each rotor tip that slides along the housing wall and keeps the three chambers apart, like a piston ring.", delegate
        {
            ApexBar();
            Kit.Cut("Slope for the corner piece", Pl.Right, -5, 5, delegate { Kit.Poly(30, 106.5, 45, 106.5, 45, 95.5, 41, 95.5); });
        });
        ApexCorner = Def("Apex_Seal_Corner_Piece", "Apex seal corner piece", CastIron, Red, "Small wedge at one end of the apex seal. Gas pressure pushes it outward along the slope and closes the gap at the side housing.", delegate
        {
            ApexBar();
            Kit.Cut("Slope against the main seal", Pl.Right, -5, 5, delegate { Kit.Poly(-45, 107, 29.6, 107, 41.6, 95, -45, 95); });
        });
        ApexSpring = Def("Apex_Seal_Spring", "Apex seal spring", St, Blue, "Bowed leaf spring under the apex seal. It holds the seal against the wall before gas pressure takes over.", delegate
        {
            Kit.Boss("Leaf", Pl.Right, -0.9, 0.9, delegate { Kit.Arc(-30, 95.95, 0, 94.05, 30, 95.95); Kit.Arc(-30, 96.45, 0, 94.55, 30, 96.45); Kit.Line(-30, 95.95, -30, 96.45); Kit.Line(30, 95.95, 30, 96.45); });
        });
        Corner = Def("Corner_Seal", "Corner seal", CastIron, Gold, "Round plug where the apex seal meets the two side seals. It ties them together so gas can't slip through the corner.", delegate
        {
            Kit.Boss("Plug", Pl.Front, 32.3, SealZ, delegate { Kit.Circ(0, CornerY, 5.45); });
            Kit.Cut("Slot for the apex seal", Pl.Front, 30, 45, delegate { Kit.Rect(-1.03, SlotFloor, 1.03, 110); });
        });
        Side = Def("Side_Seal", "Side seal", CastIron, Orange, "Thin curved strip that seals the edge of the rotor against the flat side housing.", delegate
        {
            double e = Geo.LeavesCorner(5, CornerY, 5.95), t = 120 * Geo.Deg;
            Kit.Boss("Strip", Pl.Front, 36.6, SealZ, delegate { Join(Geo.FlankLine(e, t - e, 20, 4.5, 0), Geo.FlankLine(e, t - e, 20, 5.5, 0)); });
        });
        OilIn = Def("Oil_Seal_Inner", "Inner oil seal", CastIron, Teal, "Ring with a sharp lip that scrapes the lubricating oil back toward the middle.", delegate { Kit.TurnZ("Lipped ring", false, 34.6, 53, 34.6, 55.5, 37.5, 55.5, SealZ, 54.4, SealZ, 53.8, 37.5, 53); });
        OilOut = Def("Oil_Seal_Outer", "Outer oil seal", CastIron, Teal, "Second oil scraper, further out. Together they keep the bearing oil out of the chambers.", delegate { Kit.TurnZ("Lipped ring", false, 34.6, 59, 34.6, 61.5, 37.5, 61.5, SealZ, 60.4, SealZ, 59.8, 37.5, 59); });

        WaterIn = Def("Coolant_Seal_Inner", "Inner coolant seal", Rub, Blue, "Rubber ring between the chamber and the coolant. When this one fails, coolant leaks into the chamber.", delegate { Kit.Boss("Ring", Pl.Front, 0, 2, delegate { WallLoop(3.55); WallLoop(5.95); }); });
        WaterOut = Def("Coolant_Seal_Outer", "Outer coolant seal", Rub, Blue, "Rubber ring that keeps the coolant from leaking out of the engine.", delegate { Kit.Boss("Ring", Pl.Front, 0, 2, delegate { WallLoop(27.55); WallLoop(29.95); }); });

        Dowel = Def("Dowel_Pin", "Dowel pin", St, Steel, "Lines up all five housings exactly before the bolts are tightened.", delegate { Kit.TurnZ("Pin", false, -125, 0, -125, 5, -124, 6, 124, 6, 125, 5, 125, 0); });
        Bolt = Def("Tension_Bolt", "Tension bolt", St, Dark, "One of 17 long bolts that clamp the whole stack together from the back. Thread not modelled.", delegate
        { Kit.TurnZ("Shank", false, 0, 0, 0, 5, 277, 5, 278, 4, 278, 0); Kit.Boss("Hex head", Pl.Front, -8, 0, delegate { Hex(0, 0, 16); }); });
        GearBolt = Def("Stationary_Gear_Bolt", "Stationary gear bolt", St, Dark, "Holds the stationary gear to its side housing. Thread not modelled.", delegate
        { Kit.TurnZ("Shank", false, -24, 0, -24, 2.5, -23.5, 3, 0, 3, 0, 0); Kit.Boss("Hex head", Pl.Front, 0, 5, delegate { Hex(0, 0, 10); }); });

        Plug = Def("Spark_Plug", "Spark plug", Mild, White, "Two per rotor. The lower, leading plug fires first and the upper, trailing plug follows, because the chamber is long and thin.", delegate
        {
            Kit.TurnX("Shell and insulator", false, 0, 0, 0, 6.3, 0.7, 7, 19.4, 7, 19.4, 10, 22, 10, 22, 9, 32, 9, 33, 6.5, 35, 5.2, 55, 4.6, 55.5, 3, 60, 3, 60, 0);
            Kit.Boss("Hex", Pl.Right, 23, 31, delegate { Hex(0, 0, 20.6); });
        });

        FrontWeight = Def("Front_Counterweight", "Front counterweight", Mild, Dark, "The two rotors swing on opposite sides, which tries to rock the engine end to end. This weight and the one on the flywheel cancel that.", delegate { Weight(0, 1, -1); });
        Pulley = Def("Front_Pulley", "Front pulley", Al, Alloy, "Drives the belts for the water pump and alternator.", delegate
        { Kit.TurnZ("Pulley", false, 0, 18.02, 0, 66, 3, 70, 5, 70, 9, 60, 11, 60, 15, 70, 17, 70, 20, 66, 20, 56, 9, 52, 9, 32, 22, 30, 22, 18.02); Kit.Cut("Lightening holes", Pl.Front, -5, 30, delegate { Ring(0, 0, 42, 6, 6, 0); }); });
        Flywheel = Def("Flywheel", "Flywheel", Mild, Steel, "Heavy disc that smooths out the power pulses and carries the clutch. The half ring on its face is the rear counterweight.", delegate
        {
            Weight(0, -1, 1);
            double d = -WeightT;
            Kit.TurnZ("Disc", false, d + 0.5, 18.02, d + 0.5, 30, d - 2.4, 30, d - 2.4, 132, d - 4.4, 132, d - 4.4, 140, d - 16.4, 140, d - 16.4, 128, d - 20.4, 126, d - 20.4, 72, d - 14.4, 68, d - 14.4, 40, d - 22.4, 36, d - 22.4, 18.02);
            Kit.Cut("Clutch bolt holes", Pl.Front, -60, 0, delegate { Ring(0, 0, 115, 4, 6, 30 * Geo.Deg); });
        });
        FrontNut = Def("Front_Nut", "Front nut", St, Dark, "Clamps the counterweight and pulley onto the shaft.", delegate { Kit.Boss("Nut", Pl.Front, 0, 16, delegate { Hex(0, 0, 50); Kit.Circ(0, 0, 18.02); }); });
        RearNut = Def("Flywheel_Nut", "Flywheel nut", St, Dark, "One big nut clamps the flywheel onto the end of the shaft.", delegate { Kit.Boss("Nut", Pl.Front, -16, 0, delegate { Hex(0, 0, 54); Kit.Circ(0, 0, 18.02); }); });
    }
    static void ApexBar()
    {
        double c = Geo.Gen, r = Geo.Tip, y = c + Math.Sqrt(r * r - 1);
        Kit.Boss("Strip with rounded crown", Pl.Front, -SealZ, SealZ, delegate { Kit.Line(-1, SealFoot, 1, SealFoot); Kit.Line(1, SealFoot, 1, y); Kit.Arc(1, y, 0, c + r, -1, y); Kit.Line(-1, y, -1, SealFoot); });
    }
    // Hub plus a half ring on one side (up = +1 or -1). z runs from z0 in direction s.
    static void Weight(double z0, double s, double up)
    {
        Kit.Boss("Hub", Pl.Front, z0, z0 + s * WeightT, delegate { Kit.Circ(0, 0, 30); Kit.Circ(0, 0, 18.02); });
        Kit.Boss("Half ring", Pl.Front, z0, z0 + s * WeightT, delegate { Kit.Arc(-75, 0, 0, up * 75, 75, 0); Kit.Line(75, 0, 29, 0); Kit.Arc(29, 0, 0, up * 29, -29, 0); Kit.Line(-29, 0, -75, 0); });
    }
}
