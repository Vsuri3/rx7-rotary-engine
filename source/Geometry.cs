// The maths of the 13B rotary: housing curve, rotor flanks, gear teeth, chamber volume.
// No SolidWorks in here, so the numbers can be checked before any CAD is made. Millimetres and radians.
//
// Axes: Z runs along the engine (front is +Z), Y is up (the long axis of the housing), -X is the port side, +X the spark plug side.
using System;
using System.Collections.Generic;

public static class Geo
{
    // Published 13B figures: eccentricity 15, radius 105, rotor width 80, 9.0:1 compression (13B-REW).
    public const double Ecc = 15, Radius = 105, Width = 80, Ratio = 9.0;
    // The apex seal tip is a 2 mm radius, so its centre runs at 105 - 2 and the wall is that path moved out by 2.
    public const double Tip = 2, Gen = Radius - Tip;
    public const double WallGap = 0.02;      // seal to wall
    public const double FlankGap = 0.6;      // rotor to wall
    public const double Deg = Math.PI / 180;

    // Housing curve at parameter a (0 = top, positive toward the port side), moved outward by d.
    public static double[] Wall(double a, double d)
    {
        double x = Ecc * Math.Cos(3 * a) + Gen * Math.Cos(a), y = Ecc * Math.Sin(3 * a) + Gen * Math.Sin(a);
        double tx = -3 * Ecc * Math.Sin(3 * a) - Gen * Math.Sin(a), ty = 3 * Ecc * Math.Cos(3 * a) + Gen * Math.Cos(a), l = Math.Sqrt(tx * tx + ty * ty);
        x += d * ty / l; y -= d * tx / l;
        return new double[] { -y, x };
    }
    // Parameter where the curve moved out by d reaches height y, on the port side or the plug side.
    public static double AtHeight(double y, bool portSide, double d)
    {
        double lo = 0, hi = Math.PI;
        for (int i = 0; i < 60; i++) { double m = (lo + hi) / 2; if (Wall(m, d)[1] > y) lo = m; else hi = m; }
        return portSide ? lo : -lo;
    }
    static double Wrap(double a) { while (a > Math.PI) a -= 2 * Math.PI; while (a < -Math.PI) a += 2 * Math.PI; return a; }

    // Distance from the rotor centre to the wall along the rotor's own direction phi, when the rotor has turned by psi.
    static double Reach(double phi, double psi, double d)
    {
        double cx = -Ecc * Math.Sin(3 * psi), cy = Ecc * Math.Cos(3 * psi), want = psi + phi, lo = want - 0.7, hi = want + 0.7; double[] p = null;
        for (int i = 0; i < 46; i++)
        {
            double m = (lo + hi) / 2; p = Wall(m, d);
            if (Wrap(Math.Atan2(-(p[0] - cx), p[1] - cy) - want) < 0) lo = m; else hi = m;
        }
        return Math.Sqrt((p[0] - cx) * (p[0] - cx) + (p[1] - cy) * (p[1] - cy));
    }
    static Dictionary<string, double> memo = new Dictionary<string, double>();
    // Largest rotor that never touches the wall: the closest the wall ever comes in direction phi (0 = apex).
    public static double Flank(double phi, double inset)
    {
        string key = phi.ToString("R") + "|" + inset.ToString("R"); double r; if (memo.TryGetValue(key, out r)) return r;
        double d = Tip - FlankGap - inset, best = 1e9, at = 0; int n = 480;
        for (int i = 0; i < n; i++) { double psi = 2 * Math.PI * i / n; r = Reach(phi, psi, d); if (r < best) { best = r; at = psi; } }
        double w = 2 * Math.PI / n, a = at - w, b = at + w;
        for (int i = 0; i < 40; i++) { double p = a + (b - a) * 0.382, q = a + (b - a) * 0.618; if (Reach(phi, p, d) < Reach(phi, q, d)) b = q; else a = p; }
        return memo[key] = Math.Min(best, Reach(phi, (a + b) / 2, d));
    }
    // Rotor coordinates: apex 0 points along +Y.
    public static double[] Polar(double r, double phi) { return new double[] { -r * Math.Sin(phi), r * Math.Cos(phi) }; }
    public static double[] Turn(double[] p, double a) { double c = Math.Cos(a), s = Math.Sin(a); return new double[] { c * p[0] - s * p[1], s * p[0] + c * p[1] }; }
    public static double[] FlankLine(double from, double to, int n, double inset, double turn)
    {
        double[] o = new double[2 * (n + 1)];
        for (int i = 0; i <= n; i++) { double phi = from + (to - from) * i / n; double[] p = Turn(Polar(Flank(phi, inset), phi), turn); o[2 * i] = p[0]; o[2 * i + 1] = p[1]; }
        return o;
    }
    // Direction in which a curve set in from the flank leaves the corner seal bore.
    public static double LeavesCorner(double inset, double cy, double r)
    {
        double lo = 0, hi = 30 * Deg;
        for (int i = 0; i < 40; i++) { double m = (lo + hi) / 2; double[] p = Polar(Flank(m, inset), m); if (Math.Sqrt(p[0] * p[0] + (p[1] - cy) * (p[1] - cy)) < r) lo = m; else hi = m; }
        return hi;
    }

    // ---------- chamber volume ----------
    // Area between one flank and the wall, rotor turned by psi. The recess is counted separately.
    public static double ChamberArea(double psi)
    {
        List<double[]> p = new List<double[]>(); int n = 240; double third = 120 * Deg;
        for (int i = 0; i <= n; i++) p.Add(Wall(psi + third * i / n, Tip));
        double cx = -Ecc * Math.Sin(3 * psi), cy = Ecc * Math.Cos(3 * psi);
        for (int i = n; i >= 0; i--) { double f = third * i / n; double[] q = Turn(Polar(Flank(f, 0), f), psi); p.Add(new double[] { q[0] + cx, q[1] + cy }); }
        double s = 0; for (int i = 0; i < p.Count; i++) { double[] u = p[i], v = p[(i + 1) % p.Count]; s += u[0] * v[1] - v[0] * u[1]; }
        return Math.Abs(s) / 2;
    }
    public const double TubHalf = 38, TubRamp = 10, TubWidth = 48;   // recess: flat floor +-38, ramps 10 long at each end, 48 wide
    static double TubFloorAt(double x, double floor) { x = Math.Abs(x); return x <= TubHalf ? floor : floor + (x - TubHalf) * 1.1; }
    public static double TubArea(double floor)
    {
        double s = 0; int n = 160; double[] last = null;
        for (int i = 0; i <= n; i++)
        {
            double f = (20 + 80.0 * i / n) * Deg; double[] p = Turn(Polar(Flank(f, 0), f), -60 * Deg);
            if (last != null) { double x = (p[0] + last[0]) / 2, y = (p[1] + last[1]) / 2; s += Math.Max(0, y - TubFloorAt(x, floor)) * Math.Abs(p[0] - last[0]); }
            last = p;
        }
        return s;
    }
    public static double VMin0, VMax0, Swept, TubVolume, TubFloor;
    public static void Solve()
    {
        VMin0 = 1e9; VMax0 = 0;
        for (int i = 0; i < 360; i++) { double v = ChamberArea(i * Deg / 2) * Width / 1000; VMin0 = Math.Min(VMin0, v); VMax0 = Math.Max(VMax0, v); }
        Swept = VMax0 - VMin0; TubVolume = Swept / (Ratio - 1) - VMin0;
        double lo = 50, hi = 74; for (int i = 0; i < 50; i++) { double m = (lo + hi) / 2; if (TubArea(m) * TubWidth / 1000 > TubVolume) lo = m; else hi = m; }
        TubFloor = (lo + hi) / 2;
    }

    // ---------- gears ----------
    // The fixed gear has pitch radius 2e and the rotor gear 3e. That 2:3 ratio is what makes the rotor turn once per three shaft turns.
    public const int FixedTeeth = 34, RotorTeeth = 51;
    public const double Module = 2 * 2 * Ecc / FixedTeeth, Pressure = 20 * Deg;
    static double Inv(double a) { return Math.Tan(a) - a; }
    // Outline with n involute teeth between radii r0 and r1. gap widens (+) or thins (-) each tooth at the pitch circle.
    public static double[] Teeth(int n, double r0, double r1, double gap, double start)
    {
        double pitch = Module * n / 2, rb = pitch * Math.Cos(Pressure), low = Math.Max(r0, rb + 0.01); List<double> o = new List<double>();
        for (int k = 0; k < n; k++)
        {
            double mid = start + 2 * Math.PI * k / n;
            for (int side = -1; side <= 1; side += 2)
            {
                List<double[]> f = new List<double[]>();
                if (r0 < rb) f.Add(new double[] { r0, Half(n, low, rb, gap, pitch) });
                for (int j = 0; j <= 4; j++) { double r = low + (r1 - low) * j / 4; f.Add(new double[] { r, Half(n, r, rb, gap, pitch) }); }
                if (side > 0) f.Reverse();
                foreach (double[] q in f) { double[] p = Polar(q[0], mid + side * q[1]); o.Add(p[0]); o.Add(p[1]); }
            }
        }
        return o.ToArray();
    }
    static double Half(int n, double r, double rb, double gap, double pitch) { return Math.PI / (2 * n) + gap / 2 / pitch + Inv(Pressure) - Inv(Math.Acos(Math.Min(1, rb / r))); }

    // ---------- bolts and coolant passages around the housing ----------
    public const double Band = 17, OuterEdge = 34;
    public static List<double> BoltAt()
    {
        List<double> a = new List<double>();
        foreach (double t in new double[] { 13, 27 }) { a.Add(t * Deg); a.Add(-t * Deg); a.Add((180 - t) * Deg); a.Add(-(180 - t) * Deg); }
        foreach (double y in new double[] { 80, 18, -14, -76 }) a.Add(AtHeight(y, true, Band));
        foreach (double y in new double[] { 80, 49, 0, -49, -80 }) a.Add(AtHeight(y, false, Band));
        a.Sort(); return a;
    }
    public static double[] DowelAt = { 0, Math.PI };
    static double Away(double a, double dir, double mm) { double[] p = Wall(a, Band); double b = a; while (true) { b += dir * 0.0005; double[] q = Wall(b, Band); if (Math.Sqrt((p[0] - q[0]) * (p[0] - q[0]) + (p[1] - q[1]) * (p[1] - q[1])) >= mm) return b; } }
    // Coolant passages fill the gaps between bolts, except behind the plugs and ports.
    public static List<double[]> Passages(bool intakeSide)
    {
        List<double> all = BoltAt(); all.Add(0); all.Add(Math.PI); all.Sort(); List<double[]> o = new List<double[]>();
        for (int i = 0; i < all.Count; i++)
        {
            double a = all[i], b = i + 1 < all.Count ? all[i + 1] : all[0] + 2 * Math.PI, s = Away(a, 1, 10), t = Away(b, -1, 10);
            if (t - s < 1.5 * Deg) continue;
            double[] m = Wall((a + b) / 2, Band);
            if (m[0] > 80 && Math.Abs(m[1]) < 45) continue;                     // spark plugs
            if (m[0] < -80 && m[1] < -25 && m[1] > -65) continue;               // exhaust port
            if (!intakeSide && m[0] < -80 && m[1] > 25 && m[1] < 70) continue;  // intake runner, in the side housings
            o.Add(new double[] { s, t });
        }
        return o;
    }

    public static void Print()
    {
        Solve();
        Console.WriteLine("Swept volume per chamber  {0:0.0} cc   (formula 3*sqrt(3)*e*R*b = {1:0.0} cc)", Swept, 3 * Math.Sqrt(3) * Ecc * Radius * Width / 1000);
        Console.WriteLine("Smallest / largest chamber before the recess  {0:0.0} / {1:0.0} cc", VMin0, VMax0);
        Console.WriteLine("Recess for {0:0.0}:1  {1:0.0} cc, floor {2:0.00} mm from centre, {3:0.00} mm deep", Ratio, TubVolume, TubFloor, Flank(60 * Deg, 0) - TubFloor);
        Console.WriteLine("Rotor: apex {0:0.00}, flank middle {1:0.00}", Flank(0, 0), Flank(60 * Deg, 0));
        Console.WriteLine("Gear module {0:0.0000}, centre distance {1:0.000} (needs {2})", Module, Module * (RotorTeeth - FixedTeeth) / 2, Ecc);
        double worst = 1e9, wide = 0;   // apex seal: contact point must stay on the 2 mm wide crown
        for (int i = 0; i < 3600; i++) { double a = i * Deg / 10; double[] p = Wall(a, 0), q = Wall(a, Tip); double[] n = Turn(new double[] { (q[0] - p[0]) / Tip, (q[1] - p[1]) / Tip }, -a); wide = Math.Max(wide, Math.Abs(n[0]) * Tip); worst = Math.Min(worst, n[1]); }
        Console.WriteLine("Apex seal leans up to {0:0.0} deg; contact moves +-{1:0.00} mm across a 2 mm wide seal", Math.Acos(worst) / Deg, wide);
        Console.WriteLine("Bolts {0}, coolant passages {1} in the rotor housings, {2} in the side housings", BoltAt().Count, Passages(true).Count, Passages(false).Count);
        double e1 = LeavesCorner(5, 94.5, 5.6); Console.WriteLine("Side seal runs from {0:0.0} to {1:0.0} deg", e1 / Deg, 120 - e1 / Deg);
    }
}
