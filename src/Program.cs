using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;

namespace XmasTreePet
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            try
            {
                RunMain(args);
            }
            catch (Exception ex)
            {
                try
                {
                    string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
                    File.WriteAllText(logPath, ex.ToString());
                }
                catch { }
            }
        }

        private static void RunMain(string[] args)
        {
            if (args != null && args.Length >= 3 && args[0] == "--self-test-preview")
            {
                Environment.ExitCode = SelfTestPreviewGenerator.RunSelfTestAndRenderPreview(args[1], args[2]);
                return;
            }
            if (args != null && args.Length >= 2 && args[0] == "--integration-verify")
            {
                Environment.ExitCode = SelfTestPreviewGenerator.RunEndToEndIntegrationVerify(args[1]);
                return;
            }

            // Terminate older running XmasTreePet instance cleanly if user re-launches
            try
            {
                Process current = Process.GetCurrentProcess();
                Process[] existing = Process.GetProcessesByName(current.ProcessName);
                for (int i = 0; i < existing.Length; i++)
                {
                    if (existing[i].Id != current.Id)
                    {
                        try { existing[i].Kill(); existing[i].WaitForExit(1500); } catch { }
                    }
                }
            }
            catch { }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\XmasTreePolaroidPet_2026", out createdNew))
            {
                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                TreeStorage storage = new TreeStorage();
                SoundFxEngine sound = new SoundFxEngine(storage.BaseDir);
                AmbientSnowWindow snowWin = new AmbientSnowWindow();
                TreePetWindow petWin = new TreePetWindow(storage, sound, snowWin);

                // Optional CLI hooks: e.g. XmasTreePet.exe --photo "C:\path\a.jpg"
                if (args != null && args.Length > 0)
                {
                    for (int i = 0; i < args.Length; i++)
                    {
                        if ((args[i] == "--photo" || args[i] == "-p") && i + 1 < args.Length && File.Exists(args[i + 1]))
                        {
                            string photoPath = args[++i];
                            petWin.Loaded += delegate
                            {
                                Point target = new Point(petWin.TreeCenterX, petWin.TreeBaseY - 170.0 * petWin.PetScale);
                                petWin.HangPhotoFilesAtScreenPoint(new string[] { photoPath }, target);
                            };
                        }
                        else if (File.Exists(args[i]))
                        {
                            // Also support dragging an image file directly onto XmasTreePet.exe icon in Windows Explorer!
                            string droppedOnExe = args[i];
                            petWin.Loaded += delegate
                            {
                                Point target = new Point(petWin.TreeCenterX, petWin.TreeBaseY - 170.0 * petWin.PetScale);
                                petWin.HangPhotoFilesAtScreenPoint(new string[] { droppedOnExe }, target);
                            };
                        }
                    }
                }

                using (TrayController tray = new TrayController(petWin, snowWin, app))
                {
                    snowWin.Show();
                    petWin.Show();
                    tray.ShowWelcomeTip();
                    app.DispatcherUnhandledException += delegate(object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
                    {
                        try
                        {
                            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
                            File.WriteAllText(logPath, e.Exception.ToString());
                        }
                        catch { }
                    };
                    app.Run();
                }
            }
        }
    }
}
