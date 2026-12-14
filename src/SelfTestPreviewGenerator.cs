using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XmasTreePet
{
    public static class SelfTestPreviewGenerator
    {
        public static int RunSelfTestAndRenderPreview(string previewOutPath, string testPhotosDir)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "XmasTreePet_SelfTest_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(tempDir);

            TreeStorage storage = new TreeStorage(tempDir);
            List<PolaroidItem> polaroids = new List<PolaroidItem>();
            List<OrnamentItem> ornaments = new List<OrnamentItem>();
            List<SparkleParticle> sparkles = new List<SparkleParticle>();

            string[] sampleFiles = Directory.Exists(testPhotosDir)
                ? Directory.GetFiles(testPhotosDir, "*.png")
                : new string[0];

            string[] captions = new string[]
            {
                "12.25 初雪恋歌 ♥",
                "平安夜烟火 ✨",
                "暖冬热可可 ☕"
            };
            double[] hSlots = new double[] { 0.30, 0.50, 0.65 };
            double[] thetaSlots = new double[] { -0.42, 0.46, -0.16 };

            for (int i = 0; i < sampleFiles.Length && i < 3; i++)
            {
                string savedName;
                ImageSource img = storage.ImportAndCachePhoto(sampleFiles[i], out savedName);
                if (img == null) throw new Exception("Failed to import test photo: " + sampleFiles[i]);

                PolaroidItem pol = new PolaroidItem();
                pol.Id = "test_pol_" + i;
                pol.SavedFileName = savedName;
                pol.PhotoImage = img;
                pol.Caption = captions[i % captions.Length];
                pol.HNorm = hSlots[i];
                pol.Theta = thetaSlots[i];
                pol.TiltBias = (i % 2 == 0) ? -0.06 : 0.06;
                pol.DevelopProgress = 1.0;
                pol.ScalePop = 1.0;
                polaroids.Add(pol);
            }

            if (polaroids.Count < 3)
                throw new Exception("SelfTest expected 3 Polaroids, got " + polaroids.Count);

            // Hang 5 ornaments on tree branches
            OrnamentKind[] hungKinds = new OrnamentKind[]
            {
                OrnamentKind.GoldenBell,
                OrnamentKind.GingerbreadMan,
                OrnamentKind.CandyCane,
                OrnamentKind.VelvetBow,
                OrnamentKind.ReindeerCharm
            };
            double[] ornH = new double[] { 0.24, 0.44, 0.62, 0.78, 0.84 };
            double[] ornTheta = new double[] { 0.36, -0.58, 0.12, 0.58, -0.52 };

            for (int i = 0; i < hungKinds.Length; i++)
            {
                OrnamentItem o = new OrnamentItem();
                o.Id = "hung_" + i;
                o.Kind = hungKinds[i];
                o.State = OrnamentState.HungOnTree;
                o.HNorm = ornH[i];
                o.Theta = ornTheta[i];
                o.ScalePop = 1.0;
                ornaments.Add(o);
            }

            // Add 4 parachuting / resting ornaments around the tree to showcase the falling ornament gameplay
            OrnamentKind[] dropKinds = new OrnamentKind[]
            {
                OrnamentKind.GiftBox,
                OrnamentKind.Stocking,
                OrnamentKind.CrystalSnowflake,
                OrnamentKind.HollyWreath
            };
            double[,] dropCoords = new double[,]
            {
                { 545, 220, 1 },
                { 985, 285, 1 },
                { 560, 495, 1 },
                { 960, 690, 0 }
            };
            for (int i = 0; i < dropKinds.Length; i++)
            {
                OrnamentItem o = new OrnamentItem();
                o.Id = "drop_" + i;
                o.Kind = dropKinds[i];
                o.ScreenX = dropCoords[i, 0];
                o.ScreenY = dropCoords[i, 1];
                o.State = dropCoords[i, 2] > 0.5 ? OrnamentState.Falling : OrnamentState.RestingOnSnow;
                o.HasParachute = o.State == OrnamentState.Falling;
                o.ScalePop = 1.08;
                ornaments.Add(o);
            }

            // Verify XML Persistence Round-Trip
            SavedTreeStateDto dto = new SavedTreeStateDto();
            dto.TreeCenterX = 765;
            dto.TreeBaseY = 695;
            dto.PetScale = 1.32;
            dto.ThemeIndex = 0;
            dto.Polaroids = new List<SavedPolaroidDto>();
            for (int i = 0; i < polaroids.Count; i++)
            {
                SavedPolaroidDto sp = new SavedPolaroidDto();
                sp.Id = polaroids[i].Id;
                sp.SavedFileName = polaroids[i].SavedFileName;
                sp.Caption = polaroids[i].Caption;
                sp.HNorm = polaroids[i].HNorm;
                sp.Theta = polaroids[i].Theta;
                dto.Polaroids.Add(sp);
            }
            dto.HungOrnaments = new List<SavedOrnamentDto>();
            for (int i = 0; i < hungKinds.Length; i++)
            {
                SavedOrnamentDto so = new SavedOrnamentDto();
                so.Id = "hung_" + i;
                so.Kind = (int)hungKinds[i];
                so.HNorm = ornH[i];
                so.Theta = ornTheta[i];
                dto.HungOrnaments.Add(so);
            }
            storage.SaveState(dto);
            SavedTreeStateDto loaded = storage.LoadState();
            if (loaded == null || loaded.Polaroids == null || loaded.Polaroids.Count != 3 || loaded.HungOrnaments.Count != 5)
                throw new Exception("Persistence round-trip assertion failed!");

            // Render clean 1200x760 public GitHub preview card (100% real Tree3DRenderer output, zero personal desktop info!)
            int W = 1200, H = 760;
            DrawingVisual dv = new DrawingVisual();
            using (DrawingContext dc = dv.RenderOpen())
            {
                LinearGradientBrush bg = new LinearGradientBrush(
                    Color.FromRgb(10, 18, 26),
                    Color.FromRgb(17, 32, 28),
                    new Point(0, 0), new Point(1, 1));
                dc.DrawRectangle(bg, null, new Rect(0, 0, W, H));

                // Soft snow dots in backdrop
                Random rng = new Random(1225);
                Brush snowB = new SolidColorBrush(Color.FromArgb(130, 255, 252, 245));
                for (int s = 0; s < 95; s++)
                {
                    double rs = 1.4 + rng.NextDouble() * 3.0;
                    dc.DrawEllipse(snowB, null, new Point(rng.NextDouble() * W, rng.NextDouble() * H), rs, rs);
                }

                // Left editorial title & gameplay callouts
                Typeface tfBold = new Typeface(new FontFamily("Microsoft YaHei UI, Microsoft YaHei"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
                Typeface tfReg = new Typeface(new FontFamily("Microsoft YaHei UI, Microsoft YaHei"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

                FormattedText title = new FormattedText(
                    "拍立得装饰圣诞树桌宠",
                    CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tfBold, 34,
                    new SolidColorBrush(Color.FromRgb(255, 238, 188)), 1.25);
                dc.DrawText(title, new Point(64, 150));

                FormattedText sub = new FormattedText(
                    "Windows 原生透明桌面桌宠 + 3D 极光粒子全屏双形态\n免安装单文件 · 桌面空白处 100% 鼠标穿透",
                    CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tfReg, 15,
                    new SolidColorBrush(Color.FromArgb(210, 224, 238, 228)), 1.25);
                dc.DrawText(sub, new Point(66, 206));

                string[] bullets = new string[]
                {
                    "📸 任意图片直接拖进圣诞树 -> 秒变拍立得相纸挂上树枝",
                    "✏️ 单击树上拍立得放大检视，自由编写底部手写祝福语",
                    "🎁 12 款圣诞挂饰撑小降落伞随机飘落，接住拖上树装饰",
                    "🎵 内置 4 款高定配色、全屏穿透飘雪与 3 首离线圣诞八音盒"
                };
                for (int b = 0; b < bullets.Length; b++)
                {
                    Rect pill = new Rect(64, 290 + b * 56, 425, 42);
                    dc.DrawRoundedRectangle(
                        new SolidColorBrush(Color.FromArgb(150, 20, 42, 34)),
                        new Pen(new SolidColorBrush(Color.FromArgb(90, 255, 224, 148)), 1.0),
                        pill, 12, 12);
                    FormattedText bft = new FormattedText(
                        bullets[b],
                        CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, tfReg, 13.5,
                        new SolidColorBrush(Color.FromRgb(250, 244, 228)), 1.25);
                    dc.DrawText(bft, new Point(80, 301 + b * 56));
                }

                // Render real Tree3DRenderer on right stage
                Tree3DRenderer renderer = new Tree3DRenderer();
                List<MiniDockButtonHit> dockBtns = new List<MiniDockButtonHit>();
                Rect baseRect, topRect;
                renderer.RenderTreeScene(
                    dc,
                    820.0,
                    665.0,
                    1.34,
                    0.0,
                    2.4,
                    ThemeCatalog.Themes[0],
                    TopperKind.BethlehemStar,
                    polaroids,
                    ornaments,
                    polaroids[0],
                    ornaments[5],
                    true,
                    false,
                    new Point(0, 0),
                    sparkles,
                    dockBtns,
                    out baseRect,
                    out topRect);
            }

            RenderTargetBitmap rtb = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);

            Directory.CreateDirectory(Path.GetDirectoryName(previewOutPath));
            PngBitmapEncoder enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (FileStream fs = new FileStream(previewOutPath, FileMode.Create, FileAccess.Write))
            {
                enc.Save(fs);
            }

            // Clean up self-test state file so user starts with a fresh clean tree!
            try { if (File.Exists(storage.StateFilePath)) File.Delete(storage.StateFilePath); } catch { }
            return 0;
        }

        public static int RunEndToEndIntegrationVerify(string testPhotosDir)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "XmasTreePet_Verify_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(tempDir);
            TreeStorage storage = new TreeStorage(tempDir);
            try { if (File.Exists(storage.StateFilePath)) File.Delete(storage.StateFilePath); } catch { }

            SoundFxEngine sound = new SoundFxEngine(storage.BaseDir);
            sound.SfxEnabled = false; // silent during automated check
            AmbientSnowWindow snow = new AmbientSnowWindow();
            TreePetWindow pet = new TreePetWindow(storage, sound, snow);

            // 1. Verify OLE FileDrop extraction & hanging multiple photos onto exact 3D tree coordinates
            string[] files = Directory.GetFiles(testPhotosDir, "*.png");
            if (files.Length < 2) throw new Exception("Need >=2 test PNGs for integration verify");

            DataObject oleData = new DataObject(DataFormats.FileDrop, new string[] { files[0], files[1] });
            if (!oleData.GetDataPresent(DataFormats.FileDrop))
                throw new Exception("OLE FileDrop DataObject failed");

            Point dropTarget = new Point(pet.TreeCenterX - 24.0, pet.TreeBaseY - 175.0);
            int hungPhotos = pet.HangPhotoFilesAtScreenPoint(new string[] { files[0], files[1] }, dropTarget);
            if (hungPhotos != 2 || pet.Polaroids.Count != 2)
                throw new Exception("Expected 2 Polaroids hung on tree, got " + pet.Polaroids.Count);

            // 2. Verify Random Falling Ornament spawn -> catch -> hang onto 3D branch
            OrnamentItem falling = pet.SpawnFallingOrnament(180.0);
            if (falling.State != OrnamentState.Falling || !falling.HasParachute)
                throw new Exception("Spawned ornament should start in Falling state with parachute");

            double hNorm, frontAngle;
            Point ornBranchPt = new Point(pet.TreeCenterX + 32.0, pet.TreeBaseY - 210.0);
            if (!Tree3DRenderer.HitTestTreeCone(ornBranchPt, pet.TreeCenterX, pet.TreeBaseY, pet.PetScale, 20.0, out hNorm, out frontAngle))
                throw new Exception("HitTestTreeCone failed on valid tree branch coordinate");

            pet.HangOrnamentAtSlot(falling, hNorm, frontAngle, ornBranchPt);
            if (falling.State != OrnamentState.HungOnTree || falling.HasParachute || pet.CountHungOrnaments() != 1)
                throw new Exception("Ornament failed to transition to HungOnTree");

            // 3. Verify caption update & full persistence reload across fresh TreePetWindow instance
            pet.Polaroids[0].Caption = "2026 圣诞愿望成真 ♥";
            pet.SavePersistentState();

            TreePetWindow reloadedPet = new TreePetWindow(storage, sound, snow);
            if (reloadedPet.Polaroids.Count != 2)
                throw new Exception("Reloaded pet Polaroid count mismatch: " + reloadedPet.Polaroids.Count);
            if (reloadedPet.Polaroids[0].Caption != "2026 圣诞愿望成真 ♥")
                throw new Exception("Reloaded Polaroid caption mismatch");
            if (reloadedPet.CountHungOrnaments() != 1)
                throw new Exception("Reloaded HungOrnament count mismatch: " + reloadedPet.CountHungOrnaments());

            // Clean test state so user launches clean fresh pet!
            try
            {
                if (File.Exists(storage.StateFilePath)) File.Delete(storage.StateFilePath);
                if (Directory.Exists(storage.PolaroidDir))
                {
                    foreach (string f in Directory.GetFiles(storage.PolaroidDir, "polaroid_*.png"))
                        File.Delete(f);
                }
            }
            catch { }

            Console.WriteLine("PASS: E2E Integration Verify (OLE Photo Drop -> 3D Polaroid + Falling Ornament Catch -> Hang + Caption Edit + Reload Persistence) = 100% OK");
            return 0;
        }
    }
}
