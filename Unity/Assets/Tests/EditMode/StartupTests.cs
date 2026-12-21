using NUnit.Framework;
using UnityEditor;
using Screen=Abyss.StartupSequence.Screen;

namespace Abyss.Tests
{
    public sealed class StartupTests
    {
        [Test]
        public void LogoImportsLetterMaskAndGlowColors()
        {
            var logo=AssetImporter.GetAtPath("Assets/Resources/DeveloperLogo.png") as TextureImporter;
            Assert.IsNotNull(logo);
            Assert.AreEqual(TextureImporterAlphaSource.FromInput,logo.alphaSource);
            Assert.IsFalse(logo.alphaIsTransparency);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void AutomaticSequence(int fps)
        {
            var intro=new StartupSequence(true);
            for(int frame=0;frame<=fps*17;frame++)
            {
                double t=(double)frame/fps;
                intro.Tick(100+t,true,false);
                Assert.AreEqual(t<11?Screen.Logo:t<16.5?Screen.Warning:Screen.Finished,intro.Current);
                Assert.AreEqual(t>=4 && t<11 || t>=12.5 && t<16.5,intro.CanSkip);
                if(t==0 || t==11 || t>=16.5)Assert.AreEqual(0,intro.Opacity);
                if(t==1)Assert.AreEqual(.15625f,intro.Opacity,.001f);
                if(t==2 || t==10 || t==11.25 || t==16.25)Assert.AreEqual(.5f,intro.Opacity,.001f);
                if(t>=4 && t<=9 || t>=11.5 && t<=16)Assert.AreEqual(1,intro.Opacity);
                if(t==9.5)Assert.AreEqual(.84375f,intro.Opacity,.001f);
                if(t==10.5)Assert.AreEqual(.15625f,intro.Opacity,.001f);
            }
        }

        [TestCase(9)]
        [TestCase(10)]
        [TestCase(10.999)]
        public void SkipDuringFadeStartsWarningImmediately(double time)
        {
            var intro=new StartupSequence(true);
            intro.Tick(0,true,false);
            intro.Tick(time,true,true);
            Assert.AreEqual(Screen.Warning,intro.Current);
            Assert.AreEqual(0,intro.Opacity);
            Assert.IsFalse(intro.CanSkip);
            intro.Tick(time+.25,true,false);
            Assert.AreEqual(.5f,intro.Opacity,.001f);
        }

        [Test]
        public void EachScreenRequiresAFreshPress()
        {
            var intro=new StartupSequence(true);
            intro.Tick(0,true,false);
            intro.Tick(2,true,true);
            intro.Tick(3.999,true,true);
            Assert.AreEqual(Screen.Logo,intro.Current);
            intro.Tick(4,true,true);
            Assert.AreEqual(Screen.Warning,intro.Current);
            intro.Tick(5.499,true,true);
            intro.Tick(5.5,true,false);
            Assert.AreEqual(Screen.Warning,intro.Current);
            intro.Tick(5.5,true,true);
            Assert.AreEqual(Screen.Finished,intro.Current);
            intro.Tick(30,true,true);
            Assert.AreEqual(Screen.Finished,intro.Current);
        }

        [Test]
        public void MissingLogoAndFocusLoss()
        {
            var intro=new StartupSequence(false);
            intro.Tick(20,true,false);
            Assert.AreEqual(Screen.Warning,intro.Current);
            intro.Tick(21,true,false);
            intro.Tick(22,false,true);
            intro.Tick(60,true,true);
            Assert.IsFalse(intro.CanSkip);
            intro.Tick(60.5,true,true);
            Assert.AreEqual(Screen.Finished,intro.Current);
        }
    }
}
