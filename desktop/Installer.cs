using System;
using System.Collections;
using System.IO;
using System.Management.Automation;

namespace Splashcut {
    internal sealed class OriginalRequiredException : Exception {
        internal OriginalRequiredException(string message) : base(message) { }
    }

    // Keep user input out of script text. The desktop and command menu run the
    // same discovery, pack validation and verified install/restore transaction.
    public static class Installer {
        static Stream Embedded(string name) {
            Stream stream = typeof(Installer).Assembly.GetManifestResourceStream(name);
            if (stream == null) throw new InvalidDataException("Missing resource " + name);
            return stream;
        }

        public static byte[][] Pictures(string id) {
            var images = new byte[3][];
            int i = 0;
            foreach (string scale in new[] { "1x", "2x", "1.5x" }) {
                using (var reader = new BinaryReader(Embedded(id + "-" + scale + ".png")))
                    images[i++] = reader.ReadBytes((int)reader.BaseStream.Length);
            }
            return images;
        }

        static PSObject Run(Hashtable parameters) {
            using (var script = new StreamReader(Embedded("Splashcut.ps1")))
            using (var shell = PowerShell.Create()) {
                shell.AddScript(script.ReadToEnd()).AddParameters(parameters);
                try {
                    var output = shell.Invoke();
                    return output.Count == 0 ? null : output[0];
                } catch (RuntimeException ex) {
                    if (ex.ErrorRecord.FullyQualifiedErrorId.Split(',')[0] == "SplashcutOriginalRequired")
                        throw new OriginalRequiredException(ex.Message);
                    throw;
                }
            }
        }

        public static PSObject Catalog() {
            return Run(new Hashtable { { "Catalog", true } });
        }

        public static byte[][] ReadPack(string path) {
            return (byte[][])Run(new Hashtable { { "ReadPack", true }, { "Pack", path } }).BaseObject;
        }

        public static void Execute(string dll, string design, string credit, byte[][] pictures, bool test) {
            Execute(dll, design, credit, pictures, test, null);
        }

        public static void Execute(string dll, string design, string credit, byte[][] pictures, bool test, string original) {
            if (String.IsNullOrWhiteSpace(dll)) throw new ArgumentException("Choose an installation.");
            var args = new Hashtable {
                { "InstallPath", dll }, { "Design", design }, { "CheckOnly", test }, { "Yes", !test }
            };
            if (original != null) args.Add("OriginalPath", original);
            if (design != "restore") {
                if (pictures == null || pictures.Length != 3) throw new InvalidDataException("Expected three images.");
                args.Add("Images", pictures);
                args.Add("Credit", credit);
            }
            Run(args);
        }
    }
}
