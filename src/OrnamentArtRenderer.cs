using System;
using System.Windows;
using System.Windows.Media;

namespace XmasTreePet
{
    public static class OrnamentArtRenderer
    {
        private static readonly Brush HitPadBrush = MakeFrozenBrush(Color.FromArgb(5, 255, 248, 225));
        private static readonly Brush WarmGlowBrush = MakeRadialGlow(Color.FromArgb(115, 255, 224, 148), Color.FromArgb(0, 255, 210, 120));
        private static readonly Brush HoverGlowBrush = MakeRadialGlow(Color.FromArgb(185, 255, 238, 168), Color.FromArgb(0, 255, 218, 130));
        private static readonly Pen GoldCordPen = MakeFrozenPen(Color.FromArgb(220, 246, 212, 132), 1.5);
        private static readonly Pen ParachuteCordPen = MakeFrozenPen(Color.FromArgb(190, 255, 248, 236), 1.1);
        private static readonly Brush GoldCapBrush = MakeFrozenBrush(Color.FromRgb(245, 206, 118));
        private static readonly Brush RedVelvetBrush = MakeFrozenBrush(Color.FromRgb(218, 44, 58));
        private static readonly Brush DeepRedBrush = MakeFrozenBrush(Color.FromRgb(162, 24, 38));
        private static readonly Brush CreamWhiteBrush = MakeFrozenBrush(Color.FromRgb(252, 247, 238));
        private static readonly Brush HollyGreenBrush = MakeFrozenBrush(Color.FromRgb(36, 136, 76));
        private static readonly Brush GingerBrownBrush = MakeFrozenBrush(Color.FromRgb(196, 124, 62));
        private static readonly Brush PineconeBrownBrush = MakeFrozenBrush(Color.FromRgb(132, 82, 46));
        private static readonly Brush ReindeerTanBrush = MakeFrozenBrush(Color.FromRgb(178, 118, 68));
        private static readonly Brush IceCrystalBrush = MakeFrozenBrush(Color.FromRgb(198, 240, 255));

        private static Brush MakeFrozenBrush(Color c)
        {
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private static Pen MakeFrozenPen(Color c, double thickness)
        {
            Pen p = new Pen(MakeFrozenBrush(c), thickness);
            p.StartLineCap = PenLineCap.Round;
            p.EndLineCap = PenLineCap.Round;
            p.LineJoin = PenLineJoin.Round;
            p.Freeze();
            return p;
        }

        private static Brush MakeRadialGlow(Color inner, Color outer)
        {
            RadialGradientBrush rg = new RadialGradientBrush(inner, outer);
            rg.Freeze();
            return rg;
        }

        public static void DrawOrnament(
            DrawingContext dc,
            OrnamentKind kind,
            double x,
            double y,
            double radius,
            double angleRad,
            bool showParachute,
            bool showHangCord,
            bool isHovered,
            double opacity,
            double timeSec)
        {
            if (opacity <= 0.02 || radius <= 2.0) return;

            dc.PushOpacity(Math.Max(0.0, Math.Min(1.0, opacity)));

            // Solid invisible hit pad so delicate shapes (snowflakes, candy canes) are effortless to grab & drag
            dc.DrawEllipse(HitPadBrush, null, new Point(x, y), radius * 1.45, radius * 1.45);

            // Soft festive glow halo
            double glowR = radius * (isHovered ? 2.15 : 1.65);
            dc.DrawEllipse(isHovered ? HoverGlowBrush : WarmGlowBrush, null, new Point(x, y), glowR, glowR);

            // Hanging thread attached to tree branch above
            if (showHangCord)
            {
                Point hookTop = new Point(x, y - radius * 1.42);
                dc.DrawLine(GoldCordPen, hookTop, new Point(x, y - radius * 0.85));
                dc.DrawEllipse(GoldCapBrush, null, hookTop, 2.2, 2.2);
            }

            // Cute red-and-white Christmas mini parachute while drifting down the desktop
            if (showParachute)
            {
                double sway = Math.Sin(timeSec * 3.1 + x * 0.03) * 5.0;
                Point chuteCenter = new Point(x + sway * 0.35, y - radius * 2.05);
                double cw = radius * 1.42;
                double ch = radius * 0.88;

                dc.DrawLine(ParachuteCordPen, new Point(chuteCenter.X - cw * 0.85, chuteCenter.Y + 2), new Point(x, y - radius * 0.82));
                dc.DrawLine(ParachuteCordPen, new Point(chuteCenter.X + cw * 0.85, chuteCenter.Y + 2), new Point(x, y - radius * 0.82));
                dc.DrawLine(ParachuteCordPen, new Point(chuteCenter.X, chuteCenter.Y + 1), new Point(x, y - radius * 0.82));

                StreamGeometry dome = new StreamGeometry();
                using (StreamGeometryContext sgc = dome.Open())
                {
                    sgc.BeginFigure(new Point(chuteCenter.X - cw, chuteCenter.Y + 2), true, true);
                    sgc.BezierTo(
                        new Point(chuteCenter.X - cw * 0.8, chuteCenter.Y - ch * 1.25),
                        new Point(chuteCenter.X + cw * 0.8, chuteCenter.Y - ch * 1.25),
                        new Point(chuteCenter.X + cw, chuteCenter.Y + 2),
                        true, false);
                }
                dome.Freeze();
                dc.DrawGeometry(RedVelvetBrush, MakeFrozenPen(Color.FromRgb(255, 236, 200), 1.1), dome);

                // White center stripe on parachute
                StreamGeometry stripe = new StreamGeometry();
                using (StreamGeometryContext sgc = stripe.Open())
                {
                    sgc.BeginFigure(new Point(chuteCenter.X - cw * 0.34, chuteCenter.Y + 2), true, true);
                    sgc.BezierTo(
                        new Point(chuteCenter.X - cw * 0.25, chuteCenter.Y - ch * 1.15),
                        new Point(chuteCenter.X + cw * 0.25, chuteCenter.Y - ch * 1.15),
                        new Point(chuteCenter.X + cw * 0.34, chuteCenter.Y + 2),
                        true, false);
                }
                stripe.Freeze();
                dc.DrawGeometry(CreamWhiteBrush, null, stripe);
            }

            dc.PushTransform(new TranslateTransform(x, y));
            if (Math.Abs(angleRad) > 0.001)
            {
                dc.PushTransform(new RotateTransform(angleRad * 180.0 / Math.PI));
            }

            DrawIconBody(dc, kind, radius);

            if (Math.Abs(angleRad) > 0.001)
            {
                dc.Pop();
            }
            dc.Pop(); // translate
            dc.Pop(); // opacity
        }

        private static void DrawIconBody(DrawingContext dc, OrnamentKind kind, double r)
        {
            Pen whiteThin = MakeFrozenPen(Color.FromRgb(255, 250, 242), Math.Max(1.2, r * 0.10));
            Pen goldOutline = MakeFrozenPen(Color.FromRgb(255, 224, 146), Math.Max(1.1, r * 0.09));

            switch (kind)
            {
                case OrnamentKind.GoldenBell:
                    {
                        // Clapper at bottom
                        dc.DrawEllipse(MakeFrozenBrush(Color.FromRgb(196, 142, 48)), null, new Point(0, r * 0.72), r * 0.24, r * 0.24);
                        // Bell dome
                        StreamGeometry bell = new StreamGeometry();
                        using (StreamGeometryContext g = bell.Open())
                        {
                            g.BeginFigure(new Point(-r * 0.82, r * 0.58), true, true);
                            g.BezierTo(new Point(-r * 0.58, r * 0.20), new Point(-r * 0.54, -r * 0.65), new Point(0, -r * 0.68), true, false);
                            g.BezierTo(new Point(r * 0.54, -r * 0.65), new Point(r * 0.58, r * 0.20), new Point(r * 0.82, r * 0.58), true, false);
                        }
                        bell.Freeze();
                        LinearGradientBrush bellGrad = new LinearGradientBrush(
                            Color.FromRgb(255, 238, 168), Color.FromRgb(218, 158, 52), new Point(0.2, 0), new Point(0.8, 1));
                        bellGrad.Freeze();
                        dc.DrawGeometry(bellGrad, MakeFrozenPen(Color.FromRgb(166, 112, 28), 1.1), bell);
                        // Holly leaves & red bow at crown
                        dc.DrawEllipse(HollyGreenBrush, null, new Point(-r * 0.26, -r * 0.66), r * 0.24, r * 0.13);
                        dc.DrawEllipse(HollyGreenBrush, null, new Point(r * 0.26, -r * 0.66), r * 0.24, r * 0.13);
                        dc.DrawEllipse(RedVelvetBrush, null, new Point(0, -r * 0.68), r * 0.18, r * 0.18);
                        break;
                    }
                case OrnamentKind.GingerbreadMan:
                    {
                        Pen limbPen = MakeFrozenPen(Color.FromRgb(196, 124, 62), r * 0.36);
                        dc.DrawLine(limbPen, new Point(-r * 0.64, -r * 0.08), new Point(r * 0.64, -r * 0.08));
                        dc.DrawLine(limbPen, new Point(0, -r * 0.12), new Point(-r * 0.42, r * 0.72));
                        dc.DrawLine(limbPen, new Point(0, -r * 0.12), new Point(r * 0.42, r * 0.72));
                        dc.DrawEllipse(GingerBrownBrush, MakeFrozenPen(Color.FromRgb(245, 234, 214), 1.1), new Point(0, -r * 0.50), r * 0.44, r * 0.44);
                        dc.DrawEllipse(GingerBrownBrush, null, new Point(0, r * 0.08), r * 0.36, r * 0.40);
                        // Eyes & smile & candy buttons
                        dc.DrawEllipse(CreamWhiteBrush, null, new Point(-r * 0.14, -r * 0.55), r * 0.07, r * 0.07);
                        dc.DrawEllipse(CreamWhiteBrush, null, new Point(r * 0.14, -r * 0.55), r * 0.07, r * 0.07);
                        dc.DrawEllipse(RedVelvetBrush, null, new Point(0, -r * 0.04), r * 0.10, r * 0.10);
                        dc.DrawEllipse(HollyGreenBrush, null, new Point(0, r * 0.22), r * 0.10, r * 0.10);
                        break;
                    }
                case OrnamentKind.CandyCane:
                    {
                        StreamGeometry cane = new StreamGeometry();
                        using (StreamGeometryContext g = cane.Open())
                        {
                            g.BeginFigure(new Point(-r * 0.42, -r * 0.26), false, false);
                            g.ArcTo(new Point(r * 0.28, -r * 0.26), new Size(r * 0.35, r * 0.35), 0, true, SweepDirection.Clockwise, true, false);
                            g.LineTo(new Point(r * 0.28, r * 0.76), true, false);
                        }
                        cane.Freeze();
                        dc.DrawGeometry(null, MakeFrozenPen(Color.FromRgb(252, 248, 244), r * 0.34), cane);
                        Pen redDash = new Pen(RedVelvetBrush, r * 0.30);
                        redDash.DashStyle = new DashStyle(new double[] { 0.85, 1.05 }, 0);
                        redDash.StartLineCap = PenLineCap.Flat;
                        redDash.EndLineCap = PenLineCap.Flat;
                        redDash.Freeze();
                        dc.DrawGeometry(null, redDash, cane);
                        // Cute emerald bow
                        dc.DrawEllipse(HollyGreenBrush, null, new Point(r * 0.12, r * 0.06), r * 0.24, r * 0.14);
                        dc.DrawEllipse(HollyGreenBrush, null, new Point(r * 0.44, r * 0.06), r * 0.24, r * 0.14);
                        dc.DrawEllipse(GoldCapBrush, null, new Point(r * 0.28, r * 0.06), r * 0.11, r * 0.11);
                        break;
                    }
                case OrnamentKind.RubyBauble:
                    {
                        dc.DrawRoundedRectangle(GoldCapBrush, null, new Rect(-r * 0.22, -r * 0.92, r * 0.44, r * 0.24), 3, 3);
                        RadialGradientBrush ruby = new RadialGradientBrush(Color.FromRgb(255, 116, 128), Color.FromRgb(168, 18, 36));
                        ruby.GradientOrigin = new Point(0.32, 0.28);
                        ruby.Freeze();
                        dc.DrawEllipse(ruby, goldOutline, new Point(0, r * 0.05), r * 0.78, r * 0.78);
                        dc.DrawLine(goldOutline, new Point(-r * 0.74, r * 0.05), new Point(r * 0.74, r * 0.05));
                        dc.DrawEllipse(MakeFrozenBrush(Color.FromArgb(165, 255, 255, 255)), null, new Point(-r * 0.28, -r * 0.25), r * 0.18, r * 0.11);
                        break;
                    }
                case OrnamentKind.VelvetBow:
                    {
                        Pen tailPen = MakeFrozenPen(Color.FromRgb(192, 28, 46), r * 0.26);
                        dc.DrawLine(tailPen, new Point(-r * 0.10, r * 0.05), new Point(-r * 0.48, r * 0.76));
                        dc.DrawLine(tailPen, new Point(r * 0.10, r * 0.05), new Point(r * 0.48, r * 0.76));
                        dc.PushTransform(new RotateTransform(-18, -r * 0.42, -r * 0.12));
                        dc.DrawEllipse(RedVelvetBrush, goldOutline, new Point(-r * 0.42, -r * 0.12), r * 0.48, r * 0.32);
                        dc.Pop();
                        dc.PushTransform(new RotateTransform(18, r * 0.42, -r * 0.12));
                        dc.DrawEllipse(RedVelvetBrush, goldOutline, new Point(r * 0.42, -r * 0.12), r * 0.48, r * 0.32);
                        dc.Pop();
                        dc.DrawEllipse(GoldCapBrush, null, new Point(0, -r * 0.08), r * 0.22, r * 0.22);
                        break;
                    }
                case OrnamentKind.Stocking:
                    {
                        Pen bootPen = MakeFrozenPen(Color.FromRgb(218, 42, 56), r * 0.52);
                        dc.DrawLine(bootPen, new Point(0, -r * 0.46), new Point(0, r * 0.36));
                        dc.DrawLine(bootPen, new Point(0, r * 0.36), new Point(r * 0.46, r * 0.52));
                        dc.DrawRoundedRectangle(CreamWhiteBrush, MakeFrozenPen(Color.FromRgb(220, 212, 200), 1.0),
                            new Rect(-r * 0.42, -r * 0.80, r * 0.84, r * 0.36), 6, 6);
                        dc.DrawEllipse(HollyGreenBrush, null, new Point(r * 0.20, -r * 0.62), r * 0.16, r * 0.09);
                        dc.DrawEllipse(RedVelvetBrush, null, new Point(r * 0.10, -r * 0.62), r * 0.08, r * 0.08);
                        break;
                    }
                case OrnamentKind.CrystalSnowflake:
                    {
                        Pen icePen = MakeFrozenPen(Color.FromRgb(218, 246, 255), Math.Max(1.6, r * 0.13));
                        for (int k = 0; k < 6; k++)
                        {
                            double a = k * Math.PI / 3.0;
                            double ex = Math.Cos(a) * r * 0.86;
                            double ey = Math.Sin(a) * r * 0.86;
                            dc.DrawLine(icePen, new Point(0, 0), new Point(ex, ey));
                            double mx = Math.Cos(a) * r * 0.52;
                            double my = Math.Sin(a) * r * 0.52;
                            dc.DrawLine(whiteThin, new Point(mx, my), new Point(mx + Math.Cos(a + 0.55) * r * 0.26, my + Math.Sin(a + 0.55) * r * 0.26));
                            dc.DrawLine(whiteThin, new Point(mx, my), new Point(mx + Math.Cos(a - 0.55) * r * 0.26, my + Math.Sin(a - 0.55) * r * 0.26));
                        }
                        dc.DrawEllipse(IceCrystalBrush, null, new Point(0, 0), r * 0.20, r * 0.20);
                        break;
                    }
                case OrnamentKind.ReindeerCharm:
                    {
                        Pen antlerPen = MakeFrozenPen(Color.FromRgb(236, 198, 134), Math.Max(1.6, r * 0.13));
                        dc.DrawLine(antlerPen, new Point(-r * 0.24, -r * 0.30), new Point(-r * 0.56, -r * 0.82));
                        dc.DrawLine(antlerPen, new Point(-r * 0.42, -r * 0.58), new Point(-r * 0.68, -r * 0.56));
                        dc.DrawLine(antlerPen, new Point(r * 0.24, -r * 0.30), new Point(r * 0.56, -r * 0.82));
                        dc.DrawLine(antlerPen, new Point(r * 0.42, -r * 0.58), new Point(r * 0.68, -r * 0.56));
                        dc.DrawEllipse(ReindeerTanBrush, goldOutline, new Point(0, r * 0.10), r * 0.54, r * 0.56);
                        dc.DrawEllipse(MakeFrozenBrush(Color.FromRgb(40, 26, 18)), null, new Point(-r * 0.20, -r * 0.02), r * 0.08, r * 0.08);
                        dc.DrawEllipse(MakeFrozenBrush(Color.FromRgb(40, 26, 18)), null, new Point(r * 0.20, -r * 0.02), r * 0.08, r * 0.08);
                        dc.DrawEllipse(RedVelvetBrush, null, new Point(0, r * 0.22), r * 0.18, r * 0.16);
                        break;
                    }
                case OrnamentKind.GiftBox:
                    {
                        Rect box = new Rect(-r * 0.68, -r * 0.52, r * 1.36, r * 1.24);
                        dc.DrawRoundedRectangle(RedVelvetBrush, goldOutline, box, 4, 4);
                        dc.DrawRectangle(GoldCapBrush, null, new Rect(-r * 0.14, -r * 0.52, r * 0.28, r * 1.24));
                        dc.DrawRectangle(GoldCapBrush, null, new Rect(-r * 0.68, -r * 0.02, r * 1.36, r * 0.26));
                        dc.DrawEllipse(GoldCapBrush, null, new Point(-r * 0.24, -r * 0.64), r * 0.24, r * 0.14);
                        dc.DrawEllipse(GoldCapBrush, null, new Point(r * 0.24, -r * 0.64), r * 0.24, r * 0.14);
                        break;
                    }
                case OrnamentKind.WishingStar:
                    {
                        StreamGeometry star = BuildStarGeometry(5, r * 0.92, r * 0.42);
                        LinearGradientBrush starGrad = new LinearGradientBrush(
                            Color.FromRgb(255, 248, 198), Color.FromRgb(236, 174, 54), new Point(0, 0), new Point(1, 1));
                        starGrad.Freeze();
                        dc.DrawGeometry(starGrad, MakeFrozenPen(Color.FromRgb(255, 252, 232), 1.2), star);
                        dc.DrawEllipse(CreamWhiteBrush, null, new Point(0, 0), r * 0.18, r * 0.18);
                        break;
                    }
                case OrnamentKind.SnowyPinecone:
                    {
                        for (int row = -2; row <= 2; row++)
                        {
                            double yy = row * r * 0.26;
                            double ww = r * (0.64 - Math.Abs(row) * 0.10);
                            dc.DrawEllipse(PineconeBrownBrush, MakeFrozenPen(Color.FromRgb(92, 54, 28), 0.9), new Point(0, yy), ww, r * 0.26);
                            if (row <= 0)
                            {
                                dc.DrawEllipse(CreamWhiteBrush, null, new Point(0, yy - r * 0.08), ww * 0.72, r * 0.10);
                            }
                        }
                        break;
                    }
                default: // HollyWreath
                    {
                        Pen wreathPen = MakeFrozenPen(Color.FromRgb(40, 146, 82), r * 0.34);
                        dc.DrawEllipse(null, wreathPen, new Point(0, 0), r * 0.62, r * 0.62);
                        for (int k = 0; k < 6; k++)
                        {
                            double a = k * Math.PI / 3.0;
                            dc.DrawEllipse(GoldCapBrush, null, new Point(Math.Cos(a) * r * 0.62, Math.Sin(a) * r * 0.62), r * 0.09, r * 0.09);
                        }
                        dc.DrawEllipse(RedVelvetBrush, null, new Point(-r * 0.14, -r * 0.64), r * 0.18, r * 0.12);
                        dc.DrawEllipse(RedVelvetBrush, null, new Point(r * 0.14, -r * 0.64), r * 0.18, r * 0.12);
                        dc.DrawEllipse(DeepRedBrush, null, new Point(0, -r * 0.62), r * 0.11, r * 0.11);
                        break;
                    }
            }
        }

        public static StreamGeometry BuildStarGeometry(int points, double outerR, double innerR)
        {
            StreamGeometry geo = new StreamGeometry();
            using (StreamGeometryContext g = geo.Open())
            {
                int total = points * 2;
                for (int i = 0; i < total; i++)
                {
                    double a = -Math.PI / 2.0 + i * Math.PI / points;
                    double rad = (i % 2 == 0) ? outerR : innerR;
                    Point pt = new Point(Math.Cos(a) * rad, Math.Sin(a) * rad);
                    if (i == 0) g.BeginFigure(pt, true, true);
                    else g.LineTo(pt, true, false);
                }
            }
            geo.Freeze();
            return geo;
        }
    }
}
