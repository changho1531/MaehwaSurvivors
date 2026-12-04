using System.IO;
using System.Linq;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class UiFontTests
    {
        [Test]
        public void F1_공용_글꼴은_내장_글꼴이_아니고_둘이_다르다()
        {
            Assert.AreNotEqual("LegacyRuntime", UiFont.Body.name);
            Assert.AreNotEqual("LegacyRuntime", UiFont.Brush.name);
            Assert.AreNotEqual(UiFont.Body, UiFont.Brush);
        }

        // WebGL에서 한글이 빠지는 내장 글꼴(fileID 10102)이 씬·프리팹에 다시 들어오지 않게 막는다
        [Test]
        public void F2_씬과_프리팹에_내장_글꼴이_없다()
        {
            var files = Directory.GetFiles("Assets/Scenes", "*.unity")
                .Concat(Directory.GetFiles("Assets/Prefabs", "*.prefab", SearchOption.AllDirectories));
            var bad = files.Where(f => File.ReadAllText(f).Contains("fileID: 10102,")).ToArray();
            Assert.IsEmpty(bad, string.Join(", ", bad));
        }
    }
}
