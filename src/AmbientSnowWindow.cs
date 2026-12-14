using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace XmasTreePet
{
    public class AmbientDrawSurface : FrameworkElement
    {
        public Action<DrawingContext> OnDraw;
        protected override void OnRender(DrawingContext dc)
        {
            if (OnDraw != null) OnDraw(dc);
        }
    }

    public class AmbientSnowWindow : Window
    {
        private class SnowFlake
        {
            public double X;
            public double Y;
            public double Vy;
            public double Size;
            public double Alpha;
            public double SwayAmp;
            public double Phase;
        }

        public bool SnowEnabled = true;
        public bool TopLightsEnabled = true;

        private readonly AmbientDrawSurface _surface = new AmbientDrawSurface();
        private readonly List<SnowFlake> _flakes = new List<SnowFlake>();
        private readonly Random _rng = new Random(1225);
        private readonly Stopwatch _clock = new Stopwatch();
        private double _lastTime;

        private static readonly Brush[] FlakeBrushes = BuildFlakeBrushes();
        private static readonly Color[] FairyColors = new Color[]
        {
            Color.FromRgb(255, 86, 92),
            Color.FromRgb(255, 214, 108),
            Color.FromRgb(82, 236, 152),
            Color.FromRgb(118, 206, 255),
            Color.FromRgb(255, 148, 212)
        };
        private static readonly Pen WirePen = BuildWirePen();
        private static readonly Brush[,] FairyGlowLut = BuildFairyGlowLut();
        private static readonly Brush[] FairyCoreLut = BuildFairyCoreLut();

        private static Brush[,] BuildFairyGlowLut()
        {
            Brush[,] lut = new Brush[FairyColors.Length, 5];
            for (int c = 0; c < FairyColors.Length; c++)
            {
                Color col = FairyColors[c];
                for (int p = 0; p < 5; p++)
                {
                    double pulse = 0.35 + p * 0.16;
                    RadialGradientBrush rg = new RadialGradientBrush(
                        Color.FromArgb((byte)(125 * pulse), col.R, col.G, col.B),
                        Color.FromArgb(0, col.R, col.G, col.B));
                    rg.Freeze();
                    lut[c, p] = rg;
                }
            }
            return lut;
        }

        private static Brush[] BuildFairyCoreLut()
        {
            Brush[] lut = new Brush[5];
            for (int p = 0; p < 5; p++)
            {
                double pulse = 0.35 + p * 0.16;
                SolidColorBrush b = new SolidColorBrush(Color.FromArgb((byte)(230 * pulse), 255, 250, 238));
                b.Freeze();
                lut[p] = b;
            }
            return lut;
        }

        private static Brush[] BuildFlakeBrushes()
        {
            Brush[] arr = new Brush[5];
            byte[] alphas = new byte[] { 65, 105, 145, 185, 225 };
            for (int i = 0; i < arr.Length; i++)
            {
                SolidColorBrush b = new SolidColorBrush(Color.FromArgb(alphas[i], 255, 252, 246));
                b.Freeze();
                arr[i] = b;
            }
            return arr;
        }

        private static Pen BuildWirePen()
        {
            SolidColorBrush b = new SolidColorBrush(Color.FromArgb(135, 38, 54, 44));
            b.Freeze();
            Pen p = new Pen(b, 1.5);
            p.Freeze();
            return p;
        }

        public AmbientSnowWindow()
        {
            Title = "XmasTreeAmbientSnow";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            IsHitTestVisible = false;
            Left = 0;
            Top = 0;
            Width = SystemParameters.PrimaryScreenWidth;
            Height = SystemParameters.PrimaryScreenHeight;

            _surface.OnDraw = RenderScene;
            Content = _surface;

            SeedFlakes(120);
            SourceInitialized += OnSourceInitialized;
            Closed += OnWindowClosed;
        }

        private void SeedFlakes(int count)
        {
            _flakes.Clear();
            for (int i = 0; i < count; i++)
            {
                SnowFlake f = new SnowFlake();
                f.X = _rng.NextDouble() * Width;
                f.Y = _rng.NextDouble() * Height;
                double depth = _rng.NextDouble();
                f.Size = 1.6 + depth * 3.8;
                f.Vy = 22.0 + depth * 52.0;
                f.Alpha = 0.25 + depth * 0.65;
                f.SwayAmp = 8.0 + depth * 18.0;
                f.Phase = _rng.NextDouble() * Math.PI * 2.0;
                _flakes.Add(f);
            }
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            Win32Interop.MakeClickThroughOverlay(hwnd);
            _clock.Start();
            _lastTime = 0;
            CompositionTarget.Rendering += OnRendering;
        }

        private void OnRendering(object sender, EventArgs e)
        {
            double now = _clock.Elapsed.TotalSeconds;
            double dt = Math.Min(0.05, Math.Max(0.001, now - _lastTime));
            _lastTime = now;

            if (SnowEnabled)
            {
                for (int i = 0; i < _flakes.Count; i++)
                {
                    SnowFlake f = _flakes[i];
                    f.Y += f.Vy * dt;
                    f.X += Math.Sin(now * 1.1 + f.Phase) * f.SwayAmp * dt;
                    if (f.Y > Height + 10)
                    {
                        f.Y = -8;
                        f.X = _rng.NextDouble() * Width;
                    }
                    if (f.X < -10) f.X = Width + 5;
                    else if (f.X > Width + 10) f.X = -5;
                }
            }

            _surface.InvalidateVisual();
        }

        private void RenderScene(DrawingContext dc)
        {
            double now = _clock.Elapsed.TotalSeconds;

            if (TopLightsEnabled)
            {
                DrawTopScreenFairyLights(dc, now);
            }

            if (SnowEnabled)
            {
                for (int i = 0; i < _flakes.Count; i++)
                {
                    SnowFlake f = _flakes[i];
                    int bIdx = Math.Min(FlakeBrushes.Length - 1, Math.Max(0, (int)(f.Alpha * FlakeBrushes.Length)));
                    dc.DrawEllipse(FlakeBrushes[bIdx], null, new Point(f.X, f.Y), f.Size, f.Size);
                }
            }
        }

        private void DrawTopScreenFairyLights(DrawingContext dc, double now)
        {
            double span = 128.0;
            int spans = Math.Max(1, (int)Math.Ceiling(Width / span));
            int bulbIdx = 0;
            for (int s = 0; s < spans; s++)
            {
                double x0 = s * span;
                double x1 = Math.Min(Width, x0 + span);
                Point prev = new Point(x0, 2);
                int steps = 8;
                for (int k = 1; k <= steps; k++)
                {
                    double frac = (double)k / steps;
                    double xx = x0 + (x1 - x0) * frac;
                    double yy = 2.0 + Math.Sin(frac * Math.PI) * 11.0;
                    Point cur = new Point(xx, yy);
                    dc.DrawLine(WirePen, prev, cur);
                    prev = cur;
                }

                for (int b = 1; b <= 3; b++)
                {
                    double frac = b / 4.0;
                    double bx = x0 + (x1 - x0) * frac;
                    if (bx > Width - 8) continue;
                    double by = 2.0 + Math.Sin(frac * Math.PI) * 11.0 + 4.5;
                    int cIdx = bulbIdx % FairyColors.Length;
                    double pulse = 0.58 + 0.42 * Math.Sin(now * 2.4 + bulbIdx * 1.15);
                    int pBin = Math.Max(0, Math.Min(4, (int)((pulse - 0.16) * 5.5)));

                    dc.DrawEllipse(FairyGlowLut[cIdx, pBin], null, new Point(bx, by), 11.0, 11.0);
                    dc.DrawEllipse(FairyCoreLut[pBin], null, new Point(bx, by), 3.2, 4.2);
                    bulbIdx++;
                }
            }
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            CompositionTarget.Rendering -= OnRendering;
        }
    }
}
