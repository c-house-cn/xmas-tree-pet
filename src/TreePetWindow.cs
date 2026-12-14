using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace XmasTreePet
{
    public class TreePetWindow : Window
    {
        private static readonly string[] SupportedImageExts = new string[]
        {
            ".jpg", ".jpeg", ".png", ".webp", ".bmp", ".gif", ".tif", ".tiff"
        };

        public readonly TreeStorage Storage;
        public readonly SoundFxEngine Sound;
        public readonly AmbientSnowWindow SnowOverlay;

        public readonly List<PolaroidItem> Polaroids = new List<PolaroidItem>();
        public readonly List<OrnamentItem> Ornaments = new List<OrnamentItem>();
        public readonly List<SparkleParticle> Sparkles = new List<SparkleParticle>();

        public double TreeCenterX;
        public double TreeBaseY;
        public double PetScale = 1.0;
        public TreeThemeKind CurrentTheme = TreeThemeKind.EmeraldGold;
        public TopperKind CurrentTopper = TopperKind.BethlehemStar;
        public DropRateMode DropMode = DropRateMode.Lively;
        public bool AutoRotate = true;
        public bool MusicEnabled = false;
        public int MusicTrackIndex = 0;

        public Action OnConfigChanged;

        private readonly AmbientDrawSurface _surface = new AmbientDrawSurface();
        private readonly Tree3DRenderer _renderer = new Tree3DRenderer();
        private readonly PolaroidInspectorPopup _inspector;
        private readonly List<MiniDockButtonHit> _dockHits = new List<MiniDockButtonHit>();
        private readonly Random _rng = new Random();
        private readonly Stopwatch _clock = new Stopwatch();

        private double _lastTime;
        private double _rotY = 0.0;
        private double _rotVelY = 0.0;
        private double _dropSpawnTimer = 1.6;
        private int _ornamentBagCursor = 0;
        private readonly List<OrnamentKind> _ornamentBag = new List<OrnamentKind>();

        private Rect _basePedestalRect;
        private Rect _topperRect;

        // Interaction state
        private PolaroidItem _hoveredPolaroid;
        private OrnamentItem _hoveredOrnament;
        private bool _isTreeHovered;
        private double _hoverKeepAliveTimer;

        private PolaroidItem _draggingPolaroid;
        private OrnamentItem _draggingOrnament;
        private bool _isRotatingTree;
        private bool _isMovingTreeBase;
        private Point _mouseDownPt;
        private Point _lastMousePt;
        private double _dragDistanceMoved;
        private Vector _moveBaseOffset;

        private bool _isFileDragOverTree;
        private Point _fileDragPoint;

        private string _toastText;
        private double _toastTimer;

        public TreePetWindow(TreeStorage storage, SoundFxEngine sound, AmbientSnowWindow snowOverlay)
        {
            Storage = storage;
            Sound = sound;
            SnowOverlay = snowOverlay;

            Title = "XmasTreePolaroidPet";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = null; // Strict per-pixel alpha=0 click-through outside drawn elements!
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            AllowDrop = true;

            Left = 0;
            Top = 0;
            Width = SystemParameters.PrimaryScreenWidth;
            Height = SystemParameters.PrimaryScreenHeight;

            Rect workArea = SystemParameters.WorkArea;
            TreeCenterX = workArea.Right - 230.0;
            TreeBaseY = workArea.Bottom - 76.0;

            _inspector = new PolaroidInspectorPopup(
                SavePersistentState,
                RemovePolaroid,
                PromptOpenPhotoDialog);

            _surface.OnDraw = RenderOverlay;
            Content = _surface;

            LoadPersistentState();

            SourceInitialized += OnSourceInit;
            Closed += OnWindowClosed;

            MouseLeftButtonDown += OnLeftDown;
            MouseMove += OnMouseMoved;
            MouseLeftButtonUp += OnLeftUp;
            MouseRightButtonDown += OnRightDown;
            MouseRightButtonUp += OnRightUp;
            MouseWheel += OnWheel;
            KeyDown += OnKeyPressed;

            DragEnter += OnOleDragEnterOrOver;
            DragOver += OnOleDragEnterOrOver;
            DragLeave += OnOleDragLeave;
            Drop += OnOleDrop;
        }

        private void OnSourceInit(object sender, EventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            Win32Interop.HideFromAltTab(hwnd);

            // Drop 3 cheerful welcome ornaments shortly after launch so user immediately sees them floating down!
            SpawnFallingOrnament(-90);
            SpawnFallingOrnament(-195);
            SpawnFallingOrnament(-300);

            ShowToast("🎄 把任意图片拖到圣诞树上秒变拍立得 · 抓住飘落挂饰拖上树装饰！");

            _clock.Start();
            _lastTime = 0;
            CompositionTarget.Rendering += OnFrameTick;
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            CompositionTarget.Rendering -= OnFrameTick;
            SavePersistentState();
            try { _inspector.Close(); } catch { }
        }

        public void ShowToast(string message, double durationSec = 3.2)
        {
            _toastText = message;
            _toastTimer = durationSec;
        }

        private OrnamentKind NextShuffledOrnamentKind()
        {
            if (_ornamentBag.Count == 0 || _ornamentBagCursor >= _ornamentBag.Count)
            {
                _ornamentBag.Clear();
                for (int i = 0; i < 12; i++) _ornamentBag.Add((OrnamentKind)i);
                for (int i = _ornamentBag.Count - 1; i > 0; i--)
                {
                    int j = _rng.Next(i + 1);
                    OrnamentKind tmp = _ornamentBag[i];
                    _ornamentBag[i] = _ornamentBag[j];
                    _ornamentBag[j] = tmp;
                }
                _ornamentBagCursor = 0;
            }
            return _ornamentBag[_ornamentBagCursor++];
        }

        public OrnamentItem SpawnFallingOrnament(double startY = -28.0)
        {
            // Limit simultaneous unhung ornaments so desktop stays clean and performant
            int unhungCount = 0;
            for (int i = 0; i < Ornaments.Count; i++)
            {
                if (Ornaments[i].State == OrnamentState.Falling || Ornaments[i].State == OrnamentState.RestingOnSnow)
                    unhungCount++;
            }
            if (unhungCount >= 10)
            {
                for (int i = 0; i < Ornaments.Count; i++)
                {
                    if (Ornaments[i].State == OrnamentState.RestingOnSnow)
                    {
                        Ornaments.RemoveAt(i);
                        break;
                    }
                }
            }

            double spread = Math.Max(145.0, Tree3DRenderer.BaseTreeRadius * PetScale * 1.38);
            double minX = Math.Max(48.0, TreeCenterX - spread);
            double maxX = Math.Min(Width - 48.0, TreeCenterX + spread);

            OrnamentItem orn = new OrnamentItem();
            orn.Id = Guid.NewGuid().ToString("N");
            orn.Kind = NextShuffledOrnamentKind();
            orn.State = OrnamentState.Falling;
            orn.ScreenX = minX + _rng.NextDouble() * Math.Max(20.0, maxX - minX);
            orn.ScreenY = startY;
            orn.VelY = 44.0 + _rng.NextDouble() * 24.0;
            orn.SwayPhase = _rng.NextDouble() * Math.PI * 2.0;
            orn.HasParachute = true;
            orn.ScalePop = 1.0;
            Ornaments.Add(orn);
            return orn;
        }

        public void SummonOrnamentShower(int count = 4)
        {
            for (int i = 0; i < count; i++)
            {
                SpawnFallingOrnament(-24.0 - i * 68.0);
            }
            Sound.PlayPickupPop();
            ShowToast(string.Format("🎁 已掉落 {0} 枚圣诞装饰品，快抓住拖到圣诞树上吧！", count));
        }

        public void SpawnSparkleBurst(double x, double y, int count, Color primary, Color secondary)
        {
            for (int i = 0; i < count; i++)
            {
                double a = _rng.NextDouble() * Math.PI * 2.0;
                double spd = 35.0 + _rng.NextDouble() * 135.0;
                SparkleParticle sp = new SparkleParticle();
                sp.X = x;
                sp.Y = y;
                sp.Vx = Math.Cos(a) * spd;
                sp.Vy = Math.Sin(a) * spd - 25.0;
                sp.MaxLife = 0.45 + _rng.NextDouble() * 0.45;
                sp.Life = sp.MaxLife;
                sp.Size = 2.4 + _rng.NextDouble() * 3.8;
                sp.Color = (i % 2 == 0) ? primary : secondary;
                Sparkles.Add(sp);
            }
        }

        private void OnFrameTick(object sender, EventArgs e)
        {
            double now = _clock.Elapsed.TotalSeconds;
            double dt = Math.Min(0.05, Math.Max(0.001, now - _lastTime));
            _lastTime = now;

            if (_toastTimer > 0) _toastTimer -= dt;
            if (_hoverKeepAliveTimer > 0)
            {
                _hoverKeepAliveTimer -= dt;
                if (_hoverKeepAliveTimer <= 0 && !_isRotatingTree && !_isMovingTreeBase && _draggingOrnament == null && _draggingPolaroid == null)
                {
                    _isTreeHovered = false;
                }
            }

            // 1. Update 3D Tree Rotation & Angular Inertia
            if (!_isRotatingTree)
            {
                double autoSpd = (AutoRotate && !_isFileDragOverTree && _draggingPolaroid == null && _draggingOrnament == null) ? 0.24 : 0.0;
                _rotY += autoSpd * dt + _rotVelY * dt;
                _rotVelY *= Math.Exp(-4.2 * dt);
            }

            // 2. Periodic Falling Ornament Spawner
            if (DropMode != DropRateMode.Paused)
            {
                _dropSpawnTimer -= dt;
                if (_dropSpawnTimer <= 0)
                {
                    SpawnFallingOrnament(-30.0);
                    double baseInterval = (DropMode == DropRateMode.Lively) ? 4.8 : 9.6;
                    _dropSpawnTimer = baseInterval + _rng.NextDouble() * 2.6;
                }
            }

            // 3. Step Polaroid Development Flash & Harmonic Pendulum Sway
            for (int i = 0; i < Polaroids.Count; i++)
            {
                PolaroidItem pol = Polaroids[i];
                if (pol.DevelopProgress < 1.0)
                {
                    pol.DevelopProgress = Math.Min(1.0, pol.DevelopProgress + dt * 1.55);
                }
                pol.ScalePop += (1.0 - pol.ScalePop) * Math.Min(1.0, dt * 10.0);
                pol.PendulumVel += (-26.0 * pol.PendulumAngle - 3.6 * pol.PendulumVel - _rotVelY * 0.22) * dt;
                pol.PendulumAngle = Math.Max(-0.48, Math.Min(0.48, pol.PendulumAngle + pol.PendulumVel * dt));
            }

            // 4. Step Ornaments (Falling -> Snowbank Landing -> Hung Pendulum)
            double groundY = Math.Min(SystemParameters.WorkArea.Bottom - 54.0, TreeBaseY + 2.0 * PetScale);
            for (int i = Ornaments.Count - 1; i >= 0; i--)
            {
                OrnamentItem orn = Ornaments[i];
                orn.ScalePop += (1.0 - orn.ScalePop) * Math.Min(1.0, dt * 11.0);

                if (orn.State == OrnamentState.Falling)
                {
                    orn.ScreenY += orn.VelY * dt;
                    orn.ScreenX += Math.Sin(now * 1.7 + orn.SwayPhase) * 22.0 * dt;
                    if (orn.ScreenY >= groundY)
                    {
                        orn.ScreenY = groundY;
                        orn.State = OrnamentState.RestingOnSnow;
                        orn.HasParachute = false;
                        orn.RestAge = 0;
                        orn.ScalePop = 1.25;
                        SpawnSparkleBurst(orn.ScreenX, orn.ScreenY - 6, 7, Colors.White, Color.FromRgb(255, 224, 142));
                    }
                }
                else if (orn.State == OrnamentState.RestingOnSnow)
                {
                    orn.RestAge += dt;
                    orn.PendulumAngle = Math.Sin(now * 1.5 + orn.SwayPhase) * 0.06;
                    if (orn.RestAge > 34.0)
                    {
                        Ornaments.RemoveAt(i);
                    }
                }
                else if (orn.State == OrnamentState.HungOnTree)
                {
                    orn.PendulumVel += (-28.0 * orn.PendulumAngle - 3.8 * orn.PendulumVel - _rotVelY * 0.25) * dt;
                    orn.PendulumAngle = Math.Max(-0.52, Math.Min(0.52, orn.PendulumAngle + orn.PendulumVel * dt));
                }
            }

            // 5. Step Celebration Sparkles
            for (int i = Sparkles.Count - 1; i >= 0; i--)
            {
                SparkleParticle sp = Sparkles[i];
                sp.Life -= dt;
                if (sp.Life <= 0)
                {
                    Sparkles.RemoveAt(i);
                    continue;
                }
                sp.X += sp.Vx * dt;
                sp.Y += sp.Vy * dt;
                sp.Vx *= Math.Exp(-2.5 * dt);
                sp.Vy += 140.0 * dt;
            }

            _surface.InvalidateVisual();
        }

        private void RenderOverlay(DrawingContext dc)
        {
            double now = _clock.Elapsed.TotalSeconds;
            ThemePalette theme = ThemeCatalog.Themes[(int)CurrentTheme % ThemeCatalog.Themes.Length];

            _renderer.RenderTreeScene(
                dc,
                TreeCenterX,
                TreeBaseY,
                PetScale,
                _rotY,
                now,
                theme,
                CurrentTopper,
                Polaroids,
                Ornaments,
                _hoveredPolaroid,
                _hoveredOrnament,
                _isTreeHovered || _isFileDragOverTree,
                _isFileDragOverTree,
                _fileDragPoint,
                Sparkles,
                _dockHits,
                out _basePedestalRect,
                out _topperRect);

            if (_toastTimer > 0 && !string.IsNullOrEmpty(_toastText))
            {
                double fade = Math.Min(1.0, _toastTimer * 2.5);
                dc.PushOpacity(fade);
                double topY = Math.Max(28.0, TreeBaseY - Tree3DRenderer.BaseTreeHeight * PetScale - 56.0 * PetScale);
                Tree3DRenderer.DrawFloatingPill(
                    dc,
                    new Point(TreeCenterX, topY),
                    _toastText,
                    Color.FromArgb(228, 16, 26, 22),
                    Color.FromRgb(255, 236, 172));
                dc.Pop();
            }
        }

        // ==================== OLE OS File Drag-and-Drop -> Polaroids on Tree ====================

        private static bool ExtractDroppedImageFiles(IDataObject data, List<string> outFiles)
        {
            outFiles.Clear();
            if (data == null) return false;

            if (data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] paths = data.GetData(DataFormats.FileDrop) as string[];
                if (paths != null)
                {
                    for (int i = 0; i < paths.Length; i++)
                    {
                        string p = paths[i];
                        if (string.IsNullOrEmpty(p)) continue;
                        if (File.Exists(p) && IsSupportedImagePath(p))
                        {
                            outFiles.Add(p);
                        }
                        else if (Directory.Exists(p))
                        {
                            string[] subFiles = Directory.GetFiles(p);
                            for (int k = 0; k < subFiles.Length && outFiles.Count < 16; k++)
                            {
                                if (IsSupportedImagePath(subFiles[k]))
                                    outFiles.Add(subFiles[k]);
                            }
                        }
                    }
                }
            }
            return outFiles.Count > 0;
        }

        private static bool IsSupportedImagePath(string path)
        {
            string ext = Path.GetExtension(path);
            if (string.IsNullOrEmpty(ext)) return false;
            ext = ext.ToLowerInvariant();
            for (int i = 0; i < SupportedImageExts.Length; i++)
            {
                if (SupportedImageExts[i] == ext) return true;
            }
            return false;
        }

        private void OnOleDragEnterOrOver(object sender, DragEventArgs e)
        {
            List<string> files = new List<string>();
            bool hasImage = ExtractDroppedImageFiles(e.Data, files) || e.Data.GetDataPresent(DataFormats.Bitmap);
            if (hasImage)
            {
                e.Effects = DragDropEffects.Copy;
                _isFileDragOverTree = true;
                _fileDragPoint = e.GetPosition(this);
                _isTreeHovered = true;
                _hoverKeepAliveTimer = 2.0;
            }
            else
            {
                e.Effects = DragDropEffects.None;
                _isFileDragOverTree = false;
            }
            e.Handled = true;
        }

        private void OnOleDragLeave(object sender, DragEventArgs e)
        {
            _isFileDragOverTree = false;
            e.Handled = true;
        }

        private void OnOleDrop(object sender, DragEventArgs e)
        {
            _isFileDragOverTree = false;
            Point dropPt = e.GetPosition(this);

            List<string> files = new List<string>();
            if (ExtractDroppedImageFiles(e.Data, files))
            {
                int added = HangPhotoFilesAtScreenPoint(files.ToArray(), dropPt);
                if (added > 0)
                {
                    e.Handled = true;
                    return;
                }
            }

            if (e.Data.GetDataPresent(DataFormats.Bitmap))
            {
                BitmapSource bmp = e.Data.GetData(DataFormats.Bitmap) as BitmapSource;
                if (bmp != null)
                {
                    HangBitmapAtScreenPoint(bmp, "冬日限定回忆 ♥", dropPt);
                    e.Handled = true;
                    return;
                }
            }
        }

        public int HangPhotoFilesAtScreenPoint(string[] filePaths, Point dropPt)
        {
            if (filePaths == null || filePaths.Length == 0) return 0;

            double baseHNorm, baseFrontAngle;
            if (!Tree3DRenderer.HitTestTreeCone(dropPt, TreeCenterX, TreeBaseY, PetScale, 90.0 * PetScale, out baseHNorm, out baseFrontAngle))
            {
                baseHNorm = 0.48;
                baseFrontAngle = 0.0;
            }
            baseHNorm = Math.Max(0.16, Math.Min(0.75, baseHNorm));

            int addedCount = 0;
            int limit = Math.Min(filePaths.Length, 12);
            for (int i = 0; i < limit; i++)
            {
                string savedName = null;
                ImageSource img = null;
                try
                {
                    img = Storage.ImportAndCachePhoto(filePaths[i], out savedName);
                }
                catch { }
                if (img == null) continue;

                double hNorm = baseHNorm;
                double frontOffset = baseFrontAngle;
                if (i > 0)
                {
                    // Multi-photo spiral fan across nearby branches so photos never pile on the exact same pixel
                    hNorm = 0.18 + ((baseHNorm - 0.18 + i * 0.145) % 0.56);
                    frontOffset = ((i % 2 == 1) ? 1 : -1) * (0.35 + (i % 3) * 0.34);
                }

                PolaroidItem pol = new PolaroidItem();
                pol.Id = Guid.NewGuid().ToString("N");
                pol.SavedFileName = savedName;
                pol.PhotoImage = img;
                pol.Caption = FormatCleanCaption(Path.GetFileNameWithoutExtension(filePaths[i]), Polaroids.Count + 1);
                pol.HNorm = hNorm;
                pol.Theta = NormalizeAngle(frontOffset - _rotY);
                pol.TiltBias = (_rng.NextDouble() - 0.5) * 0.15;
                pol.DevelopProgress = 0.0; // Triggers authentic Polaroid chemical white-flash development!
                pol.PendulumAngle = (i % 2 == 0 ? 0.28 : -0.28);
                pol.PendulumVel = 0.0;
                pol.ScalePop = 1.34;
                Polaroids.Add(pol);
                addedCount++;
            }

            if (addedCount > 0)
            {
                Sound.PlayPolaroidShutter();
                ThemePalette theme = ThemeCatalog.Themes[(int)CurrentTheme % ThemeCatalog.Themes.Length];
                SpawnSparkleBurst(dropPt.X, dropPt.Y, 22, theme.AccentPrimary, Colors.White);
                SavePersistentState();
                ShowToast(addedCount == 1
                    ? "📸 咔嚓！拍立得已挂上圣诞树（单击相纸可放大/写寄语，按住可挪树枝）"
                    : string.Format("📸 咔嚓！已连挂 {0} 张拍立得相纸到圣诞树上", addedCount));
            }
            return addedCount;
        }

        public PolaroidItem HangBitmapAtScreenPoint(BitmapSource bmp, string caption, Point dropPt)
        {
            string savedName;
            ImageSource img = Storage.ImportBitmapSource(bmp, out savedName);
            if (img == null) return null;

            double hNorm, frontAngle;
            if (!Tree3DRenderer.HitTestTreeCone(dropPt, TreeCenterX, TreeBaseY, PetScale, 90.0 * PetScale, out hNorm, out frontAngle))
            {
                hNorm = 0.48;
                frontAngle = 0.0;
            }

            PolaroidItem pol = new PolaroidItem();
            pol.Id = Guid.NewGuid().ToString("N");
            pol.SavedFileName = savedName;
            pol.PhotoImage = img;
            pol.Caption = caption;
            pol.HNorm = Math.Max(0.16, Math.Min(0.86, hNorm));
            pol.Theta = NormalizeAngle(frontAngle - _rotY);
            pol.TiltBias = (_rng.NextDouble() - 0.5) * 0.15;
            pol.DevelopProgress = 0.0;
            pol.PendulumAngle = 0.25;
            pol.ScalePop = 1.34;
            Polaroids.Add(pol);

            Sound.PlayPolaroidShutter();
            SpawnSparkleBurst(dropPt.X, dropPt.Y, 20, Color.FromRgb(255, 224, 138), Colors.White);
            SavePersistentState();
            ShowToast("📸 已粘贴拍立得相纸到圣诞树上！");
            return pol;
        }

        private static string FormatCleanCaption(string rawName, int seq)
        {
            if (string.IsNullOrEmpty(rawName)) return string.Format("冬日记忆 #{0} ♥", seq);
            string trimmed = rawName.Trim();
            string lower = trimmed.ToLowerInvariant();
            if (lower.StartsWith("微信图片") || lower.StartsWith("mmexport") || lower.StartsWith("img_") ||
                lower.StartsWith("dsc") || lower.StartsWith("screenshot"))
            {
                return DateTime.Now.ToString("MM.dd") + " · 圣诞记忆 ♥";
            }
            // Strip leading numbering prefix like "01_" / "05_" and verbose suffix words for cleaner Polaroid look
            int idx = 0;
            while (idx < trimmed.Length && char.IsDigit(trimmed[idx])) idx++;
            if (idx > 0 && idx < trimmed.Length && (trimmed[idx] == '_' || trimmed[idx] == '-' || trimmed[idx] == '.' || trimmed[idx] == ' '))
            {
                trimmed = trimmed.Substring(idx + 1).Trim();
            }
            trimmed = trimmed.Replace("第一视角手持自拍", "").Replace("随手自拍", "").Replace("随手拍", "").Replace("贴脸自拍", "").Replace("夜景自拍", "").Replace("自拍", "").Replace("_", " · ").Trim(' ', '·');
            if (string.IsNullOrEmpty(trimmed) || trimmed.Length > 20)
            {
                return DateTime.Now.ToString("MM.dd") + " · 圣诞记忆 ♥";
            }
            return trimmed;
        }

        public void PromptOpenPhotoDialog()
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Title = "选择要挂上圣诞树的照片（支持多选，也可以直接从桌面拖照片到树上！）";
            dlg.Filter = "图片文件 (*.jpg;*.jpeg;*.png;*.webp;*.bmp;*.gif)|*.jpg;*.jpeg;*.png;*.webp;*.bmp;*.gif|所有文件 (*.*)|*.*";
            dlg.Multiselect = true;
            if (dlg.ShowDialog() == true && dlg.FileNames != null && dlg.FileNames.Length > 0)
            {
                Point defaultPt = new Point(TreeCenterX, TreeBaseY - Tree3DRenderer.BaseTreeHeight * PetScale * 0.48);
                HangPhotoFilesAtScreenPoint(dlg.FileNames, defaultPt);
            }
        }

        public void RemovePolaroid(PolaroidItem item)
        {
            if (item == null) return;
            if (Polaroids.Remove(item))
            {
                SavePersistentState();
                ShowToast("📌 已从圣诞树取下该张拍立得");
            }
        }

        // ==================== Mouse & Keyboard Direct Manipulation ====================

        private MiniDockButtonHit? HitTestDock(Point pt)
        {
            for (int i = 0; i < _dockHits.Count; i++)
            {
                if (_dockHits[i].Bounds.Contains(pt)) return _dockHits[i];
            }
            return null;
        }

        private OrnamentItem HitTestOrnament(Point pt, bool unhungPriority)
        {
            // First check unhung (falling / snowbank) ornaments so catching falling items always wins!
            if (unhungPriority)
            {
                for (int i = Ornaments.Count - 1; i >= 0; i--)
                {
                    OrnamentItem o = Ornaments[i];
                    if (o.State != OrnamentState.HungOnTree && !o.LastScreenRect.IsEmpty && o.LastScreenRect.Contains(pt))
                        return o;
                }
            }
            // Then check front-facing hung ornaments (closest depth first)
            OrnamentItem best = null;
            double bestDepth = double.MaxValue;
            for (int i = 0; i < Ornaments.Count; i++)
            {
                OrnamentItem o = Ornaments[i];
                if (!o.LastScreenRect.IsEmpty && o.LastScreenRect.Contains(pt))
                {
                    if (o.LastDepth < bestDepth)
                    {
                        bestDepth = o.LastDepth;
                        best = o;
                    }
                }
            }
            return best;
        }

        private PolaroidItem HitTestPolaroid(Point pt)
        {
            PolaroidItem best = null;
            double bestDepth = double.MaxValue;
            for (int i = 0; i < Polaroids.Count; i++)
            {
                PolaroidItem p = Polaroids[i];
                if (!p.LastScreenRect.IsEmpty && p.LastScreenRect.Contains(pt))
                {
                    if (p.LastDepth < bestDepth)
                    {
                        bestDepth = p.LastDepth;
                        best = p;
                    }
                }
            }
            return best;
        }

        private void OnLeftDown(object sender, MouseButtonEventArgs e)
        {
            Point pt = e.GetPosition(this);
            _mouseDownPt = pt;
            _lastMousePt = pt;
            _dragDistanceMoved = 0;
            _isTreeHovered = true;
            _hoverKeepAliveTimer = 3.0;

            // 1. Mini dock buttons
            MiniDockButtonHit? dockBtn = HitTestDock(pt);
            if (dockBtn.HasValue)
            {
                ExecuteDockAction(dockBtn.Value.ActionId);
                e.Handled = true;
                return;
            }

            // 2. Unhung (falling or snowbank) ornament -> Catch & drag onto tree!
            for (int i = Ornaments.Count - 1; i >= 0; i--)
            {
                OrnamentItem o = Ornaments[i];
                if (o.State != OrnamentState.HungOnTree && !o.LastScreenRect.IsEmpty && o.LastScreenRect.Contains(pt))
                {
                    _draggingOrnament = o;
                    o.State = OrnamentState.Dragging;
                    o.HasParachute = false;
                    o.ScreenX = pt.X;
                    o.ScreenY = pt.Y;
                    o.ScalePop = 1.25;
                    Sound.PlayPickupPop();
                    CaptureMouse();
                    e.Handled = true;
                    return;
                }
            }

            // 3. Polaroid photo card on tree (click to zoom/edit caption, drag to move branch)
            PolaroidItem hitPol = HitTestPolaroid(pt);
            if (hitPol != null)
            {
                _draggingPolaroid = hitPol;
                CaptureMouse();
                e.Handled = true;
                return;
            }

            // 4. Already-hung ornament on tree (drag to reposition or pull off)
            OrnamentItem hitHungOrn = HitTestOrnament(pt, false);
            if (hitHungOrn != null)
            {
                _draggingOrnament = hitHungOrn;
                CaptureMouse();
                e.Handled = true;
                return;
            }

            // 5. Crown topper star/heart toggle
            if (!_topperRect.IsEmpty && _topperRect.Contains(pt))
            {
                CurrentTopper = (CurrentTopper == TopperKind.BethlehemStar) ? TopperKind.GlowingHeart : TopperKind.BethlehemStar;
                Sound.PlayOrnamentHangChime(0.1);
                SpawnSparkleBurst(pt.X, pt.Y, 18, Color.FromRgb(255, 232, 152), Color.FromRgb(255, 132, 168));
                SavePersistentState();
                if (OnConfigChanged != null) OnConfigChanged();
                ShowToast(CurrentTopper == TopperKind.BethlehemStar ? "⭐ 已切换树顶：八芒伯利恒金星" : "💖 已切换树顶：璀璨立体爱心");
                e.Handled = true;
                return;
            }

            // 6. Snowy Base Pedestal (or Alt+Drag) -> Move Desktop Pet anywhere on screen
            bool altHeld = (Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt;
            if (altHeld || (!_basePedestalRect.IsEmpty && _basePedestalRect.Contains(pt)))
            {
                _isMovingTreeBase = true;
                _moveBaseOffset = new Vector(TreeCenterX - pt.X, TreeBaseY - pt.Y);
                CaptureMouse();
                e.Handled = true;
                return;
            }

            // 7. Tree foliage -> 360° 3D Rotation
            double dummyH, dummyA;
            if (Tree3DRenderer.HitTestTreeCone(pt, TreeCenterX, TreeBaseY, PetScale, 28.0 * PetScale, out dummyH, out dummyA))
            {
                _isRotatingTree = true;
                _rotVelY = 0;
                CaptureMouse();
                e.Handled = true;
            }
        }

        private void OnMouseMoved(object sender, MouseEventArgs e)
        {
            Point pt = e.GetPosition(this);
            double dx = pt.X - _lastMousePt.X;
            double dy = pt.Y - _lastMousePt.Y;
            _dragDistanceMoved += Math.Abs(dx) + Math.Abs(dy);
            _lastMousePt = pt;

            _isTreeHovered = true;
            _hoverKeepAliveTimer = 2.6;

            if (_draggingOrnament != null)
            {
                if (_draggingOrnament.State == OrnamentState.HungOnTree && _dragDistanceMoved > 7.0)
                {
                    _draggingOrnament.State = OrnamentState.Dragging;
                    Sound.PlayPickupPop();
                }
                if (_draggingOrnament.State == OrnamentState.Dragging)
                {
                    _draggingOrnament.ScreenX = pt.X;
                    _draggingOrnament.ScreenY = pt.Y;
                }
                return;
            }

            if (_draggingPolaroid != null)
            {
                if (!_draggingPolaroid.IsDragging && _dragDistanceMoved > 8.0)
                {
                    _draggingPolaroid.IsDragging = true;
                    Sound.PlayPickupPop();
                }
                if (_draggingPolaroid.IsDragging)
                {
                    _draggingPolaroid.DragScreenPos = pt;
                }
                return;
            }

            if (_isMovingTreeBase)
            {
                if (e.LeftButton != MouseButtonState.Pressed && e.RightButton != MouseButtonState.Pressed)
                {
                    _isMovingTreeBase = false;
                    ReleaseMouseCapture();
                    return;
                }
                TreeCenterX = Math.Max(95.0, Math.Min(Width - 95.0, pt.X + _moveBaseOffset.X));
                TreeBaseY = Math.Max(180.0, Math.Min(Height - 24.0, pt.Y + _moveBaseOffset.Y));
                return;
            }

            if (_isRotatingTree)
            {
                _rotY += dx * 0.013;
                _rotVelY = dx * 0.36;
                return;
            }

            // Hover detection for cursor & gentle visual magnification
            _hoveredOrnament = HitTestOrnament(pt, true);
            _hoveredPolaroid = (_hoveredOrnament == null) ? HitTestPolaroid(pt) : null;
            MiniDockButtonHit? dockHit = HitTestDock(pt);

            if (_hoveredOrnament != null || _hoveredPolaroid != null || dockHit.HasValue || (!_topperRect.IsEmpty && _topperRect.Contains(pt)))
                Cursor = Cursors.Hand;
            else if (!_basePedestalRect.IsEmpty && _basePedestalRect.Contains(pt))
                Cursor = Cursors.SizeAll;
            else
                Cursor = Cursors.Arrow;
        }

        private void OnLeftUp(object sender, MouseButtonEventArgs e)
        {
            Point pt = e.GetPosition(this);

            if (_draggingOrnament != null)
            {
                OrnamentItem orn = _draggingOrnament;
                _draggingOrnament = null;
                ReleaseMouseCapture();

                if (orn.State == OrnamentState.Dragging)
                {
                    double hNorm, frontAngle;
                    if (Tree3DRenderer.HitTestTreeCone(pt, TreeCenterX, TreeBaseY, PetScale, 26.0 * PetScale, out hNorm, out frontAngle))
                    {
                        HangOrnamentAtSlot(orn, hNorm, NormalizeAngle(frontAngle - _rotY), pt);
                    }
                    else
                    {
                        // Dropped outside the tree -> softly parachute back down onto the snow!
                        orn.State = OrnamentState.Falling;
                        orn.HasParachute = true;
                        orn.VelY = 48.0;
                    }
                }
                return;
            }

            if (_draggingPolaroid != null)
            {
                PolaroidItem pol = _draggingPolaroid;
                _draggingPolaroid = null;
                ReleaseMouseCapture();

                if (pol.IsDragging)
                {
                    pol.IsDragging = false;
                    double hNorm, frontAngle;
                    if (Tree3DRenderer.HitTestTreeCone(pt, TreeCenterX, TreeBaseY, PetScale, 56.0 * PetScale, out hNorm, out frontAngle))
                    {
                        pol.HNorm = Math.Max(0.14, Math.Min(0.76, hNorm));
                        pol.Theta = NormalizeAngle(frontAngle - _rotY);
                        pol.PendulumAngle = 0.24;
                        pol.ScalePop = 1.24;
                        Sound.PlayOrnamentHangChime(pol.HNorm);
                        SpawnSparkleBurst(pt.X, pt.Y, 14, Color.FromRgb(255, 224, 142), Colors.White);
                        SavePersistentState();
                    }
                }
                else if (_dragDistanceMoved <= 8.0)
                {
                    // Single click -> Open tactile Polaroid Zoom & Caption Editor!
                    _inspector.Inspect(pol, pt.X, pt.Y);
                }
                return;
            }

            if (_isMovingTreeBase)
            {
                _isMovingTreeBase = false;
                ReleaseMouseCapture();
                SavePersistentState();
                return;
            }

            if (_isRotatingTree)
            {
                _isRotatingTree = false;
                ReleaseMouseCapture();
            }
        }

        public void HangOrnamentAtSlot(OrnamentItem orn, double hNorm, double theta, Point burstScreenPt)
        {
            orn.State = OrnamentState.HungOnTree;
            orn.HasParachute = false;
            orn.HNorm = Math.Max(0.10, Math.Min(0.91, hNorm));
            orn.Theta = theta;
            orn.PendulumAngle = (_rng.NextDouble() >= 0.5 ? 0.34 : -0.34);
            orn.PendulumVel = 0;
            orn.ScalePop = 1.38;

            Sound.PlayOrnamentHangChime(orn.HNorm);
            ThemePalette theme = ThemeCatalog.Themes[(int)CurrentTheme % ThemeCatalog.Themes.Length];
            SpawnSparkleBurst(burstScreenPt.X, burstScreenPt.Y, 18, theme.AccentPrimary, theme.AccentSecondary);
            SavePersistentState();

            int totalHung = CountHungOrnaments();
            ShowToast(string.Format("✨ 已将「{0}」挂上圣诞树！（已装饰 {1} 件挂饰）", ThemeCatalog.GetOrnamentName(orn.Kind), totalHung));
        }

        public int CountHungOrnaments()
        {
            int c = 0;
            for (int i = 0; i < Ornaments.Count; i++)
            {
                if (Ornaments[i].State == OrnamentState.HungOnTree) c++;
            }
            return c;
        }

        private void OnRightDown(object sender, MouseButtonEventArgs e)
        {
            Point pt = e.GetPosition(this);
            _mouseDownPt = pt;
            _lastMousePt = pt;
            _dragDistanceMoved = 0;

            // Right-click on a hung ornament quickly unhooks it; right-drag on tree moves the whole desktop pet!
            OrnamentItem hitOrn = HitTestOrnament(pt, false);
            if (hitOrn != null && hitOrn.State == OrnamentState.HungOnTree)
            {
                Ornaments.Remove(hitOrn);
                Sound.PlayPickupPop();
                SpawnSparkleBurst(pt.X, pt.Y, 10, Colors.White, Color.FromRgb(255, 200, 130));
                SavePersistentState();
                ShowToast(string.Format("已取下挂饰「{0}」", ThemeCatalog.GetOrnamentName(hitOrn.Kind)));
                e.Handled = true;
                return;
            }

            PolaroidItem hitPol = HitTestPolaroid(pt);
            if (hitPol != null)
            {
                _inspector.Inspect(hitPol, pt.X, pt.Y);
                e.Handled = true;
                return;
            }

            _isMovingTreeBase = true;
            _moveBaseOffset = new Vector(TreeCenterX - pt.X, TreeBaseY - pt.Y);
            CaptureMouse();
            e.Handled = true;
        }

        private void OnRightUp(object sender, MouseButtonEventArgs e)
        {
            if (_isMovingTreeBase)
            {
                _isMovingTreeBase = false;
                ReleaseMouseCapture();
                SavePersistentState();
                e.Handled = true;
            }
        }

        private void OnWheel(object sender, MouseWheelEventArgs e)
        {
            double delta = e.Delta > 0 ? 0.08 : -0.08;
            SetPetScale(Math.Max(0.65, Math.Min(1.75, PetScale + delta)));
            e.Handled = true;
        }

        private void OnKeyPressed(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.V && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                TryPasteFromClipboard();
                e.Handled = true;
            }
        }

        public void TryPasteFromClipboard()
        {
            Point targetPt = new Point(TreeCenterX, TreeBaseY - Tree3DRenderer.BaseTreeHeight * PetScale * 0.48);
            if (Clipboard.ContainsFileDropList())
            {
                StringCollection sc = Clipboard.GetFileDropList();
                List<string> valid = new List<string>();
                foreach (string f in sc)
                {
                    if (File.Exists(f) && IsSupportedImagePath(f)) valid.Add(f);
                }
                if (valid.Count > 0)
                {
                    HangPhotoFilesAtScreenPoint(valid.ToArray(), targetPt);
                    return;
                }
            }
            if (Clipboard.ContainsImage())
            {
                BitmapSource bmp = Clipboard.GetImage();
                if (bmp != null)
                {
                    HangBitmapAtScreenPoint(bmp, DateTime.Now.ToString("MM.dd") + " · 剪贴板记忆 ♥", targetPt);
                }
            }
        }

        private void ExecuteDockAction(string actionId)
        {
            switch (actionId)
            {
                case "photo":
                    PromptOpenPhotoDialog();
                    break;
                case "drop":
                    SummonOrnamentShower(4);
                    break;
                case "theme":
                    CycleTheme();
                    break;
                case "music":
                    ToggleMusic();
                    break;
                case "web3d":
                    OpenFullScreenWeb3DEdition();
                    break;
            }
        }

        public void CycleTheme()
        {
            int next = ((int)CurrentTheme + 1) % ThemeCatalog.Themes.Length;
            CurrentTheme = (TreeThemeKind)next;
            Sound.PlayOrnamentHangChime(0.35);
            SavePersistentState();
            if (OnConfigChanged != null) OnConfigChanged();
            ShowToast("🎨 已切换主题：" + ThemeCatalog.Themes[next].Name);
        }

        public void ToggleMusic()
        {
            MusicEnabled = !MusicEnabled;
            Sound.SetMusicState(MusicEnabled, MusicTrackIndex);
            SavePersistentState();
            if (OnConfigChanged != null) OnConfigChanged();
            ShowToast(MusicEnabled
                ? "♪ 八音盒已开启：" + SoundFxEngine.TrackNames[MusicTrackIndex]
                : "🔇 已暂停圣诞八音盒");
        }

        public void SetPetScale(double newScale)
        {
            PetScale = Math.Max(0.65, Math.Min(1.75, newScale));
            SavePersistentState();
            if (OnConfigChanged != null) OnConfigChanged();
            ShowToast(string.Format("🎄 桌宠尺寸：{0}%", (int)Math.Round(PetScale * 100)));
        }

        public void ResetTreePosition()
        {
            Rect workArea = SystemParameters.WorkArea;
            TreeCenterX = workArea.Right - 230.0;
            TreeBaseY = workArea.Bottom - 76.0;
            PetScale = 1.0;
            SavePersistentState();
            if (OnConfigChanged != null) OnConfigChanged();
            ShowToast("📍 已重置圣诞树桌宠到桌面右下角");
        }

        public void ClearAllDecorations()
        {
            Polaroids.Clear();
            Ornaments.Clear();
            SavePersistentState();
            SummonOrnamentShower(3);
            ShowToast("🧹 已清空树上拍立得与挂饰，重新开始装饰吧！");
        }

        public void OpenFullScreenWeb3DEdition()
        {
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string candidate1 = Path.Combine(exeDir, "index.html");
                string candidate2 = Path.GetFullPath(Path.Combine(exeDir, "..", "index.html"));
                string htmlPath = File.Exists(candidate1) ? candidate1 : (File.Exists(candidate2) ? candidate2 : null);

                if (htmlPath != null)
                {
                    // Export latest Polaroids, captions, hung ornaments & theme to desktop_pet_sync.js right before opening HTML!
                    SavePersistentState();
                    ProcessStartInfo psi = new ProcessStartInfo(htmlPath);
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                    ShowToast(Polaroids.Count > 0
                        ? string.Format("🌌 已同步树上 {0} 张拍立得至全屏 3D 圣诞树！", Polaroids.Count)
                        : "🌌 已在浏览器开启全屏 3D 粒子圣诞树展厅！");
                }
                else
                {
                    ShowToast("未找到同目录 index.html 全屏 3D 粒子版文件");
                }
            }
            catch (Exception ex)
            {
                ShowToast("打开全屏版失败: " + ex.Message);
            }
        }

        private static double NormalizeAngle(double a)
        {
            while (a > Math.PI) a -= Math.PI * 2.0;
            while (a < -Math.PI) a += Math.PI * 2.0;
            return a;
        }

        // ==================== Persistent Save / Load ====================

        public void SavePersistentState()
        {
            SavedTreeStateDto dto = new SavedTreeStateDto();
            dto.TreeCenterX = TreeCenterX;
            dto.TreeBaseY = TreeBaseY;
            dto.PetScale = PetScale;
            dto.ThemeIndex = (int)CurrentTheme;
            dto.TopperIndex = (int)CurrentTopper;
            dto.DropRateIndex = (int)DropMode;
            dto.AutoRotate = AutoRotate;
            dto.DesktopSnowEnabled = SnowOverlay.SnowEnabled;
            dto.TopLightsEnabled = SnowOverlay.TopLightsEnabled;
            dto.MusicEnabled = MusicEnabled;
            dto.MusicTrackIndex = MusicTrackIndex;

            dto.Polaroids = new List<SavedPolaroidDto>();
            for (int i = 0; i < Polaroids.Count; i++)
            {
                PolaroidItem p = Polaroids[i];
                SavedPolaroidDto sp = new SavedPolaroidDto();
                sp.Id = p.Id;
                sp.SavedFileName = p.SavedFileName;
                sp.Caption = p.Caption;
                sp.HNorm = p.HNorm;
                sp.Theta = p.Theta;
                sp.TiltBias = p.TiltBias;
                dto.Polaroids.Add(sp);
            }

            dto.HungOrnaments = new List<SavedOrnamentDto>();
            for (int i = 0; i < Ornaments.Count; i++)
            {
                OrnamentItem o = Ornaments[i];
                if (o.State != OrnamentState.HungOnTree) continue;
                SavedOrnamentDto so = new SavedOrnamentDto();
                so.Id = o.Id;
                so.Kind = (int)o.Kind;
                so.HNorm = o.HNorm;
                so.Theta = o.Theta;
                dto.HungOrnaments.Add(so);
            }

            Storage.SaveState(dto);
        }

        private void LoadPersistentState()
        {
            SavedTreeStateDto dto = Storage.LoadState();
            if (dto == null) return;

            Rect screen = new Rect(0, 0, Width, Height);
            if (dto.TreeCenterX >= 60 && dto.TreeCenterX <= screen.Width - 60)
                TreeCenterX = dto.TreeCenterX;
            if (dto.TreeBaseY >= 150 && dto.TreeBaseY <= screen.Height - 10)
                TreeBaseY = dto.TreeBaseY;
            if (dto.PetScale >= 0.60 && dto.PetScale <= 1.85)
                PetScale = dto.PetScale;

            CurrentTheme = (TreeThemeKind)(Math.Max(0, Math.Min(ThemeCatalog.Themes.Length - 1, dto.ThemeIndex)));
            CurrentTopper = (TopperKind)(Math.Max(0, Math.Min(1, dto.TopperIndex)));
            DropMode = (DropRateMode)(Math.Max(0, Math.Min(2, dto.DropRateIndex)));
            AutoRotate = dto.AutoRotate;
            SnowOverlay.SnowEnabled = dto.DesktopSnowEnabled;
            SnowOverlay.TopLightsEnabled = dto.TopLightsEnabled;
            MusicEnabled = dto.MusicEnabled;
            MusicTrackIndex = Math.Max(0, Math.Min(SoundFxEngine.TrackNames.Length - 1, dto.MusicTrackIndex));

            if (MusicEnabled)
            {
                Sound.SetMusicState(true, MusicTrackIndex);
            }

            if (dto.Polaroids != null)
            {
                for (int i = 0; i < dto.Polaroids.Count; i++)
                {
                    SavedPolaroidDto sp = dto.Polaroids[i];
                    ImageSource img = Storage.LoadCachedPhoto(sp.SavedFileName);
                    if (img == null) continue;
                    PolaroidItem p = new PolaroidItem();
                    p.Id = sp.Id ?? Guid.NewGuid().ToString("N");
                    p.SavedFileName = sp.SavedFileName;
                    p.PhotoImage = img;
                    p.Caption = sp.Caption;
                    p.HNorm = Math.Max(0.12, Math.Min(0.90, sp.HNorm));
                    p.Theta = sp.Theta;
                    p.TiltBias = sp.TiltBias;
                    p.DevelopProgress = 1.0;
                    p.ScalePop = 1.0;
                    Polaroids.Add(p);
                }
            }

            if (dto.HungOrnaments != null)
            {
                for (int i = 0; i < dto.HungOrnaments.Count; i++)
                {
                    SavedOrnamentDto so = dto.HungOrnaments[i];
                    OrnamentItem o = new OrnamentItem();
                    o.Id = so.Id ?? Guid.NewGuid().ToString("N");
                    o.Kind = (OrnamentKind)(Math.Max(0, Math.Min(11, so.Kind)));
                    o.State = OrnamentState.HungOnTree;
                    o.HNorm = Math.Max(0.10, Math.Min(0.92, so.HNorm));
                    o.Theta = so.Theta;
                    o.ScalePop = 1.0;
                    Ornaments.Add(o);
                }
            }

            // Immediately refresh desktop_pet_sync.js bridge on startup so open HTML tabs sync right away
            Storage.ExportWeb3DSyncBridge(dto);
        }
    }
}
