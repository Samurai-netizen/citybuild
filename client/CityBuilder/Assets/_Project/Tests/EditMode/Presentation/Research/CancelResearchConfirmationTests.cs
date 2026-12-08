#nullable enable

using System;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Research;
using CityBuilder.Client.Tests.EditMode.Presentation.Hud;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Research
{
    /// <summary>
    /// The cancel-research confirmation (M1-06): it names the running research and the coins that come back (the content's
    /// <c>cancelResearchRefundPermille</c> of its coins, rounded down), warns that delivered goods stay spent, and gives the cancel intent; with
    /// no research running there is nothing to cancel.
    /// </summary>
    public sealed class CancelResearchConfirmationTests
    {
        /// <summary>A city with <paramref name="active"/> running.</summary>
        private static CityState City(ActiveResearch? active)
        {
            return new CityState(0, 1, 1, 500, Array.Empty<Building>(), Array.Empty<ResearchId>(), active);
        }

        /// <summary>Trade Charter costs 150 coins: half, 75, comes back.</summary>
        [Test]
        public void Create_ARunningResearch_ShowsTheRefund()
        {
            CancelResearchConfirmation? confirmation = CancelResearchConfirmation.Create(
                HudTestData.Content(), City(HudTestData.Research("trade_charter", 0, 600)));

            Assert.That(confirmation, Is.Not.Null);
            Assert.That(confirmation!.TitleText, Is.EqualTo("Cancel Trade Charter?"));
            Assert.That(confirmation.RefundText, Is.EqualTo("You get 75 Coins back. Goods already delivered stay spent."));
            Assert.That(confirmation.Intent, Is.EqualTo(CommandIntent.CancelResearch("trade_charter")));
        }

        /// <summary>With no research running there is nothing to cancel.</summary>
        [Test]
        public void Create_NoResearch_IsNull()
        {
            Assert.That(CancelResearchConfirmation.Create(HudTestData.Content(), City(null)), Is.Null);
        }
    }
}
