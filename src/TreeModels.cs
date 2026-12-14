using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml;

namespace XmasTreePet
{
    public enum TreeThemeKind
    {
        EmeraldGold = 0,
        ChampagneNight = 1,
        SakuraPink = 2,
        AuroraIce = 3
    }

    public enum TopperKind
    {
        BethlehemStar = 0,
        GlowingHeart = 1
    }

    public enum DropRateMode
    {
        Lively = 0,     // every ~4.5s
        Relaxed = 1,    // every ~9.0s
        Paused = 2
    }

    public enum OrnamentKind
    {
        GoldenBell = 0,
        GingerbreadMan = 1,
        CandyCane = 2,
        RubyBauble = 3,
        VelvetBow = 4,
        Stocking = 5,
        CrystalSnowflake = 6,
        ReindeerCharm = 7,
        GiftBox = 8,
        WishingStar = 9,
        SnowyPinecone = 10,
        HollyWreath = 11
    }

    public enum OrnamentState
    {
        Falling = 0,
        RestingOnSnow = 1,
        Dragging = 2,
        HungOnTree = 3
    }

    public class ThemePalette
    {
        public string Name;
        public Color AuraInner;
        public Color AuraOuter;
        public Color FoliageBack;
        public Color FoliageMid;
        public Color FoliageFront;
        public Color FoliageTip;
        public Color GarlandGold;
        public Color AccentPrimary;
        public Color AccentSecondary;
        public Color[] BulbColors;
    }

    public static class ThemeCatalog
    {
        public static readonly ThemePalette[] Themes = BuildThemes();

        private static ThemePalette[] BuildThemes()
        {
            ThemePalette t0 = new ThemePalette();
            t0.Name = "松绿鎏金 · Classic Fir";
            t0.AuraInner = Color.FromArgb(88, 12, 36, 24);
            t0.AuraOuter = Color.FromArgb(8, 8, 22, 16);
            t0.FoliageBack = Color.FromRgb(15, 58, 38);
            t0.FoliageMid = Color.FromRgb(27, 98, 62);
            t0.FoliageFront = Color.FromRgb(48, 138, 86);
            t0.FoliageTip = Color.FromRgb(186, 232, 198);
            t0.GarlandGold = Color.FromRgb(255, 218, 136);
            t0.AccentPrimary = Color.FromRgb(255, 214, 122);
            t0.AccentSecondary = Color.FromRgb(238, 72, 82);
            t0.BulbColors = new Color[] {
                Color.FromRgb(255, 222, 138),
                Color.FromRgb(255, 92, 98),
                Color.FromRgb(255, 244, 214),
                Color.FromRgb(126, 238, 182),
                Color.FromRgb(255, 172, 88)
            };

            ThemePalette t1 = new ThemePalette();
            t1.Name = "香槟星夜 · Champagne Gold";
            t1.AuraInner = Color.FromArgb(96, 36, 24, 12);
            t1.AuraOuter = Color.FromArgb(8, 20, 14, 8);
            t1.FoliageBack = Color.FromRgb(58, 42, 20);
            t1.FoliageMid = Color.FromRgb(118, 86, 38);
            t1.FoliageFront = Color.FromRgb(192, 146, 72);
            t1.FoliageTip = Color.FromRgb(255, 238, 196);
            t1.GarlandGold = Color.FromRgb(255, 232, 168);
            t1.AccentPrimary = Color.FromRgb(255, 224, 146);
            t1.AccentSecondary = Color.FromRgb(255, 166, 102);
            t1.BulbColors = new Color[] {
                Color.FromRgb(255, 234, 176),
                Color.FromRgb(255, 194, 112),
                Color.FromRgb(255, 250, 236),
                Color.FromRgb(255, 148, 118)
            };

            ThemePalette t2 = new ThemePalette();
            t2.Name = "樱雪玫瑰 · Sakura Rose";
            t2.AuraInner = Color.FromArgb(92, 44, 18, 34);
            t2.AuraOuter = Color.FromArgb(8, 24, 10, 20);
            t2.FoliageBack = Color.FromRgb(68, 28, 52);
            t2.FoliageMid = Color.FromRgb(132, 56, 96);
            t2.FoliageFront = Color.FromRgb(204, 102, 152);
            t2.FoliageTip = Color.FromRgb(255, 226, 242);
            t2.GarlandGold = Color.FromRgb(255, 218, 236);
            t2.AccentPrimary = Color.FromRgb(255, 168, 208);
            t2.AccentSecondary = Color.FromRgb(255, 226, 156);
            t2.BulbColors = new Color[] {
                Color.FromRgb(255, 172, 214),
                Color.FromRgb(255, 238, 246),
                Color.FromRgb(255, 220, 148),
                Color.FromRgb(236, 132, 255)
            };

            ThemePalette t3 = new ThemePalette();
            t3.Name = "极光冰晶 · Aurora Ice";
            t3.AuraInner = Color.FromArgb(92, 12, 32, 48);
            t3.AuraOuter = Color.FromArgb(8, 8, 18, 28);
            t3.FoliageBack = Color.FromRgb(18, 52, 78);
            t3.FoliageMid = Color.FromRgb(34, 98, 138);
            t3.FoliageFront = Color.FromRgb(74, 166, 212);
            t3.FoliageTip = Color.FromRgb(220, 248, 255);
            t3.GarlandGold = Color.FromRgb(182, 242, 255);
            t3.AccentPrimary = Color.FromRgb(142, 232, 255);
            t3.AccentSecondary = Color.FromRgb(186, 162, 255);
            t3.BulbColors = new Color[] {
                Color.FromRgb(156, 238, 255),
                Color.FromRgb(242, 252, 255),
                Color.FromRgb(172, 158, 255),
                Color.FromRgb(126, 255, 218)
            };

            return new ThemePalette[] { t0, t1, t2, t3 };
        }

        public static string GetOrnamentName(OrnamentKind kind)
        {
            switch (kind)
            {
                case OrnamentKind.GoldenBell: return "鎏金铃铛";
                case OrnamentKind.GingerbreadMan: return "微笑姜饼人";
                case OrnamentKind.CandyCane: return "红白拐杖糖";
                case OrnamentKind.RubyBauble: return "绯红琉璃球";
                case OrnamentKind.VelvetBow: return "丝绒蝴蝶结";
                case OrnamentKind.Stocking: return "圣诞珊瑚袜";
                case OrnamentKind.CrystalSnowflake: return "冰晶六角雪花";
                case OrnamentKind.ReindeerCharm: return "红鼻小驯鹿";
                case OrnamentKind.GiftBox: return "鎏金圣诞礼盒";
                case OrnamentKind.WishingStar: return "伯利恒许愿星";
                case OrnamentKind.SnowyPinecone: return "覆雪暖松果";
                case OrnamentKind.HollyWreath: return "冬青浆果花环";
                default: return "圣诞挂饰";
            }
        }
    }

    public class PolaroidItem
    {
        public string Id;
        public string SavedFileName;
        public ImageSource PhotoImage;
        public string Caption;
        public double HNorm;           // 0.12 (near top) .. 0.90 (lower skirt)
        public double Theta;           // radians in tree local space
        public double TiltBias;        // slight organic resting tilt (-0.10 .. +0.10)
        public double DevelopProgress; // 0..1 chemical Polaroid development flash
        public double PendulumAngle;
        public double PendulumVel;
        public double ScalePop;
        public bool IsDragging;
        public Point DragScreenPos;
        public Rect LastScreenRect;
        public double LastDepth;
        public bool IsFrontHemisphere;
    }

    public class OrnamentItem
    {
        public string Id;
        public OrnamentKind Kind;
        public OrnamentState State;

        // Screen coordinates when Falling / RestingOnSnow / Dragging
        public double ScreenX;
        public double ScreenY;
        public double VelX;
        public double VelY;
        public double SwayPhase;
        public double RestAge;
        public bool HasParachute;

        // 3D coordinates when HungOnTree
        public double HNorm;
        public double Theta;
        public double PendulumAngle;
        public double PendulumVel;
        public double ScalePop;

        public Rect LastScreenRect;
        public double LastDepth;
    }

    public class SparkleParticle
    {
        public double X;
        public double Y;
        public double Vx;
        public double Vy;
        public double Life;
        public double MaxLife;
        public double Size;
        public Color Color;
    }

    [DataContract]
    public class SavedPolaroidDto
    {
        [DataMember] public string Id;
        [DataMember] public string SavedFileName;
        [DataMember] public string Caption;
        [DataMember] public double HNorm;
        [DataMember] public double Theta;
        [DataMember] public double TiltBias;
    }

    [DataContract]
    public class SavedOrnamentDto
    {
        [DataMember] public string Id;
        [DataMember] public int Kind;
        [DataMember] public double HNorm;
        [DataMember] public double Theta;
    }

    [DataContract]
    public class SavedTreeStateDto
    {
        [DataMember] public double TreeCenterX;
        [DataMember] public double TreeBaseY;
        [DataMember] public double PetScale;
        [DataMember] public int ThemeIndex;
        [DataMember] public int TopperIndex;
        [DataMember] public int DropRateIndex;
        [DataMember] public bool AutoRotate;
        [DataMember] public bool DesktopSnowEnabled;
        [DataMember] public bool TopLightsEnabled;
        [DataMember] public bool MusicEnabled;
        [DataMember] public int MusicTrackIndex;
        [DataMember] public List<SavedPolaroidDto> Polaroids;
        [DataMember] public List<SavedOrnamentDto> HungOrnaments;
    }

    public class TreeStorage
    {
        private static readonly string[] WebOrnamentIds = new string[]
        {
            "bell", "ginger", "cane", "bauble", "bow", "stocking",
            "snowflake", "reindeer", "gift", "star", "pinecone", "wreath"
        };

        public readonly string BaseDir;
        public readonly string PolaroidDir;
        public readonly string StateFilePath;
        public readonly string WebSyncJsPath;
        private readonly Dictionary<string, string> _jpegDataUrlCache = new Dictionary<string, string>();

        public TreeStorage() : this(null)
        {
        }

        public TreeStorage(string customBaseDir)
        {
            if (!string.IsNullOrEmpty(customBaseDir))
            {
                BaseDir = customBaseDir;
            }
            else
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                BaseDir = Path.Combine(exeDir, "TreeData");
            }
            PolaroidDir = Path.Combine(BaseDir, "polaroids");
            StateFilePath = Path.Combine(BaseDir, "tree_state.xml");
            WebSyncJsPath = Path.Combine(BaseDir, "desktop_pet_sync.js");
            Directory.CreateDirectory(BaseDir);
            Directory.CreateDirectory(PolaroidDir);
        }

        public ImageSource ImportAndCachePhoto(string sourceFilePath, out string savedFileName)
        {
            savedFileName = null;
            if (string.IsNullOrEmpty(sourceFilePath) || !File.Exists(sourceFilePath)) return null;

            byte[] rawBytes = File.ReadAllBytes(sourceFilePath);
            using (MemoryStream ms = new MemoryStream(rawBytes))
            {
                BitmapDecoder decoder = BitmapDecoder.Create(ms, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);
                if (decoder.Frames == null || decoder.Frames.Count == 0) return null;
                BitmapSource frame = decoder.Frames[0];
                return SaveResizedBitmapSource(frame, out savedFileName);
            }
        }

        public ImageSource ImportBitmapSource(BitmapSource frame, out string savedFileName)
        {
            savedFileName = null;
            if (frame == null) return null;
            return SaveResizedBitmapSource(frame, out savedFileName);
        }

        private ImageSource SaveResizedBitmapSource(BitmapSource frame, out string savedFileName)
        {
            int pw = frame.PixelWidth;
            int ph = frame.PixelHeight;
            double maxSide = 480.0;
            double scale = 1.0;
            if (pw > maxSide || ph > maxSide)
            {
                scale = Math.Min(maxSide / Math.Max(1, pw), maxSide / Math.Max(1, ph));
            }

            BitmapSource finalBmp = frame;
            if (scale < 0.999)
            {
                TransformedBitmap tb = new TransformedBitmap(frame, new ScaleTransform(scale, scale));
                tb.Freeze();
                finalBmp = tb;
            }
            else if (finalBmp.CanFreeze)
            {
                finalBmp.Freeze();
            }

            savedFileName = string.Format("polaroid_{0}_{1}.png", DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"), Guid.NewGuid().ToString("N").Substring(0, 6));
            string outPath = Path.Combine(PolaroidDir, savedFileName);
            PngBitmapEncoder enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(finalBmp));
            using (FileStream fs = new FileStream(outPath, FileMode.Create, FileAccess.Write))
            {
                enc.Save(fs);
            }
            return LoadCachedPhoto(savedFileName) ?? finalBmp;
        }

        public ImageSource LoadCachedPhoto(string savedFileName)
        {
            if (string.IsNullOrEmpty(savedFileName)) return null;
            string full = Path.Combine(PolaroidDir, savedFileName);
            if (!File.Exists(full)) return null;
            try
            {
                byte[] bytes = File.ReadAllBytes(full);
                BitmapImage bi = new BitmapImage();
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.StreamSource = ms;
                    bi.EndInit();
                }
                bi.Freeze();
                return bi;
            }
            catch
            {
                return null;
            }
        }

        public void SaveState(SavedTreeStateDto dto)
        {
            try
            {
                DataContractSerializer ser = new DataContractSerializer(typeof(SavedTreeStateDto));
                XmlWriterSettings settings = new XmlWriterSettings();
                settings.Indent = true;
                using (XmlWriter xw = XmlWriter.Create(StateFilePath, settings))
                {
                    ser.WriteObject(xw, dto);
                }
                ExportWeb3DSyncBridge(dto);
            }
            catch { }
        }

        private string GetCachedJpegDataUrl(string savedFileName)
        {
            if (string.IsNullOrEmpty(savedFileName)) return null;
            string cached;
            if (_jpegDataUrlCache.TryGetValue(savedFileName, out cached))
                return cached;

            string full = Path.Combine(PolaroidDir, savedFileName);
            if (!File.Exists(full)) return null;

            try
            {
                byte[] raw = File.ReadAllBytes(full);
                using (MemoryStream msIn = new MemoryStream(raw))
                {
                    BitmapDecoder dec = BitmapDecoder.Create(msIn, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);
                    if (dec.Frames == null || dec.Frames.Count == 0) return null;
                    JpegBitmapEncoder jpg = new JpegBitmapEncoder();
                    jpg.QualityLevel = 88;
                    jpg.Frames.Add(BitmapFrame.Create(dec.Frames[0]));
                    using (MemoryStream msOut = new MemoryStream())
                    {
                        jpg.Save(msOut);
                        string b64 = "data:image/jpeg;base64," + Convert.ToBase64String(msOut.ToArray());
                        _jpegDataUrlCache[savedFileName] = b64;
                        return b64;
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        private static string EscapeJsString(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\r': break;
                    case '\n': sb.Append("\\n"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        public void ExportWeb3DSyncBridge(SavedTreeStateDto dto)
        {
            if (dto == null) return;
            try
            {
                string webTheme = "gold";
                if (dto.ThemeIndex == 2) webTheme = "pink";
                else if (dto.ThemeIndex == 3) webTheme = "cyber";

                string webTopper = (dto.TopperIndex == 1) ? "heart" : "star";

                StringBuilder sig = new StringBuilder();
                sig.Append(webTheme).Append('|').Append(webTopper);

                StringBuilder polJson = new StringBuilder();
                polJson.Append('[');
                int writtenPols = 0;
                if (dto.Polaroids != null)
                {
                    for (int i = 0; i < dto.Polaroids.Count; i++)
                    {
                        SavedPolaroidDto p = dto.Polaroids[i];
                        string dataUrl = GetCachedJpegDataUrl(p.SavedFileName);
                        if (string.IsNullOrEmpty(dataUrl)) continue;

                        if (writtenPols > 0) polJson.Append(',');
                        string hStr = p.HNorm.ToString("F4", CultureInfo.InvariantCulture);
                        string tStr = p.Theta.ToString("F4", CultureInfo.InvariantCulture);
                        string tiltStr = p.TiltBias.ToString("F4", CultureInfo.InvariantCulture);
                        string capEsc = EscapeJsString(p.Caption ?? "");
                        string idEsc = EscapeJsString(p.Id ?? ("p" + i));

                        sig.Append("|P:").Append(idEsc).Append(':').Append(capEsc).Append(':').Append(hStr).Append(':').Append(tStr);

                        polJson.Append("{\"id\":\"").Append(idEsc)
                               .Append("\",\"caption\":\"").Append(capEsc)
                               .Append("\",\"hNorm\":").Append(hStr)
                               .Append(",\"theta\":").Append(tStr)
                               .Append(",\"tilt\":").Append(tiltStr)
                               .Append(",\"dataUrl\":\"").Append(dataUrl)
                               .Append("\"}");
                        writtenPols++;
                    }
                }
                polJson.Append(']');

                StringBuilder ornJson = new StringBuilder();
                ornJson.Append('[');
                int writtenOrns = 0;
                if (dto.HungOrnaments != null)
                {
                    for (int i = 0; i < dto.HungOrnaments.Count; i++)
                    {
                        SavedOrnamentDto o = dto.HungOrnaments[i];
                        int kIdx = Math.Max(0, Math.Min(WebOrnamentIds.Length - 1, o.Kind));
                        string kindId = WebOrnamentIds[kIdx];
                        string hStr = o.HNorm.ToString("F4", CultureInfo.InvariantCulture);
                        string tStr = o.Theta.ToString("F4", CultureInfo.InvariantCulture);
                        string idEsc = EscapeJsString(o.Id ?? ("o" + i));

                        if (writtenOrns > 0) ornJson.Append(',');
                        sig.Append("|O:").Append(idEsc).Append(':').Append(kindId).Append(':').Append(hStr).Append(':').Append(tStr);

                        ornJson.Append("{\"id\":\"").Append(idEsc)
                               .Append("\",\"kindId\":\"").Append(kindId)
                               .Append("\",\"hNorm\":").Append(hStr)
                               .Append(",\"theta\":").Append(tStr)
                               .Append("}");
                        writtenOrns++;
                    }
                }
                ornJson.Append(']');

                StringBuilder js = new StringBuilder(polJson.Length + ornJson.Length + 512);
                js.AppendLine("// Auto-generated by XmasTreePet Desktop Pet for zero-CORS file:/// 3D WebGL sync");
                js.Append("window.__XMAS_DESKTOP_SYNC = {");
                js.Append("\"signature\":\"").Append(EscapeJsString(sig.ToString())).Append("\",");
                js.Append("\"updatedAt\":").Append(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)).Append(',');
                js.Append("\"theme\":\"").Append(webTheme).Append("\",");
                js.Append("\"topper\":\"").Append(webTopper).Append("\",");
                js.Append("\"polaroids\":").Append(polJson.ToString()).Append(',');
                js.Append("\"ornaments\":").Append(ornJson.ToString());
                js.AppendLine("};");
                js.AppendLine("if (typeof window.__applyDesktopPetSync === 'function') { window.__applyDesktopPetSync(window.__XMAS_DESKTOP_SYNC); }");

                string tmpPath = WebSyncJsPath + ".tmp";
                File.WriteAllText(tmpPath, js.ToString(), new UTF8Encoding(false));
                if (File.Exists(WebSyncJsPath)) File.Delete(WebSyncJsPath);
                File.Move(tmpPath, WebSyncJsPath);
            }
            catch { }
        }

        public SavedTreeStateDto LoadState()
        {
            if (!File.Exists(StateFilePath)) return null;
            try
            {
                DataContractSerializer ser = new DataContractSerializer(typeof(SavedTreeStateDto));
                using (FileStream fs = new FileStream(StateFilePath, FileMode.Open, FileAccess.Read))
                {
                    return (SavedTreeStateDto)ser.ReadObject(fs);
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
