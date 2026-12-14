using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace XmasTreePet
{
    public class TrayController : IDisposable
    {
        private NotifyIcon _tray;
        private readonly TreePetWindow _petWin;
        private readonly AmbientSnowWindow _snowWin;
        private readonly System.Windows.Application _app;
        private Icon _icon;
        private IntPtr _hIcon = IntPtr.Zero;

        public TrayController(TreePetWindow petWin, AmbientSnowWindow snowWin, System.Windows.Application app)
        {
            _petWin = petWin;
            _snowWin = snowWin;
            _app = app;

            _icon = CreateChristmasTreeTrayIcon(out _hIcon);
            _tray = new NotifyIcon();
            _tray.Icon = _icon;
            _tray.Text = "拍立得圣诞树桌宠 (拖图片上树挂拍立得 · 右键菜单)";
            _tray.Visible = true;
            _tray.ContextMenuStrip = BuildMenu();
            _tray.DoubleClick += delegate { _petWin.SummonOrnamentShower(4); };

            _petWin.OnConfigChanged = RebuildMenu;
        }

        public void ShowWelcomeTip()
        {
            if (_tray == null) return;
            _tray.ShowBalloonTip(
                4200,
                "🎄 拍立得装饰圣诞树桌宠已启动",
                "直接把电脑里的图片拖到圣诞树上秒变拍立得挂件！抓住空中随机飘落的圣诞装饰品也能挂上树装饰～",
                ToolTipIcon.Info);
        }

        private void RebuildMenu()
        {
            if (_tray == null) return;
            ContextMenuStrip old = _tray.ContextMenuStrip;
            _tray.ContextMenuStrip = BuildMenu();
            if (old != null) old.Dispose();
        }

        private ContextMenuStrip BuildMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            menu.Items.Add("📷 选择照片挂成拍立得 (也可直接拖图片到树上)", null, delegate { _petWin.PromptOpenPhotoDialog(); });
            menu.Items.Add("📋 粘贴剪贴板图片挂上树 (Ctrl+V)", null, delegate { _petWin.TryPasteFromClipboard(); });
            menu.Items.Add("🎁 立即掉落一波圣诞装饰品 (4枚)", null, delegate { _petWin.SummonOrnamentShower(4); });

            ToolStripMenuItem dropRateMenu = new ToolStripMenuItem("装饰品随机掉落频率");
            AddRadio(dropRateMenu, "高频惊喜 (约每5秒掉落)", _petWin.DropMode == DropRateMode.Lively, delegate
            {
                _petWin.DropMode = DropRateMode.Lively;
                _petWin.SavePersistentState();
            });
            AddRadio(dropRateMenu, "悠闲飘落 (约每10秒掉落)", _petWin.DropMode == DropRateMode.Relaxed, delegate
            {
                _petWin.DropMode = DropRateMode.Relaxed;
                _petWin.SavePersistentState();
            });
            AddRadio(dropRateMenu, "暂停自动掉落", _petWin.DropMode == DropRateMode.Paused, delegate
            {
                _petWin.DropMode = DropRateMode.Paused;
                _petWin.SavePersistentState();
            });
            menu.Items.Add(dropRateMenu);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem themeMenu = new ToolStripMenuItem("圣诞树配色主题 (4款)");
            for (int i = 0; i < ThemeCatalog.Themes.Length; i++)
            {
                int idx = i;
                AddRadio(themeMenu, ThemeCatalog.Themes[i].Name, (int)_petWin.CurrentTheme == idx, delegate
                {
                    _petWin.CurrentTheme = (TreeThemeKind)idx;
                    _petWin.SavePersistentState();
                    _petWin.ShowToast("🎨 已切换主题：" + ThemeCatalog.Themes[idx].Name);
                });
            }
            menu.Items.Add(themeMenu);

            ToolStripMenuItem topperMenu = new ToolStripMenuItem("树顶挂饰切换");
            AddRadio(topperMenu, "⭐ 八芒伯利恒金星", _petWin.CurrentTopper == TopperKind.BethlehemStar, delegate
            {
                _petWin.CurrentTopper = TopperKind.BethlehemStar;
                _petWin.SavePersistentState();
            });
            AddRadio(topperMenu, "💖 璀璨立体红金爱心", _petWin.CurrentTopper == TopperKind.GlowingHeart, delegate
            {
                _petWin.CurrentTopper = TopperKind.GlowingHeart;
                _petWin.SavePersistentState();
            });
            menu.Items.Add(topperMenu);

            ToolStripMenuItem sizeMenu = new ToolStripMenuItem("桌宠尺寸缩放 (也可在树上滚轮缩放)");
            double[] scales = new double[] { 0.75, 1.0, 1.28, 1.55 };
            string[] scaleLabels = new string[] { "精致小号 (75%)", "标准尺寸 (100%)", "醒目大号 (128%)", "豪华巨树 (155%)" };
            for (int i = 0; i < scales.Length; i++)
            {
                double sc = scales[i];
                AddRadio(sizeMenu, scaleLabels[i], Math.Abs(_petWin.PetScale - sc) < 0.10, delegate
                {
                    _petWin.SetPetScale(sc);
                });
            }
            menu.Items.Add(sizeMenu);

            menu.Items.Add(MakeCheck("3D 圣诞树缓慢自转", _petWin.AutoRotate, delegate(bool v)
            {
                _petWin.AutoRotate = v;
                _petWin.SavePersistentState();
            }));

            menu.Items.Add(new ToolStripSeparator());

            menu.Items.Add(MakeCheck("全屏穿透桌面飘雪", _snowWin.SnowEnabled, delegate(bool v)
            {
                _snowWin.SnowEnabled = v;
                _petWin.SavePersistentState();
            }));
            menu.Items.Add(MakeCheck("屏幕顶边呼吸圣诞彩灯", _snowWin.TopLightsEnabled, delegate(bool v)
            {
                _snowWin.TopLightsEnabled = v;
                _petWin.SavePersistentState();
            }));

            ToolStripMenuItem musicToggle = MakeCheck("圣诞八音盒背景音乐", _petWin.MusicEnabled, delegate(bool v)
            {
                _petWin.MusicEnabled = v;
                _petWin.Sound.SetMusicState(v, _petWin.MusicTrackIndex);
                _petWin.SavePersistentState();
            });
            menu.Items.Add(musicToggle);

            ToolStripMenuItem trackMenu = new ToolStripMenuItem("切换八音盒曲目");
            for (int i = 0; i < SoundFxEngine.TrackNames.Length; i++)
            {
                int idx = i;
                AddRadio(trackMenu, SoundFxEngine.TrackNames[i], _petWin.MusicTrackIndex == idx, delegate
                {
                    _petWin.MusicTrackIndex = idx;
                    _petWin.MusicEnabled = true;
                    musicToggle.Checked = true;
                    _petWin.Sound.SetMusicState(true, idx);
                    _petWin.SavePersistentState();
                });
            }
            menu.Items.Add(trackMenu);

            menu.Items.Add(new ToolStripSeparator());

            menu.Items.Add("🌌 打开全屏 3D 粒子极光圣诞树展厅 (网页版)", null, delegate { _petWin.OpenFullScreenWeb3DEdition(); });
            menu.Items.Add("📍 重置桌宠位置到右下角", null, delegate { _petWin.ResetTreePosition(); });
            menu.Items.Add("🧹 清空树上所有拍立得与装饰品", null, delegate { _petWin.ClearAllDecorations(); });

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出圣诞树桌宠", null, delegate
            {
                _petWin.Sound.StopMusic();
                _petWin.Close();
                _snowWin.Close();
                _app.Shutdown();
            });

            return menu;
        }

        private static ToolStripMenuItem MakeCheck(string text, bool initial, Action<bool> onChanged)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.CheckOnClick = true;
            item.Checked = initial;
            item.CheckedChanged += delegate { onChanged(item.Checked); };
            return item;
        }

        private static void AddRadio(ToolStripMenuItem parent, string text, bool initial, Action onSelect)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.Checked = initial;
            item.Click += delegate
            {
                foreach (ToolStripItem sib in parent.DropDownItems)
                {
                    ToolStripMenuItem mi = sib as ToolStripMenuItem;
                    if (mi != null) mi.Checked = false;
                }
                item.Checked = true;
                onSelect();
            };
            parent.DropDownItems.Add(item);
        }

        private static Icon CreateChristmasTreeTrayIcon(out IntPtr outHandle)
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Brush bg = new SolidBrush(Color.FromArgb(20, 48, 34)))
                    g.FillEllipse(bg, 1, 1, 30, 30);

                using (Pen ring = new Pen(Color.FromArgb(242, 204, 112), 1.6f))
                    g.DrawEllipse(ring, 1.5f, 1.5f, 29f, 29f);

                PointF[] treePoly = new PointF[]
                {
                    new PointF(16f, 5f),
                    new PointF(25f, 23f),
                    new PointF(7f, 23f)
                };
                using (Brush treeBrush = new SolidBrush(Color.FromArgb(52, 168, 98)))
                    g.FillPolygon(treeBrush, treePoly);

                using (Brush starBrush = new SolidBrush(Color.FromArgb(255, 224, 112)))
                    g.FillEllipse(starBrush, 13.5f, 3.5f, 5f, 5f);

                using (Brush redDot = new SolidBrush(Color.FromArgb(236, 68, 82)))
                {
                    g.FillEllipse(redDot, 13f, 13f, 3.5f, 3.5f);
                    g.FillEllipse(redDot, 17f, 18f, 3.5f, 3.5f);
                }

                outHandle = bmp.GetHicon();
                return Icon.FromHandle(outHandle);
            }
        }

        public void Dispose()
        {
            if (_tray != null)
            {
                _tray.Visible = false;
                _tray.Dispose();
                _tray = null;
            }
            if (_icon != null)
            {
                _icon.Dispose();
                _icon = null;
            }
            if (_hIcon != IntPtr.Zero)
            {
                Win32Interop.DestroyIcon(_hIcon);
                _hIcon = IntPtr.Zero;
            }
        }
    }
}
