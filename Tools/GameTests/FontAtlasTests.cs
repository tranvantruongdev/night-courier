using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace NightCourier.Core.Tests
{
    /// <summary>
    /// The shipped fonts are static atlases, so a character new to strings.csv shows as a box until the fonts are built
    /// again (Night Courier > Build UI Assets). dotnet only (it reads repo files).
    /// </summary>
    public class FontAtlasTests
    {
        [Test]
        public void Shipped_fonts_have_every_character_of_strings_csv()
        {
            var root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (!Directory.Exists(Path.Combine(root.FullName, "ProjectSettings")))
            {
                root = root.Parent;
            }

            string game = Path.Combine(root.FullName, "Assets", "_Game");
            var shipped = Directory.GetFiles(Path.Combine(game, "Fonts"), "*SDF.asset")
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), "m_Unicode: ([0-9]+)").Cast<Match>())
                .Select(m => (char)int.Parse(m.Groups[1].Value)).ToHashSet();
            string csv = File.ReadAllText(Directory.GetFiles(Path.Combine(game, "Resources"), "strings.csv", SearchOption.AllDirectories).Single());

            Assert.That(new string(csv.Where(c => c > ' ' && !shipped.Contains(c)).Distinct().ToArray()), Is.Empty);
        }
    }
}
