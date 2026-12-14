using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>
    /// v0.33, the language switch: eight languages, translated only on the way to the screen.
    /// </summary>
    public class LocTests
    {
        static readonly Lang[] Full = { Lang.ChineseSimplified, Lang.ChineseTraditional, Lang.Korean, Lang.French, Lang.Arabic, Lang.Italian };

        [TearDown]
        public void TearDown()
        {
            Loc.Use(Lang.EnglishUS);
            Release();
        }

        [Test]
        public void EveryTable_HasEveryText_WithItsPlaceholdersAndTags()
        {
            var keys = Loc.Table(Lang.French).Select(p => p.key).ToList();
            Assert.Greater(keys.Count, 400);
            Assert.AreEqual(keys.Count, keys.Distinct().Count(), "a text is listed twice");
            foreach (var l in Full)
            {
                var table = Loc.Table(l).ToList();
                CollectionAssert.AreEquivalent(keys, table.Select(p => p.key), $"{l} covers a different set of texts");
                foreach (var (k, v) in table)
                {
                    CollectionAssert.AreEquivalent(Regex.Matches(k, @"\{\d\}").Select(m => m.Value), Regex.Matches(v, @"\{\d\}").Select(m => m.Value), $"{l}: placeholders of \"{k}\"");
                    CollectionAssert.AreEquivalent(Regex.Matches(k, @"</?(b|i|size|color)").Select(m => m.Value), Regex.Matches(v, @"</?(b|i|size|color)").Select(m => m.Value), $"{l}: tags of \"{k}\"");
                    Assert.AreEqual(k.Count(c => c == '\n'), v.Count(c => c == '\n'), $"{l}: lines of \"{k}\"");
                }
            }
            // UK English only overrides what differs.
            var uk = Loc.Table(Lang.EnglishUK).ToList();
            Assert.That(uk.Select(p => p.key), Is.SubsetOf(keys));
        }

        [Test]
        public void Translation_FillsTemplates_AndTranslatesTheirParts()
        {
            Loc.Use(Lang.EnglishUS);
            Assert.AreEqual("Published Cat blockout to the next department", Loc.T("Published Cat blockout to the next department"));

            Loc.Use(Lang.French);
            Assert.AreEqual("Ébauche du chat publié pour le département suivant · note du client 3/3",
                Loc.T("Published Cat blockout to the next department · client rating 3/3"), "a template, then a second piece after the dot");
            Assert.AreEqual("Rick a emboîté Tête pour Polly", Loc.T("Rick snapped Head into place for Polly"), "names stay, parts translate");
            Assert.AreEqual("MODÉLISATION RÉUSSI !", Loc.T("MODELING CLEAR!"), "a banner in capitals");
            Assert.AreEqual("poser la colonne", Loc.T("pose spine"), "a label used as a verb");
            Assert.AreEqual("<color=#fff>Paramètres</color>", Loc.T("<color=#fff>Settings</color>"), "between rich-text tags");
            Assert.AreEqual("Musique\nRetour", Loc.T("Music\nBack"), "line by line");
            Assert.AreEqual("23:48", Loc.T("23:48"), "numbers pass through");
            Assert.IsEmpty(Loc.Missing, string.Join(" | ", Loc.Missing));

            Loc.Use(Lang.ChineseSimplified);
            Assert.AreEqual("自动保存：头部", Loc.T("Autosave: Head"));
            Loc.Use(Lang.EnglishUK);
            Assert.AreEqual("Modelling", Loc.T("Modeling"));
            Assert.AreEqual("MODELLING CLEAR!", Loc.T("MODELING CLEAR!"));
            Assert.AreEqual("Rigging", Loc.T("Rigging"), "UK English passes the rest through");
        }

        [Test]
        public void Arabic_IsShaped_AndReadsRightToLeft()
        {
            // seen + lam + alef + meem: initial seen, lam-alef ligature (joined from the right), isolated meem
            Assert.AreEqual("ﺳﻼﻡ", ArabicText.Shape("سلام"));
            string vis = ArabicText.Visual("سلام");
            Assert.AreEqual("ﻡﻼﺳ", vis, "display order is reversed");

            vis = ArabicText.Visual("Polly: مرحبا");
            Assert.IsTrue(vis.EndsWith("Polly"), $"the Latin name keeps its own order, at the line's start on the right ({vis})");
            Assert.AreEqual('ﺎ', vis[0], "the last Arabic letter (final alef) is drawn leftmost");

            vis = ArabicText.Visual("اضغط E الآن");
            Assert.IsTrue(vis.Contains(" E "), vis);
            Assert.AreEqual("<b>" + ArabicText.Visual("مرحبا") + "</b>", ArabicText.Visual("<b>مرحبا</b>"), "tags stay balanced");
            Assert.AreEqual(ArabicText.Visual("(+0:10)").Length, 7);
            Assert.AreEqual("<b>" + ArabicText.Visual("الآن لا") + "</b>", ArabicText.Visual("<b>الآن لا</b>"), "a lam-alef ligature inside tags");
            StringAssert.Contains("+0:10", ArabicText.Visual("مثبت (+0:10)"), "numbers keep their order");
        }

        [Test]
        public void FirstLaunch_FollowsTheSystemLanguage()
        {
            Assert.AreEqual(Lang.ChineseSimplified, Loc.FromSystem(SystemLanguage.ChineseSimplified, "zh-CN"));
            Assert.AreEqual(Lang.ChineseTraditional, Loc.FromSystem(SystemLanguage.Chinese, "zh-TW"));
            Assert.AreEqual(Lang.ChineseTraditional, Loc.FromSystem(SystemLanguage.ChineseTraditional, "zh-HK"));
            Assert.AreEqual(Lang.Korean, Loc.FromSystem(SystemLanguage.Korean, "ko-KR"));
            Assert.AreEqual(Lang.French, Loc.FromSystem(SystemLanguage.French, "fr-CA"));
            Assert.AreEqual(Lang.Arabic, Loc.FromSystem(SystemLanguage.Arabic, "ar-SA"));
            Assert.AreEqual(Lang.Italian, Loc.FromSystem(SystemLanguage.Italian, "it-IT"));
            Assert.AreEqual(Lang.EnglishUK, Loc.FromSystem(SystemLanguage.English, "en-GB"));
            Assert.AreEqual(Lang.EnglishUS, Loc.FromSystem(SystemLanguage.English, "en-US"));
            Assert.AreEqual(Lang.EnglishUS, Loc.FromSystem(SystemLanguage.German, "de-DE"), "anything else starts in English");
        }

        [Test]
        public void Settings_LanguageComesFirst_CyclesAllEight_AndIsSaved()
        {
            string prefix = Progress.Prefix;
            Progress.Prefix = "PipelineScratch.";
            try
            {
                Loc.Current = Lang.EnglishUS;
                var menu = new MenuUi();
                PauseMenu.SettingsItems(menu, () => { });
                var item = menu.items[0];
                Assert.AreEqual("Language", item.label);
                Assert.AreEqual("English (US)", item.note);
                var seen = new System.Collections.Generic.List<string>();
                for (int i = 0; i < 8; i++) { item.adjust(1); seen.Add(item.note); }
                CollectionAssert.AreEqual(new[] { "English (UK)", "简体中文", "繁體中文", "한국어", "Français", "العربية", "Italiano", "English (US)" }, seen);
                item.adjust(-1);
                Assert.AreEqual(Lang.Italian, Loc.Current);
                Assert.AreEqual((int)Lang.Italian, PlayerPrefs.GetInt("PipelineScratch.Language"), "saved");
                item.action();
                Assert.AreEqual(Lang.EnglishUS, Loc.Current, "choosing it steps to the next language too");
            }
            finally
            {
                PlayerPrefs.DeleteKey("PipelineScratch.Language");
                Progress.Prefix = prefix;
            }
        }

        [UnityTest]
        public IEnumerator EveryRoomGuideAndPartName_IsCovered_InEveryLanguage()
        {
            foreach (var scene in new[] { "0_GettingStarted", "1_Modeling", "2_Rigging", "3_Animation", "4_Lighting", "5_Rendering" })
            {
                yield return Load(scene);
                var texts = new System.Collections.Generic.List<string>();
                foreach (var g in Object.FindObjectsByType<RoomGuide>(FindObjectsSortMode.None))
                    texts.AddRange(new[] { g.title, g.goal, g.tip1, g.tip2, g.tip3, g.doneText });
                foreach (var s in Object.FindObjectsByType<Slot>(FindObjectsSortMode.None)) texts.Add(s.label);
                foreach (var r in Object.FindObjectsByType<Rotatable>(FindObjectsSortMode.None)) texts.Add(r.label);
                foreach (var w in Object.FindObjectsByType<Switch>(FindObjectsSortMode.None)) texts.Add(w.label);
                foreach (var k in Object.FindObjectsByType<KeyCheck>(FindObjectsSortMode.None)) texts.Add(k.label);
                var st = Stage.Current;
                texts.Add(st.department);
                texts.Add(st.deliverable);
                texts = texts.Where(t => !string.IsNullOrEmpty(t) && t != "PawA" && t != "PawB").Distinct().ToList();
                foreach (var l in Full)
                {
                    Loc.Use(l);
                    foreach (var t in texts) Loc.T(t);   // a word can be the same in both ("Cube" in French): the miss log says what isn't covered
                    Assert.IsEmpty(Loc.Missing, $"{scene} in {l}: " + string.Join(" | ", Loc.Missing));
                }
                Loc.Use(Lang.EnglishUS);
            }
        }

        [UnityTest]
        public IEnumerator Arabic_DrawsEveryScreen_WithoutErrors()
        {
            Loc.Use(Lang.Arabic);
            yield return Load("1_Modeling");
            yield return new WaitForSeconds(1f);   // HUD, room panel, name tags and chatter all draw
            Assert.AreEqual(Lang.Arabic, Loc.Current);
            Assert.IsNotNull(Loc.LangFont, "Arabic draws with its bundled font");
        }
    }
}
