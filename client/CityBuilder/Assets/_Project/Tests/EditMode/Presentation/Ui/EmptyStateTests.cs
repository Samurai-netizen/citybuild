#nullable enable

using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Ui
{
    /// <summary>
    /// EditMode tests for <see cref="EmptyStates"/> (M1-10 part B): every screen's empty-state copy is non-empty and localized in
    /// both English and Russian.
    /// </summary>
    public sealed class EmptyStateTests
    {
        /// <summary>Every screen empty state resolves to a real localized sentence in both languages.</summary>
        [TestCase(Language.En)]
        [TestCase(Language.Ru)]
        public void AllEmptyStates_ResolveInBothLanguages(Language language)
        {
            Language previous = Loc.CurrentLanguage;
            try
            {
                Loc.SetLanguage(language);
                Assert.That(EmptyStates.Chronicle, Is.Not.Empty.And.Not.StartWith("empty."));
                Assert.That(EmptyStates.Orders, Is.Not.Empty.And.Not.StartWith("empty."));
                Assert.That(EmptyStates.BuildMenu, Is.Not.Empty.And.Not.StartWith("empty."));
                Assert.That(EmptyStates.Research, Is.Not.Empty.And.Not.StartWith("empty."));
                Assert.That(EmptyStates.Decorations, Is.Not.Empty.And.Not.StartWith("empty."));
                Assert.That(EmptyStates.Inventory, Is.Not.Empty.And.Not.StartWith("empty."));
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }
    }
}
