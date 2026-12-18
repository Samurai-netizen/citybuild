#nullable enable

using System;
using System.Globalization;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Research
{
    /// <summary>
    /// What the cancel-research confirmation shows (M1-06, <c>25</c> → Cancelling research): the running research's name, the coins that come
    /// back (the content's <c>cancelResearchRefundPermille</c> of its coins, rounded down, as <c>CityRules.CancelResearch</c> pays) and that
    /// delivered goods stay spent; and the cancel intent. Immutable.
    /// </summary>
    public sealed class CancelResearchConfirmation
    {
        /// <summary>Creates the confirmation from its texts and intent.</summary>
        private CancelResearchConfirmation(string titleText, string refundText, CommandIntent intent)
        {
            TitleText = titleText;
            RefundText = refundText;
            Intent = intent;
        }

        /// <summary>The question at the top, for example <c>Cancel Trade Charter?</c>.</summary>
        public string TitleText { get; }

        /// <summary>The coins that come back and the warning about delivered goods.</summary>
        public string RefundText { get; }

        /// <summary>The command to send on Cancel research.</summary>
        public CommandIntent Intent { get; }

        /// <summary>The confirmation for the research running in <paramref name="city"/>, or null when none runs.</summary>
        /// <param name="content">The game content.</param>
        /// <param name="city">The displayed city.</param>
        /// <returns>The confirmation, or null.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static CancelResearchConfirmation? Create(GameContent content, CityState city)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            ActiveResearch? active = city.ActiveResearch;
            if (active == null || !content.TryGetResearch(active.Id, out ResearchDefinition? research))
            {
                return null;
            }

            long coins = 0;
            foreach (ItemQuantity line in research.Cost)
            {
                coins += line.Item == content.Currency ? line.Quantity : 0;
            }

            long refund = IntegerMath.ApplyPermille(coins, content.Rules.CancelResearchRefundPermille);
            string text = Loc.Format("research.cancel_refund", refund.ToString(CultureInfo.InvariantCulture), ItemText.ItemName(content, content.Currency));
            return new CancelResearchConfirmation(Loc.Format("research.cancel_title", Loc.ResearchName(content, active.Id)), text, CommandIntent.CancelResearch(active.Id.Value));
        }
    }
}
