#nullable enable

using System.Collections.Generic;
using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.Connection;
using CityBuilder.Client.Presentation.Hud;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Client.Tests.EditMode.Presentation.Hud;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Display;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Localization
{
    /// <summary>Core localization behaviour: tables, unknown keys, plurals, content names, formatting and live switching (M1-07 part A).</summary>
    public sealed class LocalizationTests
    {
        /// <summary>Restores English resources after each test so other EditMode tests stay isolated.</summary>
        [TearDown]
        public void RestoreDefault()
        {
            Loc.ResetToResources(Language.En);
        }

        /// <summary>Default game language for a new player is Russian.</summary>
        [Test]
        public void DefaultGameLanguage_IsRussian()
        {
            Assert.That(Loc.DefaultGameLanguage, Is.EqualTo(Language.Ru));
        }

        /// <summary>StringTable parses a flat JSON object and looks up keys case-sensitively.</summary>
        [Test]
        public void StringTable_ParseJson_ReadsEntries()
        {
            StringTable table = StringTable.ParseJson("{\"a.b\": \"Привет\", \"c\": \"Hello\"}");
            Assert.That(table.Count, Is.EqualTo(2));
            Assert.That(table.TryGet("a.b", out string ru), Is.True);
            Assert.That(ru, Is.EqualTo("Привет"));
            Assert.That(table.TryGet("missing", out _), Is.False);
        }

        /// <summary>An unknown key returns the key itself and logs a warning exactly once.</summary>
        [Test]
        public void Get_UnknownKey_ReturnsKeyAndLogsOnce()
        {
            var warnings = new List<string>();
            Loc.ConfigureForTests(Language.Ru, StringTable.Empty, StringTable.Empty, warnings.Add);

            string first = Loc.Get("missing.key.example");
            string second = Loc.Get("missing.key.example");

            Assert.That(first, Is.EqualTo("missing.key.example"));
            Assert.That(second, Is.EqualTo("missing.key.example"));
            Assert.That(warnings.Count, Is.EqualTo(1));
            Assert.That(warnings[0], Does.Contain("missing.key.example"));
        }

        /// <summary>Loc.Plural selects Russian one/few/many forms and formats the count.</summary>
        [Test]
        public void Plural_Russian_SelectsCorrectForm()
        {
            var table = new StringTable(new Dictionary<string, string>
            {
                { "test.worker.one", "{0} работник" },
                { "test.worker.few", "{0} работника" },
                { "test.worker.many", "{0} работников" },
            });
            Loc.ConfigureForTests(Language.Ru, table, StringTable.Empty, _ => { });

            Assert.That(Loc.Plural("test.worker", 1), Is.EqualTo("1 работник"));
            Assert.That(Loc.Plural("test.worker", 2), Is.EqualTo("2 работника"));
            Assert.That(Loc.Plural("test.worker", 5), Is.EqualTo("5 работников"));
            Assert.That(Loc.Plural("test.worker", 21), Is.EqualTo("21 работник"));
            Assert.That(Loc.Plural("test.worker", 22), Is.EqualTo("22 работника"));
            Assert.That(Loc.Plural("test.worker", 25), Is.EqualTo("25 работников"));
            Assert.That(Loc.Plural("test.worker", 111), Is.EqualTo("111 работников"));
        }

        /// <summary>Switching language updates CurrentLanguage, raises LanguageChanged, and updates UXML labels without restart.</summary>
        [Test]
        public void SetLanguage_RaisesEventAndUpdatesUxmlLabelsLive()
        {
            Language? observed = null;
            // Captures the new language raised by Loc.LanguageChanged.
            void Handler(Language lang) => observed = lang;
            Loc.LanguageChanged += Handler;
            try
            {
                var root = new VisualElement();
                var label = new Label("@common.close");
                root.Add(label);

                Loc.SetLanguage(Language.En);
                UxmlLocalizer.Apply(root);
                string enText = label.text;

                Loc.SetLanguage(Language.Ru);
                UxmlLocalizer.Apply(root);
                string ruText = label.text;

                Assert.That(observed, Is.EqualTo(Language.Ru));
                Assert.That(enText, Is.EqualTo("Close"));
                Assert.That(ruText, Is.EqualTo("Закрыть"));
                Assert.That(ruText, Is.Not.EqualTo(enText));
            }
            finally
            {
                Loc.LanguageChanged -= Handler;
            }
        }

        /// <summary>Numbers, durations, sync age, and rates format per language.</summary>
        [Test]
        public void Formatting_AdaptsToRussianAndEnglish()
        {
            Loc.SetLanguage(Language.Ru);
            Assert.That(LocNumber.DecimalSeparator(Language.Ru), Is.EqualTo(","));
            Assert.That(LocNumber.FormatInt(12500, Language.Ru), Is.EqualTo("12\u00A0500"));
            Assert.That(DurationText.Format(3910), Is.EqualTo("1ч 5м 10с"));
            Assert.That(DurationText.Format(0), Is.EqualTo("0с"));
            Assert.That(PerHourText.Format(12500), Is.EqualTo("+12,5/ч"));
            Assert.That(PerHourText.Format(0), Is.EqualTo("0/ч"));
            Assert.That(SyncAgeText.Format(0), Is.EqualTo("только что"));
            Assert.That(SyncAgeText.Format(120), Is.EqualTo("2м назад"));

            Loc.SetLanguage(Language.En);
            Assert.That(LocNumber.DecimalSeparator(Language.En), Is.EqualTo("."));
            Assert.That(LocNumber.FormatInt(12500, Language.En), Is.EqualTo("12,500"));
            Assert.That(DurationText.Format(3910), Is.EqualTo("1h 5m 10s"));
            Assert.That(PerHourText.Format(12500), Is.EqualTo("+12.5/h"));
            Assert.That(SyncAgeText.Format(0), Is.EqualTo("just now"));
            Assert.That(SyncAgeText.Format(120), Is.EqualTo("2m ago"));
        }

        /// <summary>Every item, building, research, decoration, chapter and merchant in content.json has a Russian and English content name.</summary>
        [Test]
        public void ContentNames_CoverEveryEntityInEra1Content_InRuAndEn()
        {
            GameContent content = HudTestData.Content();
            foreach (Language lang in new[] { Language.Ru, Language.En })
            {
                Loc.SetLanguage(lang);
                foreach (ItemDefinition item in content.Items)
                {
                    string name = Loc.ItemName(content, item.Id);
                    Assert.That(name, Is.Not.Empty, lang + " item " + item.Id.Value);
                    Assert.That(name, Is.Not.EqualTo("item." + item.Id.Value), lang + " item " + item.Id.Value);
                }

                foreach (BuildingDefinition bld in content.Buildings)
                {
                    string name = Loc.BuildingName(content, bld.Id);
                    Assert.That(name, Is.Not.Empty, lang + " building " + bld.Id.Value);
                    Assert.That(name, Is.Not.EqualTo("building." + bld.Id.Value), lang + " building " + bld.Id.Value);
                }

                foreach (ResearchDefinition res in content.Research)
                {
                    string name = Loc.ResearchName(content, res.Id);
                    Assert.That(name, Is.Not.Empty, lang + " research " + res.Id.Value);
                    Assert.That(name, Is.Not.EqualTo("research." + res.Id.Value), lang + " research " + res.Id.Value);
                }

                foreach (DecorationDefinition deco in content.Decorations)
                {
                    string name = Loc.DecorationName(content, deco.Id);
                    Assert.That(name, Is.Not.Empty, lang + " decoration " + deco.Id.Value);
                    Assert.That(name, Is.Not.EqualTo("decoration." + deco.Id.Value), lang + " decoration " + deco.Id.Value);
                }

                foreach (ChapterDefinition ch in content.Chapters)
                {
                    string title = Loc.ChapterTitle(ch.Number, ch.Name);
                    Assert.That(title, Is.Not.Empty, lang + " chapter " + ch.Number);
                }

                if (content.Orders != null)
                {
                    foreach (MerchantDefinition m in content.Orders.Merchants)
                    {
                        string name = Loc.MerchantName(m.Id.Value, m.Name);
                        Assert.That(name, Is.Not.Empty, lang + " merchant " + m.Id.Value);
                    }
                }
            }

            Loc.SetLanguage(Language.Ru);
            Assert.That(Loc.ItemName(content, new ItemId("logs")), Is.EqualTo("брёвна"));
            Assert.That(Loc.BuildingName(content, new BuildingTypeId("sawmill")), Is.EqualTo("Лесопилка"));
            Assert.That(ItemText.Rates(content, new List<ItemRate> { new ItemRate(new ItemId("logs"), 2500) }), Is.EqualTo("2,5 брёвна/ч"));
        }
    }
}
