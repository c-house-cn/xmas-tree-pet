using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace XmasTreePet
{
    public struct MiniDockButtonHit
    {
        public string ActionId;
        public string Label;
        public Rect Bounds;
    }

    public class Tree3DRenderer
    {
        private struct PineNode3D
        {
            public double HNorm;
            public double RadiusFrac;
            public double Angle;
            public double Size;
            public int ShadeTier; // 0 dark inner, 1 mid pine, 2 outer bright, 3 frosted snow tip
            public double TwinklePhase;
        }

        private struct GarlandBulb3D
        {
            public double HNorm;
            public double Angle;
            public int ColorIndex;
            public double Phase;
            public bool IsPrimaryHelix;
        }

        private enum RenderItemKind
        {
            PineCluster = 0,
            GarlandBulb = 1,
            HungOrnament = 2,
            HungPolaroid = 3
        }

        private struct DepthRenderItem : IComparable<DepthRenderItem>
        {
            public RenderItemKind Kind;
            public double DepthZ;
            public double ScreenX;
            public double ScreenY;
            public double PerspScale;
            public int NodeIndex;
            public OrnamentItem Ornament;
            public PolaroidItem Polaroid;

            public int CompareTo(DepthRenderItem other)
            {
                // Back-to-front (larger DepthZ is further back)
                return other.DepthZ.CompareTo(this.DepthZ);
            }
        }

        public const double BaseTreeHeight = 356.0;
        public const double BaseTreeRadius = 148.0;

        private readonly List<PineNode3D> _pineNodes = new List<PineNode3D>();
        private readonly List<GarlandBulb3D> _bulbs = new List<GarlandBulb3D>();
        private readonly List<DepthRenderItem> _renderQueue = new List<DepthRenderItem>(900);

        private static readonly Typeface UiTypeface = new Typeface(new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI"), FontStyles.Normal, FontWeights.Medium, FontStretches.Normal);
        private static readonly Typeface CaptionTypeface = new Typeface(new FontFamily("Segoe Print, KaiTi, STKaiti, Microsoft YaHei"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        private static readonly Brush PolaroidPaperBrush = MakeLinear(Color.FromRgb(253, 250, 243), Color.FromRgb(242, 235, 222));
        private static readonly Brush PolaroidBackBrush = MakeSolid(Color.FromArgb(145, 226, 216, 198));
        private static readonly Brush PolaroidShadowBrush = MakeSolid(Color.FromArgb(88, 6, 12, 10));
        private static readonly Brush GoldClipBrush = MakeLinear(Color.FromRgb(255, 234, 162), Color.FromRgb(206, 152, 54));
        private static readonly Pen PolaroidBorderPen = MakePen(Color.FromArgb(180, 210, 194, 166), 1.0);
        private static readonly Pen PolaroidHoverPen = MakePen(Color.FromRgb(255, 218, 128), 2.2);
        private static readonly Pen GoldStringPen = MakePen(Color.FromArgb(225, 248, 214, 134), 1.35);
        private static readonly Brush TrunkBrush = MakeLinear(Color.FromRgb(112, 72, 42), Color.FromRgb(68, 42, 24));
        private static readonly Brush SnowMoundBrush = MakeLinear(Color.FromRgb(252, 254, 255), Color.FromRgb(216, 230, 244));

        private ThemePalette _cachedTheme;
        private Brush[,] _cachedBulbGlowLut;
        private static readonly Brush[] BulbCoreLut = BuildBulbCoreLut();

        private static Brush[] BuildBulbCoreLut()
        {
            Brush[] arr = new Brush[5];
            for (int p = 0; p < 5; p++)
            {
                double pulse = 0.32 + p * 0.17;
                arr[p] = MakeSolid(Color.FromArgb((byte)(245 * pulse), 255, 252, 238));
            }
            return arr;
        }

        private void EnsureThemeBrushLut(ThemePalette theme)
        {
            if (_cachedTheme == theme && _cachedBulbGlowLut != null) return;
            _cachedTheme = theme;
            int nCols = theme.BulbColors.Length;
            _cachedBulbGlowLut = new Brush[nCols, 5];
            for (int c = 0; c < nCols; c++)
            {
                Color col = theme.BulbColors[c];
                for (int p = 0; p < 5; p++)
                {
                    double pulse = 0.32 + p * 0.17;
                    RadialGradientBrush rg = new RadialGradientBrush(
                        Color.FromArgb((byte)(165 * pulse), col.R, col.G, col.B),
                        Color.FromArgb(0, col.R, col.G, col.B));
                    rg.Freeze();
                    _cachedBulbGlowLut[c, p] = rg;
                }
            }
        }

        public Tree3DRenderer()
        {
            BuildProceduralTreeGeometry();
        }

        private static Brush MakeSolid(Color c)
        {
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private static Brush MakeLinear(Color a, Color b)
        {
            LinearGradientBrush lg = new LinearGradientBrush(a, b, new Point(0, 0), new Point(1, 1));
            lg.Freeze();
            return lg;
        }

        private static Pen MakePen(Color c, double w)
        {
            Pen p = new Pen(MakeSolid(c), w);
            p.StartLineCap = PenLineCap.Round;
            p.EndLineCap = PenLineCap.Round;
            p.LineJoin = PenLineJoin.Round;
            p.Freeze();
            return p;
        }

        public static double GetProfileRadiusFactor(double hNorm)
        {
            double h = Math.Max(0.02, Math.Min(1.0, hNorm));
            // 7 sculpted Noble Fir pine tiers with graceful outward skirt flare
            double tierPos = (h * 7.0) % 1.0;
            double tierFlare = 0.84 + 0.20 * Math.Pow(tierPos, 0.75);
            return Math.Pow(h, 0.88) * tierFlare;
        }

        private void BuildProceduralTreeGeometry()
        {
            _pineNodes.Clear();
            _bulbs.Clear();
            Random rng = new Random(20261224);

            // 880 delicate 3D stardust & pine-needle light particles across 7 sculpted Noble Fir tiers
            int pineCount = 880;
            for (int i = 0; i < pineCount; i++)
            {
                double u = (i + 0.5) / pineCount;
                double hNorm = 0.025 + 0.955 * Math.Pow(u, 0.72);
                double shell = 0.36 + 0.64 * Math.Pow(rng.NextDouble(), 0.45);
                PineNode3D node = new PineNode3D();
                node.HNorm = hNorm;
                node.RadiusFrac = shell;
                node.Angle = i * 2.3999632 + (rng.NextDouble() - 0.5) * 0.28;
                node.Size = (1.8 + hNorm * 2.8) * (0.65 + rng.NextDouble() * 0.75);
                if (shell < 0.62) node.ShadeTier = 0;
                else if (shell < 0.84) node.ShadeTier = 1;
                else if (rng.NextDouble() < 0.34) node.ShadeTier = 3; // shimmering champagne/snow stardust
                else node.ShadeTier = 2;
                node.TwinklePhase = rng.NextDouble() * Math.PI * 2.0;
                _pineNodes.Add(node);
            }

            // Primary golden starlight spiral garland (6.2 turns)
            int primaryCount = 145;
            for (int i = 0; i < primaryCount; i++)
            {
                double t = (double)i / (primaryCount - 1);
                double hNorm = 0.045 + t * 0.90;
                GarlandBulb3D b = new GarlandBulb3D();
                b.HNorm = hNorm;
                b.Angle = t * Math.PI * 2.0 * 6.0;
                b.ColorIndex = i;
                b.Phase = i * 0.45;
                b.IsPrimaryHelix = true;
                _bulbs.Add(b);
            }

            // Counter-rotating jewel accent fairy lights
            int secondaryCount = 72;
            for (int i = 0; i < secondaryCount; i++)
            {
                double t = (double)i / (secondaryCount - 1);
                double hNorm = 0.08 + t * 0.86;
                GarlandBulb3D b = new GarlandBulb3D();
                b.HNorm = hNorm;
                b.Angle = -t * Math.PI * 2.0 * 3.8 + 1.1;
                b.ColorIndex = i * 2 + 1;
                b.Phase = i * 0.85 + 1.4;
                b.IsPrimaryHelix = false;
                _bulbs.Add(b);
            }
        }

        public static bool HitTestTreeCone(
            Point pt,
            double centerX,
            double baseY,
            double scale,
            double padPixels,
            out double outHNorm,
            out double outFrontAngleOffset)
        {
            EnsureThemeBrushLut(theme);
            double treeH = BaseTreeHeight * scale;
            double treeR = BaseTreeRadius * scale;
            double topY = baseY - treeH;

            outHNorm = (pt.Y - topY) / Math.Max(1.0, treeH);
            outFrontAngleOffset = 0.0;

            if (pt.Y < topY - 36.0 * scale || pt.Y > baseY + 26.0 * scale)
                return false;

            double clampedH = Math.Max(0.08, Math.Min(0.94, outHNorm));
            double maxRAtY = GetProfileRadiusFactor(clampedH) * treeR + padPixels;
            double dx = pt.X - centerX;
            if (Math.Abs(dx) > maxRAtY)
                return false;

            outHNorm = clampedH;
            double xFrac = Math.Max(-0.96, Math.Min(0.96, dx / Math.Max(8.0, GetProfileRadiusFactor(clampedH) * treeR)));
            // Front hemisphere mapping: x = sin(localYaw) * R -> localYaw in [-pi/2, +pi/2], z = -cos(localYaw) * R (facing viewer!)
            outFrontAngleOffset = Math.Asin(xFrac);
            return true;
        }

        private static void ProjectTreePoint(
            double localX,
            double localY,
            double localZ,
            double centerX,
            double topY,
            out double sx,
            out double sy,
            out double perspScale,
            out double zCam)
        {
            const double camDist = 640.0;
            const double fov = 640.0;
            zCam = camDist + localZ;
            perspScale = fov / Math.Max(140.0, zCam);
            sx = centerX + localX * perspScale;
            sy = topY + localY * perspScale;
        }

        public void RenderTreeScene(
            DrawingContext dc,
            double centerX,
            double baseY,
            double scale,
            double rotY,
            double timeSec,
            ThemePalette theme,
            TopperKind topper,
            List<PolaroidItem> polaroids,
            List<OrnamentItem> ornaments,
            PolaroidItem hoveredPolaroid,
            OrnamentItem hoveredOrnament,
            bool isTreeHovered,
            bool isFileDragOverTree,
            Point fileDragPoint,
            List<SparkleParticle> sparkles,
            List<MiniDockButtonHit> outDockButtons,
            out Rect outBasePedestalRect,
            out Rect outTopperRect)
        {
            EnsureThemeBrushLut(theme);
            double treeH = BaseTreeHeight * scale;
            double treeR = BaseTreeRadius * scale;
            double topY = baseY - treeH;

            // 1. Solid hit-testable Conical Ambient Backdrop (ensures 100% reliable OS file drag-and-drop anywhere on the tree + contrast on light/dark wallpapers)
            StreamGeometry coneAuraGeo = new StreamGeometry();
            using (StreamGeometryContext g = coneAuraGeo.Open())
            {
                g.BeginFigure(new Point(centerX, topY - 34 * scale), true, true);
                g.LineTo(new Point(centerX + treeR * 1.16, baseY + 18 * scale), true, false);
                g.BezierTo(
                    new Point(centerX + treeR * 0.65, baseY + 34 * scale),
                    new Point(centerX - treeR * 0.65, baseY + 34 * scale),
                    new Point(centerX - treeR * 1.16, baseY + 18 * scale),
                    true, false);
            }
            coneAuraGeo.Freeze();

            RadialGradientBrush auraBrush = new RadialGradientBrush(theme.AuraInner, theme.AuraOuter);
            auraBrush.Center = new Point(0.5, 0.58);
            auraBrush.GradientOrigin = new Point(0.5, 0.55);
            auraBrush.RadiusX = 0.56;
            auraBrush.RadiusY = 0.56;
            auraBrush.Freeze();
            dc.DrawGeometry(auraBrush, null, coneAuraGeo);

            if (isFileDragOverTree)
            {
                Pen dropHaloPen = new Pen(MakeSolid(Color.FromArgb(215, 255, 224, 132)), 2.4);
                dropHaloPen.DashStyle = new DashStyle(new double[] { 4, 3 }, timeSec * 8.0);
                dropHaloPen.Freeze();
                dc.DrawGeometry(MakeSolid(Color.FromArgb(32, 255, 226, 142)), dropHaloPen, coneAuraGeo);
            }

            // 2. Cozy Snowy Ground Pedestal & Pine Trunk (Draggable Base Handle)
            double snowW = treeR * 1.08;
            double snowH = 22.0 * scale;
            outBasePedestalRect = new Rect(centerX - snowW, baseY - 12 * scale, snowW * 2.0, snowH * 2.1);

            // Warm golden ground reflection pool
            RadialGradientBrush groundGlow = new RadialGradientBrush(
                Color.FromArgb(95, theme.AccentPrimary.R, theme.AccentPrimary.G, theme.AccentPrimary.B),
                Color.FromArgb(0, theme.AccentPrimary.R, theme.AccentPrimary.G, theme.AccentPrimary.B));
            groundGlow.Freeze();
            dc.DrawEllipse(groundGlow, null, new Point(centerX, baseY + 6 * scale), snowW * 1.15, snowH * 1.35);

            // Snowy mound
            dc.DrawEllipse(SnowMoundBrush, MakePen(Color.FromArgb(140, 180, 205, 230), 1.0),
                new Point(centerX, baseY + 6 * scale), snowW * 0.92, snowH * 0.85);

            // Tree trunk
            Rect trunkRect = new Rect(centerX - 13 * scale, baseY - 30 * scale, 26 * scale, 36 * scale);
            dc.DrawRoundedRectangle(TrunkBrush, MakePen(Color.FromArgb(120, 40, 22, 10), 1.0), trunkRect, 4 * scale, 4 * scale);

            // Snow cap at trunk base
            dc.DrawEllipse(SnowMoundBrush, null, new Point(centerX, baseY + 4 * scale), 32 * scale, 8 * scale);

            // 3. Soft Velvet Pine Core Silhouette + Frozen Particle Glow Brushes (lush depth without flat big circles!)
            StreamGeometry velvetCore = new StreamGeometry();
            using (StreamGeometryContext g = velvetCore.Open())
            {
                g.BeginFigure(new Point(centerX, topY + 4 * scale), true, true);
                for (int tier = 1; tier <= 7; tier++)
                {
                    double h0 = (tier - 0.18) / 7.0;
                    double h1 = (double)tier / 7.0;
                    double rOut = GetProfileRadiusFactor(h0) * treeR * 0.96;
                    double rIn = GetProfileRadiusFactor(h1) * treeR * 0.78;
                    g.LineTo(new Point(centerX + rOut, topY + h0 * treeH), true, false);
                    if (tier < 7) g.LineTo(new Point(centerX + rIn, topY + h1 * treeH), true, false);
                }
                g.QuadraticBezierTo(new Point(centerX, baseY + 14 * scale), new Point(centerX - GetProfileRadiusFactor(0.97) * treeR * 0.96, topY + 0.97 * treeH), true, false);
                for (int tier = 6; tier >= 1; tier--)
                {
                    double h1 = (double)tier / 7.0;
                    double h0 = (tier - 0.18) / 7.0;
                    double rIn = GetProfileRadiusFactor(h1) * treeR * 0.78;
                    double rOut = GetProfileRadiusFactor(h0) * treeR * 0.96;
                    g.LineTo(new Point(centerX - rIn, topY + h1 * treeH), true, false);
                    g.LineTo(new Point(centerX - rOut, topY + h0 * treeH), true, false);
                }
            }
            velvetCore.Freeze();
            LinearGradientBrush coreGrad = new LinearGradientBrush(
                Color.FromArgb(168, theme.FoliageMid.R, theme.FoliageMid.G, theme.FoliageMid.B),
                Color.FromArgb(210, theme.FoliageBack.R, theme.FoliageBack.G, theme.FoliageBack.B),
                new Point(0.5, 0.0), new Point(0.5, 1.0));
            coreGrad.Freeze();
            dc.DrawGeometry(coreGrad, null, velvetCore);

            RadialGradientBrush bPine0 = new RadialGradientBrush(
                Color.FromArgb(190, theme.FoliageMid.R, theme.FoliageMid.G, theme.FoliageMid.B),
                Color.FromArgb(0, theme.FoliageBack.R, theme.FoliageBack.G, theme.FoliageBack.B));
            bPine0.Freeze();
            RadialGradientBrush bPine1 = new RadialGradientBrush(
                Color.FromArgb(225, theme.FoliageFront.R, theme.FoliageFront.G, theme.FoliageFront.B),
                Color.FromArgb(0, theme.FoliageMid.R, theme.FoliageMid.G, theme.FoliageMid.B));
            bPine1.Freeze();
            RadialGradientBrush bPine2 = new RadialGradientBrush(
                Color.FromArgb(245, theme.FoliageTip.R, theme.FoliageTip.G, theme.FoliageTip.B),
                Color.FromArgb(0, theme.FoliageFront.R, theme.FoliageFront.G, theme.FoliageFront.B));
            bPine2.Freeze();
            RadialGradientBrush bPine3 = new RadialGradientBrush(
                Color.FromArgb(250, 255, 248, 224),
                Color.FromArgb(0, theme.GarlandGold.R, theme.GarlandGold.G, theme.GarlandGold.B));
            bPine3.Freeze();
            Brush starPinCore = MakeSolid(Color.FromArgb(235, 255, 253, 244));

            double sinY = Math.Sin(rotY);
            double cosY = Math.Cos(rotY);

            _renderQueue.Clear();

            // Queue 3D pine foliage clusters
            for (int i = 0; i < _pineNodes.Count; i++)
            {
                PineNode3D n = _pineNodes[i];
                double r = GetProfileRadiusFactor(n.HNorm) * treeR * n.RadiusFrac;
                double worldA = n.Angle + rotY;
                double lx = Math.Sin(worldA) * r;
                double lz = -Math.Cos(worldA) * r;
                double ly = n.HNorm * treeH;

                double sx, sy, pScale, zCam;
                ProjectTreePoint(lx, ly, lz, centerX, topY, out sx, out sy, out pScale, out zCam);

                DepthRenderItem item = new DepthRenderItem();
                item.Kind = RenderItemKind.PineCluster;
                item.DepthZ = zCam;
                item.ScreenX = sx;
                item.ScreenY = sy;
                item.PerspScale = pScale;
                item.NodeIndex = i;
                _renderQueue.Add(item);
            }

            // Draw subtle golden spiral ribbon lines before depth pass
            Pen ribbonPen = MakePen(Color.FromArgb(85, theme.GarlandGold.R, theme.GarlandGold.G, theme.GarlandGold.B), 1.6 * scale);
            Point? prevHelixPt = null;
            for (int i = 0; i < _bulbs.Count; i++)
            {
                GarlandBulb3D b = _bulbs[i];
                double r = GetProfileRadiusFactor(b.HNorm) * treeR * 1.03;
                double worldA = b.Angle + rotY;
                double lx = Math.Sin(worldA) * r;
                double lz = -Math.Cos(worldA) * r;
                double ly = b.HNorm * treeH;

                double sx, sy, pScale, zCam;
                ProjectTreePoint(lx, ly, lz, centerX, topY, out sx, out sy, out pScale, out zCam);

                if (b.IsPrimaryHelix)
                {
                    Point curPt = new Point(sx, sy);
                    if (prevHelixPt.HasValue && lz < 40 * scale)
                    {
                        dc.DrawLine(ribbonPen, prevHelixPt.Value, curPt);
                    }
                    prevHelixPt = curPt;
                }

                DepthRenderItem item = new DepthRenderItem();
                item.Kind = RenderItemKind.GarlandBulb;
                item.DepthZ = zCam - 3.0;
                item.ScreenX = sx;
                item.ScreenY = sy;
                item.PerspScale = pScale;
                item.NodeIndex = i;
                _renderQueue.Add(item);
            }

            // Queue Hung Ornaments on the 3D tree
            for (int i = 0; i < ornaments.Count; i++)
            {
                OrnamentItem orn = ornaments[i];
                if (orn.State != OrnamentState.HungOnTree) continue;

                double r = GetProfileRadiusFactor(orn.HNorm) * treeR * 1.04;
                double worldA = orn.Theta + rotY;
                double lx = Math.Sin(worldA) * r;
                double lz = -Math.Cos(worldA) * r;
                double ly = orn.HNorm * treeH;

                double sx, sy, pScale, zCam;
                ProjectTreePoint(lx, ly, lz, centerX, topY, out sx, out sy, out pScale, out zCam);

                DepthRenderItem item = new DepthRenderItem();
                item.Kind = RenderItemKind.HungOrnament;
                item.DepthZ = zCam - 8.0;
                item.ScreenX = sx;
                item.ScreenY = sy;
                item.PerspScale = pScale;
                item.Ornament = orn;
                _renderQueue.Add(item);
            }

            // Queue Hung Polaroids on the 3D tree
            for (int i = 0; i < polaroids.Count; i++)
            {
                PolaroidItem pol = polaroids[i];
                if (pol.IsDragging) continue;

                double r = GetProfileRadiusFactor(pol.HNorm) * treeR * 1.07;
                double worldA = pol.Theta + rotY;
                double lx = Math.Sin(worldA) * r;
                double lz = -Math.Cos(worldA) * r;
                double ly = pol.HNorm * treeH;

                double sx, sy, pScale, zCam;
                ProjectTreePoint(lx, ly, lz, centerX, topY, out sx, out sy, out pScale, out zCam);

                pol.IsFrontHemisphere = (lz <= 24.0 * scale);

                DepthRenderItem item = new DepthRenderItem();
                item.Kind = RenderItemKind.HungPolaroid;
                item.DepthZ = zCam - 14.0;
                item.ScreenX = sx;
                item.ScreenY = sy;
                item.PerspScale = pScale;
                item.Polaroid = pol;
                _renderQueue.Add(item);
            }

            _renderQueue.Sort();

            // 4. Execute Depth-Sorted 3D Painter Pass
            for (int i = 0; i < _renderQueue.Count; i++)
            {
                DepthRenderItem it = _renderQueue[i];
                switch (it.Kind)
                {
                    case RenderItemKind.PineCluster:
                        {
                            PineNode3D n = _pineNodes[it.NodeIndex];
                            double tw = 0.55 + 0.45 * Math.Sin(timeSec * 2.6 + n.TwinklePhase);
                            double rad = n.Size * scale * it.PerspScale * (0.85 + 0.30 * tw);
                            Brush pb = n.ShadeTier == 0 ? bPine0 : (n.ShadeTier == 1 ? bPine1 : (n.ShadeTier == 3 ? bPine3 : bPine2));
                            dc.DrawEllipse(pb, null, new Point(it.ScreenX, it.ScreenY), rad * 2.1, rad * 2.1);
                            if (n.ShadeTier >= 2 && tw > 0.68)
                            {
                                dc.DrawEllipse(starPinCore, null, new Point(it.ScreenX, it.ScreenY), rad * 0.48, rad * 0.48);
                            }
                            break;
                        }
                    case RenderItemKind.GarlandBulb:
                        {
                            GarlandBulb3D b = _bulbs[it.NodeIndex];
                            int cIdx = b.ColorIndex % theme.BulbColors.Length;
                            double pulse = 0.52 + 0.48 * Math.Sin(timeSec * 3.1 + b.Phase);
                            int pBin = Math.Max(0, Math.Min(4, (int)((pulse - 0.04) * 5.0)));
                            double br = (b.IsPrimaryHelix ? 4.2 : 3.4) * scale * it.PerspScale;

                            dc.DrawEllipse(_cachedBulbGlowLut[cIdx, pBin], null, new Point(it.ScreenX, it.ScreenY), br * 2.5, br * 2.5);
                            dc.DrawEllipse(BulbCoreLut[pBin], null, new Point(it.ScreenX, it.ScreenY), br * 0.68, br * 0.68);
                            break;
                        }
                    case RenderItemKind.HungOrnament:
                        {
                            OrnamentItem orn = it.Ornament;
                            bool isBack = it.DepthZ > 652.0;
                            double opa = isBack ? 0.42 : 1.0;
                            bool hov = (hoveredOrnament == orn);
                            double rOrn = 13.5 * scale * it.PerspScale * orn.ScalePop * (hov ? 1.22 : 1.0);
                            double sway = orn.PendulumAngle + Math.Sin(timeSec * 2.1 + orn.Theta * 2.0) * 0.05;

                            OrnamentArtRenderer.DrawOrnament(
                                dc, orn.Kind, it.ScreenX, it.ScreenY + rOrn * 0.55, rOrn,
                                sway, false, true, hov, opa, timeSec);

                            orn.LastDepth = it.DepthZ;
                            orn.LastScreenRect = isBack
                                ? Rect.Empty
                                : new Rect(it.ScreenX - rOrn * 1.35, it.ScreenY - rOrn * 0.85, rOrn * 2.7, rOrn * 2.7);
                            break;
                        }
                    case RenderItemKind.HungPolaroid:
                        {
                            DrawPolaroidOnTree(dc, it.Polaroid, it.ScreenX, it.ScreenY, scale * it.PerspScale,
                                it.DepthZ, hoveredPolaroid == it.Polaroid, timeSec);
                            break;
                        }
                }
            }

            // 5. Render 3D Rotating Crown Topper (Star of Bethlehem or Glowing Heart)
            Point topperPt = new Point(centerX, topY - 14 * scale);
            outTopperRect = new Rect(topperPt.X - 28 * scale, topperPt.Y - 28 * scale, 56 * scale, 56 * scale);
            DrawCrownTopper(dc, topperPt, scale, rotY, timeSec, topper, theme);

            // 6. Render Live Drag-Over Polaroid Ghost Frame when user drags image file(s) over the tree!
            if (isFileDragOverTree)
            {
                DrawDropGhostPolaroid(dc, fileDragPoint, scale, timeSec);
            }

            // 7. Render Re-Dragged Polaroid (on top of everything while user repositions it)
            for (int i = 0; i < polaroids.Count; i++)
            {
                PolaroidItem pol = polaroids[i];
                if (pol.IsDragging)
                {
                    DrawPolaroidCardVisual(dc, pol, pol.DragScreenPos.X, pol.DragScreenPos.Y,
                        scale * 1.12, 0.06 * Math.Sin(timeSec * 8.0), 1.0, true, false);
                }
            }

            // 8. Render Falling, Snowbank-Resting & Actively Dragged Ornaments
            for (int i = 0; i < ornaments.Count; i++)
            {
                OrnamentItem orn = ornaments[i];
                if (orn.State == OrnamentState.HungOnTree) continue;

                bool hov = (hoveredOrnament == orn) || (orn.State == OrnamentState.Dragging);
                double rOrn = 16.0 * scale * orn.ScalePop * (hov ? 1.20 : 1.0);
                double sway = (orn.State == OrnamentState.Falling)
                    ? Math.Sin(timeSec * 2.6 + orn.SwayPhase) * 0.16
                    : orn.PendulumAngle;
                double opa = 1.0;
                if (orn.State == OrnamentState.RestingOnSnow && orn.RestAge > 28.0)
                {
                    opa = Math.Max(0.0, 1.0 - (orn.RestAge - 28.0) / 6.0);
                }

                OrnamentArtRenderer.DrawOrnament(
                    dc, orn.Kind, orn.ScreenX, orn.ScreenY, rOrn,
                    sway, orn.HasParachute && orn.State == OrnamentState.Falling,
                    false, hov, opa, timeSec);

                orn.LastDepth = 0;
                orn.LastScreenRect = new Rect(orn.ScreenX - rOrn * 1.45, orn.ScreenY - rOrn * 1.45, rOrn * 2.9, rOrn * 2.9);

                // Helpful micro-hint pill on hovered unhung ornament (above parachute when falling!)
                if (hov && orn.State != OrnamentState.Dragging)
                {
                    string tip = string.Format("{0} · 拖到树上装饰", ThemeCatalog.GetOrnamentName(orn.Kind));
                    double tipOffsetY = (orn.HasParachute && orn.State == OrnamentState.Falling) ? rOrn * 3.25 : rOrn * 1.95;
                    DrawFloatingPill(dc, new Point(orn.ScreenX, orn.ScreenY - tipOffsetY), tip, Color.FromArgb(220, 18, 26, 22), Color.FromRgb(255, 232, 166));
                }
            }

            // 9. Render Golden Celebration Sparkles
            for (int i = 0; i < sparkles.Count; i++)
            {
                SparkleParticle sp = sparkles[i];
                double frac = Math.Max(0.0, sp.Life / Math.Max(0.01, sp.MaxLife));
                Brush sb = MakeSolid(Color.FromArgb((byte)(245 * frac), sp.Color.R, sp.Color.G, sp.Color.B));
                dc.DrawEllipse(sb, null, new Point(sp.X, sp.Y), sp.Size * frac, sp.Size * frac);
            }

            // 10. Sleek Floating Mini Pill Dock below the snowy base (visible when hovering near tree, dimly tucked otherwise)
            DrawMiniControlDock(dc, centerX, baseY + 34 * scale, isTreeHovered, outDockButtons);
        }

        private void DrawPolaroidOnTree(
            DrawingContext dc,
            PolaroidItem pol,
            double anchorX,
            double anchorY,
            double unitScale,
            double depthZ,
            bool isHovered,
            double timeSec)
        {
            bool isBack = !pol.IsFrontHemisphere;
            double opa = isBack ? 0.36 : 1.0;
            double scaleMul = pol.ScalePop * (isHovered ? 1.24 : 1.0);
            double sway = pol.TiltBias + pol.PendulumAngle + Math.Sin(timeSec * 1.85 + pol.Theta * 1.7) * 0.038;

            double cardCenterY = anchorY + 34.0 * unitScale * scaleMul;
            Rect cardBounds = DrawPolaroidCardVisual(dc, pol, anchorX, cardCenterY, unitScale * scaleMul, sway, opa, isHovered, isBack);

            pol.LastDepth = depthZ;
            pol.LastScreenRect = isBack ? Rect.Empty : cardBounds;
        }

        private Rect DrawPolaroidCardVisual(
            DrawingContext dc,
            PolaroidItem pol,
            double cx,
            double cy,
            double s,
            double angleRad,
            double opacity,
            bool isHovered,
            bool isBackSide)
        {
            double cardW = 58.0 * s;
            double cardH = 72.0 * s;
            double pad = 4.6 * s;
            double photoW = cardW - pad * 2.0;
            double photoH = photoW * 0.96;

            dc.PushOpacity(Math.Max(0.0, Math.Min(1.0, opacity)));

            // Golden V-cord linking branch hook above to top of Polaroid clip
            Point branchAnchor = new Point(cx, cy - cardH * 0.5 - 11.0 * s);
            dc.DrawLine(GoldStringPen, branchAnchor, new Point(cx, cy - cardH * 0.5 + 1.0 * s));
            dc.DrawEllipse(GoldClipBrush, null, branchAnchor, 2.2 * s, 2.2 * s);

            dc.PushTransform(new TranslateTransform(cx, cy));
            dc.PushTransform(new RotateTransform(angleRad * 180.0 / Math.PI));

            Rect localCard = new Rect(-cardW * 0.5, -cardH * 0.5, cardW, cardH);

            if (isBackSide)
            {
                dc.DrawRoundedRectangle(PolaroidBackBrush, PolaroidBorderPen, localCard, 2.5 * s, 2.5 * s);
            }
            else
            {
                // Soft drop shadow on pine branches
                Rect shadowRect = new Rect(localCard.X + 2.2 * s, localCard.Y + 3.4 * s, localCard.Width, localCard.Height);
                dc.DrawRoundedRectangle(PolaroidShadowBrush, null, shadowRect, 3.0 * s, 3.0 * s);

                // Warm cream Polaroid paper card
                dc.DrawRoundedRectangle(PolaroidPaperBrush, isHovered ? PolaroidHoverPen : PolaroidBorderPen, localCard, 2.5 * s, 2.5 * s);

                // Inner photo frame with center-cover clipping
                Rect photoRect = new Rect(-photoW * 0.5, -cardH * 0.5 + pad * 1.15, photoW, photoH);
                dc.DrawRectangle(MakeSolid(Color.FromRgb(28, 26, 24)), null, photoRect);

                if (pol.PhotoImage != null && pol.PhotoImage.Width > 0 && pol.PhotoImage.Height > 0)
                {
                    dc.PushClip(new RectangleGeometry(photoRect));
                    double imgAspect = pol.PhotoImage.Width / pol.PhotoImage.Height;
                    double boxAspect = photoRect.Width / photoRect.Height;
                    Rect drawRect = photoRect;
                    if (imgAspect > boxAspect)
                    {
                        double drawW = photoRect.Height * imgAspect;
                        drawRect = new Rect(photoRect.X - (drawW - photoRect.Width) * 0.5, photoRect.Y, drawW, photoRect.Height);
                    }
                    else
                    {
                        double drawH = photoRect.Width / imgAspect;
                        drawRect = new Rect(photoRect.X, photoRect.Y - (drawH - photoRect.Height) * 0.5, photoRect.Width, drawH);
                    }
                    dc.DrawImage(pol.PhotoImage, drawRect);

                    // Authentic Polaroid chemical development flash right after dropping onto tree!
                    if (pol.DevelopProgress < 0.999)
                    {
                        byte flashAlpha = (byte)(245 * (1.0 - pol.DevelopProgress));
                        dc.DrawRectangle(MakeSolid(Color.FromArgb(flashAlpha, 255, 250, 238)), null, photoRect);
                    }
                    dc.Pop();
                }

                dc.DrawRectangle(null, MakePen(Color.FromArgb(75, 120, 98, 72), 0.7), photoRect);

                // Handwritten-style bottom Polaroid caption
                if (!string.IsNullOrEmpty(pol.Caption) && cardW >= 34.0)
                {
                    double fontSize = Math.Max(6.5, Math.Min(11.5, 6.9 * s));
                    FormattedText ft = new FormattedText(
                        pol.Caption,
                        CultureInfo.CurrentUICulture,
                        FlowDirection.LeftToRight,
                        CaptionTypeface,
                        fontSize,
                        MakeSolid(Color.FromRgb(74, 56, 38)),
                        1.25);
                    ft.MaxTextWidth = cardW - pad * 1.4;
                    ft.MaxLineCount = 1;
                    ft.Trimming = TextTrimming.CharacterEllipsis;
                    ft.TextAlignment = TextAlignment.Center;

                    double textY = photoRect.Bottom + (localCard.Bottom - photoRect.Bottom - ft.Height) * 0.46;
                    dc.DrawText(ft, new Point(-ft.MaxTextWidth * 0.5, textY));
                }

                // Cute Golden Mini Wooden Clip pinching top center of Polaroid card
                Rect clipRect = new Rect(-3.2 * s, -cardH * 0.5 - 4.2 * s, 6.4 * s, 9.2 * s);
                dc.DrawRoundedRectangle(GoldClipBrush, MakePen(Color.FromRgb(148, 102, 28), 0.8), clipRect, 1.5 * s, 1.5 * s);
            }

            dc.Pop(); // rotate
            dc.Pop(); // translate
            dc.Pop(); // opacity

            return new Rect(cx - cardW * 0.56, cy - cardH * 0.56, cardW * 1.12, cardH * 1.12);
        }

        private void DrawDropGhostPolaroid(DrawingContext dc, Point pt, double scale, double timeSec)
        {
            double s = scale * 1.08;
            double cardW = 58.0 * s;
            double cardH = 72.0 * s;

            dc.PushTransform(new TranslateTransform(pt.X, pt.Y + 18 * s));
            dc.PushTransform(new RotateTransform(Math.Sin(timeSec * 6.0) * 4.0));

            Pen dashGold = new Pen(MakeSolid(Color.FromRgb(255, 226, 138)), 2.0);
            dashGold.DashStyle = new DashStyle(new double[] { 3, 2 }, 0);
            dashGold.Freeze();

            Rect card = new Rect(-cardW * 0.5, -cardH * 0.5, cardW, cardH);
            dc.DrawRoundedRectangle(MakeSolid(Color.FromArgb(175, 255, 250, 238)), dashGold, card, 3 * s, 3 * s);
            Rect inner = new Rect(-cardW * 0.41, -cardH * 0.42, cardW * 0.82, cardW * 0.78);
            dc.DrawRectangle(MakeSolid(Color.FromArgb(65, 255, 204, 102)), dashGold, inner);

            Rect clipRect = new Rect(-3.4 * s, -cardH * 0.5 - 4.5 * s, 6.8 * s, 9.5 * s);
            dc.DrawRoundedRectangle(GoldClipBrush, null, clipRect, 1.5 * s, 1.5 * s);

            dc.Pop();
            dc.Pop();

            DrawFloatingPill(dc, new Point(pt.X, pt.Y - 30 * s), "📸 松手挂上拍立得相纸",
                Color.FromArgb(232, 24, 38, 28), Color.FromRgb(255, 234, 162));
        }

        private void DrawCrownTopper(
            DrawingContext dc,
            Point pt,
            double scale,
            double rotY,
            double timeSec,
            TopperKind topper,
            ThemePalette theme)
        {
            double pulse = 0.82 + 0.18 * Math.Sin(timeSec * 3.4);
            RadialGradientBrush halo = new RadialGradientBrush(
                Color.FromArgb((byte)(195 * pulse), 255, 242, 186),
                Color.FromArgb(0, theme.AccentPrimary.R, theme.AccentPrimary.G, theme.AccentPrimary.B));
            halo.Freeze();
            dc.DrawEllipse(halo, null, pt, 42 * scale, 42 * scale);

            // Cross lens-flare rays
            Pen rayPen = MakePen(Color.FromArgb((byte)(170 * pulse), 255, 248, 218), 1.6 * scale);
            dc.DrawLine(rayPen, new Point(pt.X - 30 * scale, pt.Y), new Point(pt.X + 30 * scale, pt.Y));
            dc.DrawLine(rayPen, new Point(pt.X, pt.Y - 30 * scale), new Point(pt.X, pt.Y + 30 * scale));

            double spinScaleX = 0.45 + 0.55 * Math.Abs(Math.Cos(rotY * 1.5 + timeSec * 0.8));
            dc.PushTransform(new TranslateTransform(pt.X, pt.Y));
            dc.PushTransform(new ScaleTransform(spinScaleX, 1.0));

            if (topper == TopperKind.BethlehemStar)
            {
                StreamGeometry star = OrnamentArtRenderer.BuildStarGeometry(5, 20.0 * scale, 8.8 * scale);
                LinearGradientBrush gold = new LinearGradientBrush(
                    Color.FromRgb(255, 252, 224), Color.FromRgb(242, 184, 62), new Point(0, 0), new Point(1, 1));
                gold.Freeze();
                dc.DrawGeometry(gold, MakePen(Colors.White, 1.2 * scale), star);
            }
            else
            {
                StreamGeometry heart = new StreamGeometry();
                double hs = 1.15 * scale;
                using (StreamGeometryContext g = heart.Open())
                {
                    for (int k = 0; k <= 40; k++)
                    {
                        double t = (k / 40.0) * Math.PI * 2.0;
                        double hx = 14.0 * Math.Pow(Math.Sin(t), 3) * hs;
                        double hy = -(11.5 * Math.Cos(t) - 4.2 * Math.Cos(2 * t) - 1.8 * Math.Cos(3 * t) - 0.8 * Math.Cos(4 * t)) * hs;
                        Point hp = new Point(hx, hy);
                        if (k == 0) g.BeginFigure(hp, true, true);
                        else g.LineTo(hp, true, false);
                    }
                }
                heart.Freeze();
                LinearGradientBrush heartGrad = new LinearGradientBrush(
                    Color.FromRgb(255, 162, 188), Color.FromRgb(228, 48, 86), new Point(0, 0), new Point(1, 1));
                heartGrad.Freeze();
                dc.DrawGeometry(heartGrad, MakePen(Color.FromRgb(255, 232, 240), 1.2 * scale), heart);
            }

            dc.Pop();
            dc.Pop();
        }

        private void DrawMiniControlDock(
            DrawingContext dc,
            double centerX,
            double topY,
            bool isActive,
            List<MiniDockButtonHit> outButtons)
        {
            outButtons.Clear();
            string[][] specs = new string[][]
            {
                new string[] { "photo", "📷 挂照片" },
                new string[] { "drop",  "🎁 掉装饰" },
                new string[] { "theme", "🎨 配色" },
                new string[] { "music", "♪ 八音盒" },
                new string[] { "web3d", "🌌 全屏3D" }
            };

            double opacity = isActive ? 0.96 : 0.42;
            dc.PushOpacity(opacity);

            double gap = 5.0;
            double btnH = 24.0;
            double[] widths = new double[] { 70, 70, 58, 66, 72 };
            double totalW = 0;
            for (int i = 0; i < widths.Length; i++) totalW += widths[i];
            totalW += gap * (widths.Length - 1);

            double curX = centerX - totalW * 0.5;
            Rect trayBg = new Rect(curX - 7, topY - 4, totalW + 14, btnH + 8);
            dc.DrawRoundedRectangle(
                MakeSolid(Color.FromArgb(196, 12, 20, 18)),
                MakePen(Color.FromArgb(95, 255, 232, 176), 1.0),
                trayBg, 14, 14);

            for (int i = 0; i < specs.Length; i++)
            {
                Rect br = new Rect(curX, topY, widths[i], btnH);
                dc.DrawRoundedRectangle(
                    MakeSolid(Color.FromArgb(165, 28, 44, 38)),
                    MakePen(Color.FromArgb(85, 255, 224, 152), 0.9),
                    br, 11, 11);

                FormattedText ft = new FormattedText(
                    specs[i][1],
                    CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight,
                    UiTypeface,
                    11.0,
                    MakeSolid(Color.FromRgb(252, 244, 226)),
                    1.25);
                dc.DrawText(ft, new Point(br.X + (br.Width - ft.Width) * 0.5, br.Y + (br.Height - ft.Height) * 0.5));

                MiniDockButtonHit hit = new MiniDockButtonHit();
                hit.ActionId = specs[i][0];
                hit.Label = specs[i][1];
                hit.Bounds = br;
                outButtons.Add(hit);

                curX += widths[i] + gap;
            }

            dc.Pop();
        }

        public static void DrawFloatingPill(DrawingContext dc, Point center, string text, Color bg, Color fg)
        {
            FormattedText ft = new FormattedText(
                text,
                CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                UiTypeface,
                11.5,
                MakeSolid(fg),
                1.25);
            Rect r = new Rect(center.X - ft.Width * 0.5 - 10, center.Y - ft.Height * 0.5 - 4, ft.Width + 20, ft.Height + 8);
            dc.DrawRoundedRectangle(MakeSolid(bg), MakePen(Color.FromArgb(140, fg.R, fg.G, fg.B), 1.0), r, 11, 11);
            dc.DrawText(ft, new Point(r.X + 10, r.Y + 4));
        }
    }
}
