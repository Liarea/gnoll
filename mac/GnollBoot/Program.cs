using System;
using System.IO;
using System.Reflection;

namespace GnollBoot
{
    public static class Program
    {
        private static readonly string LogPath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "gnoll-boot.log");

        public static void Log(string msg)
        {
            try
            {
                File.AppendAllText(LogPath,
                    DateTime.Now.ToString("HH:mm:ss.fff") + " " + msg + Environment.NewLine);
            }
            catch { }
        }

        public static void Main(string[] args)
        {
            File.WriteAllText(LogPath, "");
            Log("GnollBoot starting");
            Log("Runtime: " + (Type.GetType("Mono.Runtime") != null ? "Mono" : "CLR")
                + ", CLR version " + Environment.Version);

            try
            {
                // Same init the Windows build reaches via the IL hook at the
                // top of Program.Main (##5): loads mods, applies Patcher's
                // Harmony patches, wires HookManager events.
                GnollModLoader.GnollMain.HookInit();
                Log("GnollMain.HookInit done");

                // Replaces the remaining static IL patches (##3..##26).
                GnollModLoader.MacHookPatches.Install();
                Log("Mac hook layer installed");
            }
            catch (Exception e)
            {
                Log("Gnoll init FAILED: " + e);
            }

            try
            {
                string gamePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Gnomoria.exe");
                var game = Assembly.LoadFrom(gamePath);
                Log("Loaded " + game.FullName + "; invoking entry point");
                game.EntryPoint.Invoke(null, new object[] { args });
                Log("Game exited normally");
            }
            catch (Exception e)
            {
                Log("Game launch FAILED: " + e);
                throw;
            }
        }
    }
}
