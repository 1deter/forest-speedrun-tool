using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Every OverlayModule declares its Kind (Core, Practice, Dev) - T-0465.
    // The source is read as text: the module classes are not compiled into
    // the test project.
    // ------------------------------------------------------------------
    public class ModuleKindTests
    {
        private static string Modules()
        {
            string dir = Directory.GetCurrentDirectory();
            while (dir != null)
            {
                string c = Path.Combine(dir, "src", "Modules");
                if (Directory.Exists(c)) return c;
                dir = Path.GetDirectoryName(dir);
            }
            return null;
        }

        [Fact]
        public void EveryModuleClassDeclaresItsKind()
        {
            string folder = Modules();
            Assert.NotNull(folder);
            Regex cls = new Regex(@"class\s+(\w+)\s*:\s*OverlayModule\b");
            Regex kind = new Regex(@"override\s+ModuleKind\s+Kind\s*\{\s*get\s*\{\s*return\s+ModuleKind\.(Core|Practice|Dev)\s*;");
            int seen = 0;
            foreach (string f in Directory.GetFiles(folder, "*.cs"))
            {
                string text = File.ReadAllText(f);
                Match m = cls.Match(text);
                if (!m.Success) continue;
                seen++;
                Assert.True(kind.IsMatch(text), m.Groups[1].Value + " has no Kind");
            }
            Assert.True(seen >= 25);
        }

        [Fact]
        public void PracticeOnlyModulesAreNotCore()
        {
            string folder = Modules();
            foreach (string f in Directory.GetFiles(folder, "*.cs"))
            {
                string text = File.ReadAllText(f);
                if (!Regex.IsMatch(text, @"IsPracticeOnly\s*\{\s*get\s*\{\s*return\s+true")) continue;
                Assert.False(Regex.IsMatch(text, @"ModuleKind\.Core\b"), Path.GetFileName(f) + " is practice-only but Core");
            }
        }

        // T-2570: page names are asked for by the command line before Settings was ever drawn, so the modules must be
        // looked up before the page list is worked out. Read from the source: the module needs Unity to run.
        [Fact]
        public void SettingsLooksItsModulesUpBeforeItListsItsPages()
        {
            string text = File.ReadAllText(Path.Combine(Modules(), "SettingsModule.Pages.cs"));
            Match m = Regex.Match(text, @"void PagesOn\(\)\s*\{(.*?)\n        \}", RegexOptions.Singleline);
            Assert.True(m.Success);
            int look = m.Groups[1].Value.IndexOf("LookUp();"), use = m.Groups[1].Value.IndexOf("_controls");
            Assert.True(look >= 0 && look < use);
        }
    }
}
