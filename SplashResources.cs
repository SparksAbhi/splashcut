// Windows PowerShell 5.1 compiles this helper in memory. Only work on staged copies.
using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Splashcut {
    public static class Resources {
        static readonly string[] Names = { "AE_SPLASH", "AE_SPLASH_AT_2X", "AE_SPLASH_AT_3TO2X" };
        static readonly int[] Widths = { 766, 1532, 1149 };
        static readonly int[] Heights = { 516, 1032, 774 };

        delegate bool LanguageCallback(IntPtr module, IntPtr type, IntPtr name, ushort language, IntPtr arg);
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern IntPtr LoadLibraryEx(string path, IntPtr reserved, uint flags);
        [DllImport("kernel32.dll")]
        static extern bool FreeLibrary(IntPtr module);
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode)]
        static extern bool EnumResourceLanguages(IntPtr module, string type, string name, LanguageCallback callback, IntPtr arg);
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode)]
        static extern IntPtr FindResourceEx(IntPtr module, string type, string name, ushort lang);
        [DllImport("kernel32.dll")]
        static extern int SizeofResource(IntPtr module, IntPtr resource);
        [DllImport("kernel32.dll")]
        static extern IntPtr LoadResource(IntPtr module, IntPtr resource);
        [DllImport("kernel32.dll")]
        static extern IntPtr LockResource(IntPtr data);
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern IntPtr BeginUpdateResource(string path, bool deleteExisting);
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern bool UpdateResource(IntPtr handle, string type, string name, ushort lang, byte[] data, int length);
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern bool EndUpdateResource(IntPtr handle, bool discard);
        [DllImport("imagehlp.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
        static extern int MapFileAndCheckSumW(string path, out uint stored, out uint computed);

        static void Require(bool ok, string message) {
            if (!ok) throw new InvalidDataException(message);
        }

        // Map only as an exclusive data file. Never execute AfterFXLib or its dependencies.
        static ushort[] Inspect(string path, byte[][] expected) {
            IntPtr module = LoadLibraryEx(path, IntPtr.Zero, 0x40);
            if (module == IntPtr.Zero) throw new Win32Exception();
            var languages = new ushort[Names.Length];
            try {
                for (int i=0; i<Names.Length; i++) {
                    string name = Names[i];
                    int count = 0;
                    LanguageCallback capture = delegate(IntPtr m, IntPtr t, IntPtr n, ushort id, IntPtr arg) {
                        languages[i] = id;
                        count++;
                        return true;
                    };
                    Require(EnumResourceLanguages(module, "PNG", name, capture, IntPtr.Zero) && count == 1,
                            "Missing or ambiguous splash resource: " + name);
                    IntPtr entry = FindResourceEx(module, "PNG", name, languages[i]);
                    Require(entry != IntPtr.Zero, "Missing " + name);
                    int size = SizeofResource(module, entry);
                    IntPtr pixels = LockResource(LoadResource(module, entry));
                    Require(pixels != IntPtr.Zero && size >= 33 && size <= 16777216, "Invalid " + name);
                    var png = new byte[expected == null ? 24 : size];
                    Marshal.Copy(pixels, png, 0, png.Length);
                    Require(BitConverter.ToString(png,0,16) == "89-50-4E-47-0D-0A-1A-0A-00-00-00-0D-49-48-44-52" &&
                            System.Net.IPAddress.NetworkToHostOrder(BitConverter.ToInt32(png,16)) == Widths[i] &&
                            System.Net.IPAddress.NetworkToHostOrder(BitConverter.ToInt32(png,20)) == Heights[i],
                            "Incompatible image dimensions for " + name);
                    if (expected != null) Require(png.SequenceEqual(expected[i]), "Readback mismatch: " + name);
                }
            } finally { FreeLibrary(module); }
            return languages;
        }

        static int PeHeader(byte[] b) {
            int pe = BitConverter.ToInt32(b, 60);
            Require(pe >= 64 && pe < b.Length - 264 && BitConverter.ToUInt32(b,pe) == 0x4550 &&
                    BitConverter.ToUInt16(b,pe+4) == 0x8664 && BitConverter.ToUInt16(b,pe+24) == 0x20b,
                    "Requires an x64 Windows DLL.");
            return pe;
        }

        static int Section(byte[] b, string name) {
            int pe = PeHeader(b);
            int first = pe+24+BitConverter.ToUInt16(b,pe+20);
            int count = BitConverter.ToUInt16(b,pe+6);
            for (int i=0; i<count; i++) {
                int at = first + 40*i;
                if (Encoding.ASCII.GetString(b,at,8).TrimEnd('\0') == name) return at;
            }
            throw new InvalidDataException("Missing section " + name);
        }

        static void SetCredit(byte[] b, string credit) {
            // Locate the unique English default in read-only data, preserving its NUL boundary.
            int section = Section(b,".rdata");
            int start = BitConverter.ToInt32(b,section+20);
            int length = BitConverter.ToInt32(b,section+16);
            string text = Encoding.GetEncoding(28591).GetString(b,start,length);
            const string key = "$$$/AE/AboutAE/About_ArtworkByArtist";
            const string prefix = key + "=Artwork by ";
            int offset = text.IndexOf(prefix,StringComparison.Ordinal);
            Require(offset >= 0 && offset == text.LastIndexOf(prefix,StringComparison.Ordinal),
                    "Missing or ambiguous English artwork credit.");
            int capacity = text.IndexOf('\0',offset) - offset;
            byte[] value = Encoding.UTF8.GetBytes("=Artwork by " + credit);
            int keep = Math.Min(key.Length,capacity - value.Length);
            Require(keep >= 10 && capacity <= 256, "Credit does not fit this build. Try a shorter name.");
            Array.Clear(b,start+offset+keep,capacity-keep);
            value.CopyTo(b,start+offset+keep);
        }

        static void Update(string path, ushort[] langs, byte[][] pngs) {
            IntPtr handle = BeginUpdateResource(path,false);
            if (handle == IntPtr.Zero) throw new Win32Exception();
            try {
                for (int i=0; i<Names.Length; i++)
                    if (!UpdateResource(handle,"PNG",Names[i],langs[i],pngs[i],pngs[i].Length))
                        throw new Win32Exception();
            } catch {
                EndUpdateResource(handle,true);
                throw;
            }
            if (!EndUpdateResource(handle,false)) throw new Win32Exception();
        }

        // Windows may resize .rsrc and move the trailing relocation table.
        static void VerifySections(byte[] before, byte[] after) {
            int pe = PeHeader(before);
            int first = pe+24+BitConverter.ToUInt16(before,pe+20);
            int count = BitConverter.ToUInt16(before,pe+6);
            Require(count == BitConverter.ToUInt16(after,PeHeader(after)+6), "Section count changed.");
            for (int i=0; i<count; i++) {
                int s = first+40*i;
                string name = Encoding.ASCII.GetString(before,s,8).TrimEnd('\0');
                if (name == ".rsrc") continue;
                int t = Section(after,name);
                int length = BitConverter.ToInt32(before,s+16);
                int a = BitConverter.ToInt32(before,s+20), b = BitConverter.ToInt32(after,t+20);
                Require(length == BitConverter.ToInt32(after,t+16) &&
                        (name == ".reloc" || BitConverter.ToInt32(before,s+12) == BitConverter.ToInt32(after,t+12)),
                        "Unexpected section layout change: " + name);
                for (int j=0; j<length; j++)
                    if (before[a+j] != after[b+j]) throw new InvalidDataException("Unexpected change to " + name);
            }
        }

        public static void Build(byte[] original, string path, string credit, byte[][] pngs) {
            Require(pngs.Length == 3, "Three images required.");
            int optional = PeHeader(original)+24;
            int security = optional+112+4*8; // PE32+ certificate directory
            int end = BitConverter.ToInt32(original,security);
            int certSize = BitConverter.ToInt32(original,security+4);
            Require(end > 0 && certSize > 0 && (long)end+certSize == original.Length,
                    "Unexpected Adobe certificate layout. No changes.");
            int rsrc = Section(original,".rsrc");
            Require(Section(original,".reloc") == rsrc+40 && rsrc+80 ==
                optional + BitConverter.ToUInt16(original,optional-4) + 40*BitConverter.ToUInt16(original,optional-18),
                "Unsupported resource section layout.");
            SetCredit(original,credit);
            // The customized output is unsigned. Never copy the original's certificate.
            Array.Clear(original,security,8);
            Array.Clear(original,optional+64,4);
            using (var f = new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                f.Write(original,0,end);
            ushort[] languages = Inspect(path,null);
            Update(path,languages,pngs);
            Require(Inspect(path,pngs).SequenceEqual(languages),"Resource languages changed.");
            byte[] output = File.ReadAllBytes(path);
            VerifySections(original,output);
            uint stored, sum;
            Require(MapFileAndCheckSumW(path,out stored,out sum) == 0, "Cannot calculate checksum.");
            using (var f = File.OpenWrite(path)) {
                f.Position = PeHeader(output)+24+64;
                f.Write(BitConverter.GetBytes(sum),0,4);
            }
            Require(MapFileAndCheckSumW(path,out stored,out sum) == 0 && stored == sum, "Checksum mismatch.");
        }
    }
}
