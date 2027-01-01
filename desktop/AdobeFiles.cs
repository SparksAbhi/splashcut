using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Splashcut {
    // The three resource-based products never use the After Effects DLL installer.
    public static class AdobeFiles {
        public const string PS = "Photoshop", PR = "Premiere Pro", AI = "Illustrator";

        public static string Executable(string app) {
            switch (app) {
                case PS: return "Photoshop.exe";
                case PR: return "Adobe Premiere Pro.exe";
                case AI: return "Illustrator.exe";
                default: throw new ArgumentException("Select an Adobe application.");
            }
        }

        public static string[] Discover(string app) {
            string exe = Executable(app);
            var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var results = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string folder in new[] { "ProgramFiles", "ProgramFiles(x86)" }) {
                string root = Environment.GetEnvironmentVariable(folder);
                if (String.IsNullOrEmpty(root)) continue;
                var adobe = Path.Combine(root, "Adobe");
                try { if (Directory.Exists(adobe)) roots.UnionWith(Directory.GetDirectories(adobe, "*" + app + "*")); }
                catch (UnauthorizedAccessException) { }
                catch (IOException) { }
            }
            foreach (var hive in new[] { Registry.LocalMachine, Registry.CurrentUser })
            foreach (string prefix in new[] { @"SOFTWARE\", @"SOFTWARE\WOW6432Node\" }) {
                string key = prefix + @"Microsoft\Windows\CurrentVersion\";
                try {
                    using (var entry = hive.OpenSubKey(key + @"App Paths\" + exe)) {
                        string file = entry == null ? null : entry.GetValue("") as string;
                        if (!String.IsNullOrEmpty(file) && File.Exists(file.Trim('"')))
                            roots.Add(Path.GetDirectoryName(file.Trim('"')));
                    }
                    using (var list = hive.OpenSubKey(key + "Uninstall")) {
                        if (list == null) continue;
                        foreach (string id in list.GetSubKeyNames())
                        using (var entry = list.OpenSubKey(id)) {
                            if (entry == null || Convert.ToString(entry.GetValue("DisplayName")).IndexOf(app, StringComparison.OrdinalIgnoreCase) < 0) continue;
                            string path = entry.GetValue("InstallLocation") as string;
                            if (!String.IsNullOrWhiteSpace(path)) roots.Add(path.Trim('"'));
                        }
                    }
                } catch (UnauthorizedAccessException) { }
                  catch (IOException) { }
                  catch (ArgumentException) { }
            }
            foreach (string root in roots) {
                if (!Directory.Exists(root)) continue;
                foreach (string sub in new[] { "", @"Support Files\Contents\Windows" }) {
                    string path = Path.Combine(root, sub, exe);
                    if (File.Exists(path)) results.Add(Path.GetFullPath(path));
                }
            }
            return results.OrderByDescending(p => p).ToArray();
        }

        static void Require(bool ok, string reason) {
            if (!ok) throw new InvalidDataException(reason);
        }

        static string Folder(string app, string path) {
            var root = Path.GetDirectoryName(path);
            return app == PS ? Path.Combine(root, "Resources") : app == PR ? Path.Combine(root, "PNG") : root;
        }

        static string Backup(string app, string path) {
            return Path.Combine(Folder(app, path), "Splashcut." + new FileInfo(path).Length + ".original");
        }

        public static bool CanRestore(string app, string path) {
            return File.Exists(path) && File.Exists(Path.Combine(Backup(app, path), "state.txt"));
        }

        static readonly string[] archives = { "PSIconsLowRes.dat", "PSIconsHighRes.dat", "IconResources.idx" };

        static string[] Names(string app, string folder) {
            if (app == PS) {
                Require(archives.All(n => File.Exists(Path.Combine(folder,n))), "This build has no supported Photoshop icon archive.");
                return archives;
            }
            var prefixes = app == PR ? new[] { "pr_splash" } : new[] { "ai_cc_splash", "aiccsplash" };
            var names = new List<string>();
            foreach (var prefix in prefixes) {
                var variants = new[] { "", "@3to2x", "@2x", "@3x" }.Select(s => prefix + s + ".png").ToArray();
                var hits = Directory.Exists(folder) ? Directory.GetFiles(folder, prefix + "*.png").Select(Path.GetFileName).ToArray() : new string[0];
                if (hits.Length == 0) continue;
                Require(names.Count == 0 && File.Exists(Path.Combine(folder,variants[0])) &&
                    !hits.Except(variants,StringComparer.OrdinalIgnoreCase).Any(), "Unrecognized or ambiguous splash variants. This build is unsupported.");
                names.AddRange(variants.Where(n => File.Exists(Path.Combine(folder,n))));
            }
            Require(names.Count > 0, "No supported " + app + " splash PNGs found. Check the installation or try another build.");
            return names.ToArray();
        }

        public static BitmapSource ReadPng(byte[] data) {
            Require(data.Length >= 33 && data.Length <= 48*1024*1024 &&
                BitConverter.ToUInt64(data,0) == 0x0A1A0A0D474E5089UL && Encoding.ASCII.GetString(data,12,4) == "IHDR" &&
                Encoding.ASCII.GetString(data,data.Length-8,4) == "IEND", "Expected a complete PNG image up to 48 MB.");
            int w = System.Net.IPAddress.NetworkToHostOrder(BitConverter.ToInt32(data,16));
            int h = System.Net.IPAddress.NetworkToHostOrder(BitConverter.ToInt32(data,20));
            Require(w >= 300 && w <= 6000 && h >= 200 && h <= 4000 && Math.Abs(w / (double)h - 1.5) <= .04,
                "Use a landscape PNG close to 3:2, for example 1500 × 1000.");
            using (var input = new MemoryStream(data,false)) {
                var frame = new PngBitmapDecoder(input, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
                Require(frame.PixelWidth == w && frame.PixelHeight == h, "Unexpected PNG dimensions.");
                frame.Freeze();
                return frame;
            }
        }

        static byte[] Design(BitmapSource source, BitmapSource original) {
            var scaled = new TransformedBitmap(source, new ScaleTransform(
                (double)original.PixelWidth/source.PixelWidth, (double)original.PixelHeight/source.PixelHeight));
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(scaled));
            using (var buffer = new MemoryStream()) {
                encoder.Save(buffer);
                var bytes = buffer.ToArray();
                var check = ReadPng(bytes);
                Require(check.PixelWidth == original.PixelWidth && check.PixelHeight == original.PixelHeight, "PNG size mismatch.");
                return bytes;
            }
        }

        // Index 1.0 has four fixed file-name fields and 368-byte icon records.
        // Append to the two original data files and point only the splash slots
        // at those bytes. Rebuilding unrelated icons can discard unknown fields.
        static void Photoshop(byte[][] files, BitmapSource art) {
            const string header = "Photoshop Icon Resource Index 1.0\n";
            const int record = 368;
            const string error = "Unsupported Photoshop index or splash entry. No files were changed.";
            byte[] index = files[2];
            int start = header.Length + 4*128;
            Require(index.Length >= start + record && (index.Length-start)%record == 0 &&
                Encoding.ASCII.GetString(index,0,header.Length) == header, error);
            int slot = -1;
            for (int pos=start; pos<index.Length; pos+=record) {
                string key = Encoding.ASCII.GetString(index,pos,48).Split('\0')[0];
                if (key != "SplashBackground" && key != "Splash1080Background") continue;
                Require(slot == -1, error);
                slot = pos;
            }
            Require(slot >= 0, error);
            for (int i=0; i<2; i++) {
                var data = files[i];
                Require(Encoding.ASCII.GetString(index,header.Length+i*128,128).TrimEnd('\n','\r','\0') == archives[i] &&
                    data.Length > 4 && Encoding.ASCII.GetString(data,0,4) == "fdra", error);
                int address = slot+112+i*32, length = slot+240+i*32;
                int offset = BitConverter.ToInt32(index,address), size = BitConverter.ToInt32(index,length);
                Require(offset >= 4 && size > 0 && size <= 48*1024*1024 && offset <= data.Length-size, error);
                byte[] png = new byte[size];
                Buffer.BlockCopy(data,offset,png,0,size);
                var frame = ReadPng(png);
                Require(frame.PixelWidth == BitConverter.ToInt32(index,slot+48+i*4) &&
                        frame.PixelHeight == BitConverter.ToInt32(index,slot+64+i*4), error);
                if (art == null) continue;
                var replacement = Design(art,frame);
                files[i] = new byte[data.Length + replacement.Length];
                Buffer.BlockCopy(data,0,files[i],0,data.Length);
                Buffer.BlockCopy(replacement,0,files[i],data.Length,replacement.Length);
                BitConverter.GetBytes(data.Length).CopyTo(index,address);
                BitConverter.GetBytes(replacement.Length).CopyTo(index,length);
            }
        }

        static string Hash(string path) {
            using (var stream = File.OpenRead(path))
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream));
        }

        static void Closed(string app) {
            foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Executable(app))))
                using (process) throw new IOException("Close " + app + " before changing its splash.");
        }

        public static int Execute(string app, string exe, BitmapSource art, bool test, bool restore) {
            Require(File.Exists(exe) && String.Equals(Path.GetFileName(exe), Executable(app), StringComparison.OrdinalIgnoreCase),
                "Browse to " + Executable(app) + " in your installation.");
            Require(restore || art != null, "Choose a design.");
            string folder = Folder(app,exe), backup = Backup(app,exe);
            var names = Names(app,folder);
            var targets = names.Select(n => Path.Combine(folder,n)).ToArray();
            bool saved = Directory.Exists(backup);
            Require(saved || !restore, "No backup for this version.");
            var sources = saved ? names.Select(n => Path.Combine(backup,n)).ToArray() : targets;
            string state = Path.Combine(backup,"state.txt");
            var records = new List<string> { Hash(exe) };
            foreach (var path in sources) {
                var file = new FileInfo(path);
                Require(file.Exists && file.Length > 0 && file.Length <= 160*1024*1024, "Missing or oversized resource or backup.");
                records.Add(file.Name.ToLowerInvariant() + " " + Hash(path));
            }
            var current = targets.Select(Hash).ToArray();
            if (saved) Require(File.Exists(state) && File.ReadAllLines(state).SequenceEqual(records.Concat(current)),
                "The app, its resources or its backup changed. Check for Adobe updates or repair the installation before trying again.");
            var output = sources.Select(File.ReadAllBytes).ToArray();
            if (app == PS) {
                Photoshop(output, restore ? null : art);
                if (!restore) Photoshop(output,null);
            } else {
                for (int i=0; i<names.Length; i++) {
                    var frame = ReadPng(output[i]);
                    if (!restore) output[i] = Design(art,frame);
                }
            }
            if (test) return names.Length;
            Closed(app);
            string stage = Path.Combine(folder,"Splashcut-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            var changed = new Stack<string>();
            bool clean = true;
            try {
                var hashes = new List<string>();
                for (int i=0;i<names.Length;i++) {
                    string path = Path.Combine(stage,names[i]);
                    File.WriteAllBytes(path,output[i]);
                    Require(File.ReadAllBytes(path).SequenceEqual(output[i]), "Staging verification failed.");
                    hashes.Add(Hash(path));
                }
                if (!saved) {
                    string first = Path.Combine(stage,"original");
                    Directory.CreateDirectory(first);
                    for (int i=0;i<names.Length;i++) {
                        string copy = Path.Combine(first,names[i]);
                        File.Copy(targets[i],copy);
                        Require(Hash(copy)==current[i] && records[i+1].EndsWith(current[i]),"Backup verification failed.");
                    }
                    File.WriteAllLines(Path.Combine(first,"state.txt"),records.Concat(current));
                    Directory.Move(first,backup);
                }
                File.WriteAllLines(Path.Combine(stage,"state.txt"),records.Concat(hashes));
                Closed(app);
                Require(Hash(exe)==records[0] && File.ReadAllLines(state).SequenceEqual(records.Concat(current)) &&
                    targets.Select(Hash).SequenceEqual(current), "Installation changed during staging. Please rescan.");
                foreach (var target in targets.Concat(new[] { state })) {
                    string file = Path.GetFileName(target);
                    File.Replace(Path.Combine(stage,file),target,Path.Combine(stage,file+".old"));
                    changed.Push(target);
                }
                Require(targets.Select(Hash).SequenceEqual(hashes) && File.ReadAllLines(state).SequenceEqual(records.Concat(hashes)),
                    "Verification failed. Reverting changes.");
                return names.Length;
            } catch {
                while (changed.Count > 0) {
                    var target = changed.Pop();
                    try { File.Replace(Path.Combine(stage,Path.GetFileName(target)+".old"),target,null); }
                    catch (IOException) { clean = false; }
                    catch (UnauthorizedAccessException) { clean = false; }
                }
                if (!clean) throw new IOException("Rollback incomplete. Keep the recovery files in " + stage);
                throw;
            } finally {
                if (clean) try { Directory.Delete(stage,true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }
}
