// SnsMapInstaller - patches the player's own ProjectMage.exe so it calls SnsMapMod.MapOverlay.Draw()
// once per frame, right after ProjectMage.GameVersion.Draw() in ProjectMage.director.GameDraw.DrawGame().
// No game file is shipped with the mod: the patch is applied on the player's computer.
//
//   SnsMapInstaller.exe            install, or offer to uninstall if already installed
//   SnsMapInstaller.exe /uninstall restore the original executable
//   SnsMapInstaller.exe "<folder>" use that game folder
//
// Mono.Cecil (MIT licence) ships as Mono.Cecil.dll next to this installer (normal .NET loading, nothing embedded).
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

static class Installer
{
    const string GAME_EXE = "ProjectMage.exe";
    const string BACKUP = "original.exe";
    const string MOD_DLL = "SnsMapMod.dll";
    public const string MARK_TYPE = "SnsMapMod.MapOverlay";

    static int Main(string[] args)
    {
        Console.WriteLine("SnsMapMod installer - in-game map for Salt and Sacrifice");
        Console.WriteLine();
        int code;
        try { code = Run(args); }
        catch (Exception e)
        {
            Console.WriteLine("ERROR: " + e.Message);
            Console.WriteLine("Nothing was changed if the error happened before \"Done\".");
            code = 1;
        }
        if (!args.Contains("/quiet"))
        {
            Console.WriteLine();
            Console.WriteLine("Press Enter to close.");
            Console.ReadLine();
        }
        return code;
    }

    static int Run(string[] args)
    {
        bool uninstall = args.Any(a => a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase));
        bool quiet = args.Any(a => a.Equals("/quiet", StringComparison.OrdinalIgnoreCase));
        string dir = args.FirstOrDefault(a => !IsOption(a)) ?? FindGameFolder();
        if (dir == null || !File.Exists(Path.Combine(dir, GAME_EXE)))
        {
            Console.WriteLine("Could not find " + GAME_EXE + ".");
            Console.WriteLine("Put SnsMapInstaller.exe and SnsMapMod.dll in the game folder");
            Console.WriteLine("(Steam: right-click Salt and Sacrifice > Manage > Browse local files) and run it again.");
            return 1;
        }
        Console.WriteLine("Game folder: " + dir);

        string exe = Path.Combine(dir, GAME_EXE), backup = Path.Combine(dir, BACKUP), dll = Path.Combine(dir, MOD_DLL);
        bool patched = CecilWork.IsPatched(exe);

        if (uninstall || patched)
        {
            if (!uninstall)
            {
                Console.WriteLine("The map is already installed.");
                Console.Write("Do you want to UNINSTALL it and remove all its files? (y/n) ");
                if (!Yes(Console.ReadLine())) { Console.WriteLine("Nothing changed."); return 0; }
            }
            return Uninstall(dir, exe, backup, dll, patched, quiet);
        }

        if (!File.Exists(dll))
        {
            Console.WriteLine(MOD_DLL + " is missing: copy it into the game folder next to " + GAME_EXE + ".");
            return 1;
        }

        // the current exe is unpatched, so it is the newest original (also right after a Steam update)
        File.Copy(exe, backup, true);
        Console.WriteLine("Backup saved: " + BACKUP);

        string tmp = exe + ".snsmap.tmp";
        CecilWork.Patch(exe, dll, tmp, dir);
        File.Copy(tmp, exe, true);
        File.Delete(tmp);
        Console.WriteLine("Done: the map is installed. Start the game from Steam and press M in an area.");
        Console.WriteLine("After a game update, just run this installer again.");
        return 0;
    }

    static bool Yes(string answer)
    {
        string a = (answer ?? "").Trim().ToLowerInvariant();
        return a == "y" || a == "yes" || a == "o" || a == "oui";
    }

    static int Uninstall(string dir, string exe, string backup, string dll, bool patched, bool quiet)
    {
        if (patched)
        {
            if (!File.Exists(backup))
            {
                // without the original exe, removing the mod files would stop the game from starting
                Console.WriteLine("No backup found (" + BACKUP + "): the mod files were left in place.");
                Console.WriteLine("Restore the game with Steam (right-click the game > Properties > Installed Files >");
                Console.WriteLine("Verify integrity of game files), then run this uninstaller again.");
                return 1;
            }
            File.Copy(backup, exe, true);
            Console.WriteLine("Original " + GAME_EXE + " restored.");
        }

        // after a Steam update the exe is already clean and the backup is an older version: drop it too
        DeleteFile(backup);
        DeleteFile(dll);
        DeleteFile(exe + ".snsmap.tmp");
        DeleteDir(Path.Combine(dir, "SnsMapMod"));

        string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SnsMapMod");
        if (Directory.Exists(data) && !quiet)
        {
            Console.Write("Also delete your explored map and filter settings (" + data + ")? (y/n) ");
            if (Yes(Console.ReadLine())) DeleteDir(data);
        }

        Console.WriteLine("Done: the game is back to its original state.");
        Console.WriteLine("You can now delete SnsMapInstaller.exe and Mono.Cecil.dll from the game folder.");
        return 0;
    }

    static void DeleteFile(string p)
    {
        try { if (File.Exists(p)) { File.Delete(p); Console.WriteLine("Removed " + Path.GetFileName(p)); } }
        catch (Exception e) { Console.WriteLine("Could not remove " + p + ": " + e.Message); }
    }

    static void DeleteDir(string p)
    {
        try { if (Directory.Exists(p)) { Directory.Delete(p, true); Console.WriteLine("Removed folder " + p); } }
        catch (Exception e) { Console.WriteLine("Could not remove " + p + ": " + e.Message); }
    }

    static bool IsOption(string a)
    {
        return a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase) || a.Equals("/quiet", StringComparison.OrdinalIgnoreCase);
    }

    // the installer's own folder, then the default Steam library
    static string FindGameFolder()
    {
        string own = AppDomain.CurrentDomain.BaseDirectory;
        if (File.Exists(Path.Combine(own, GAME_EXE))) return own;
        try
        {
            string steam = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            var libs = new System.Collections.Generic.List<string>();
            if (steam != null)
            {
                libs.Add(steam);
                string vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
                if (File.Exists(vdf))
                    foreach (string line in File.ReadAllLines(vdf))
                    {
                        string l = line.Trim();
                        if (!l.StartsWith("\"path\"")) continue;
                        string p = l.Substring(6).Trim().Trim('"').Replace(@"\\", @"\");
                        libs.Add(p);
                    }
            }
            libs.Add(@"C:\Program Files (x86)\Steam");
            foreach (string lib in libs)
            {
                string d = Path.Combine(lib, "steamapps", "common", "Project Mage");
                if (File.Exists(Path.Combine(d, GAME_EXE))) return d;
            }
        }
        catch { }
        return null;
    }
}

// everything that touches Mono.Cecil lives here
static class CecilWork
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool IsPatched(string exe)
    {
        using (var asm = Mono.Cecil.AssemblyDefinition.ReadAssembly(new MemoryStream(File.ReadAllBytes(exe))))
        {
            var t = asm.MainModule.GetType("ProjectMage.director.GameDraw");
            if (t == null) throw new Exception("This does not look like Salt and Sacrifice (GameDraw not found).");
            var m = t.Methods.FirstOrDefault(x => x.Name == "DrawGame" && x.Parameters.Count == 0);
            if (m == null || !m.HasBody) throw new Exception("GameDraw.DrawGame not found: unsupported game version.");
            return m.Body.Instructions.Any(i => i.Operand is Mono.Cecil.MethodReference r && r.DeclaringType.FullName == Installer.MARK_TYPE);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Patch(string exe, string dll, string outPath, string dir)
    {
        var res = new Mono.Cecil.DefaultAssemblyResolver();
        res.AddSearchDirectory(dir);
        var rp = new Mono.Cecil.ReaderParameters { AssemblyResolver = res };
        using (var asm = Mono.Cecil.AssemblyDefinition.ReadAssembly(new MemoryStream(File.ReadAllBytes(exe)), rp))
        using (var mod = Mono.Cecil.AssemblyDefinition.ReadAssembly(new MemoryStream(File.ReadAllBytes(dll)), rp))
        {
            var method = asm.MainModule.GetType("ProjectMage.director.GameDraw").Methods
                            .Single(m => m.Name == "DrawGame" && m.Parameters.Count == 0);
            var anchors = method.Body.Instructions.Where(i => i.OpCode == Mono.Cecil.Cil.OpCodes.Call
                            && i.Operand is Mono.Cecil.MethodReference r
                            && r.DeclaringType.FullName == "ProjectMage.GameVersion" && r.Name == "Draw").ToList();
            if (anchors.Count != 1)
                throw new Exception("Could not find where to add the map in this game version (" + anchors.Count + " matches).");
            var target = mod.MainModule.GetType(Installer.MARK_TYPE).Methods.Single(m => m.Name == "Draw" && m.Parameters.Count == 0);
            var call = Mono.Cecil.Cil.Instruction.Create(Mono.Cecil.Cil.OpCodes.Call, asm.MainModule.ImportReference(target));
            method.Body.GetILProcessor().InsertAfter(anchors[0], call);
            asm.Write(outPath);
        }
    }

}
