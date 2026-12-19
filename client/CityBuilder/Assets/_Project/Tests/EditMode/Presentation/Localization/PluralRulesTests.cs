#nullable enable

using CityBuilder.Client.Presentation.Localization;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Localization
{
    /// <summary>Russian and English plural category selection (M1-07 part A).</summary>
    public sealed class PluralRulesTests
    {
        /// <summary>Russian plural forms for the numbers named in the M1-07 spec plus edge cases (0, teens, 100s).</summary>
        [TestCase(1L, PluralCategory.One)]
        [TestCase(2L, PluralCategory.Few)]
        [TestCase(3L, PluralCategory.Few)]
        [TestCase(4L, PluralCategory.Few)]
        [TestCase(5L, PluralCategory.Many)]
        [TestCase(10L, PluralCategory.Many)]
        [TestCase(11L, PluralCategory.Many)]
        [TestCase(12L, PluralCategory.Many)]
        [TestCase(14L, PluralCategory.Many)]
        [TestCase(20L, PluralCategory.Many)]
        [TestCase(21L, PluralCategory.One)]
        [TestCase(22L, PluralCategory.Few)]
        [TestCase(24L, PluralCategory.Few)]
        [TestCase(25L, PluralCategory.Many)]
        [TestCase(101L, PluralCategory.One)]
        [TestCase(102L, PluralCategory.Few)]
        [TestCase(111L, PluralCategory.Many)]
        [TestCase(112L, PluralCategory.Many)]
        [TestCase(0L, PluralCategory.Many)]
        public void ForRussian_PicksExpectedCategory(long count, PluralCategory expected)
        {
            Assert.That(PluralRules.ForRussian(count), Is.EqualTo(expected));
            Assert.That(PluralRules.For(Language.Ru, count), Is.EqualTo(expected));
        }

        /// <summary>English uses One for 1 (and -1) and Many for everything else.</summary>
        [TestCase(0L, PluralCategory.Many)]
        [TestCase(1L, PluralCategory.One)]
        [TestCase(2L, PluralCategory.Many)]
        [TestCase(5L, PluralCategory.Many)]
        [TestCase(21L, PluralCategory.Many)]
        public void ForEnglish_PicksExpectedCategory(long count, PluralCategory expected)
        {
            Assert.That(PluralRules.ForEnglish(count), Is.EqualTo(expected));
            Assert.That(PluralRules.For(Language.En, count), Is.EqualTo(expected));
        }

        /// <summary>Category suffixes match the JSON key convention (.one, .few, .many).</summary>
        [Test]
        public void Suffix_ReturnsExpectedKeyPart()
        {
            Assert.That(PluralRules.Suffix(PluralCategory.One), Is.EqualTo("one"));
            Assert.That(PluralRules.Suffix(PluralCategory.Few), Is.EqualTo("few"));
            Assert.That(PluralRules.Suffix(PluralCategory.Many), Is.EqualTo("many"));
        }
    }
}
