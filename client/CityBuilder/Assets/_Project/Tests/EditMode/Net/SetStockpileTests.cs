#nullable enable

using System;
using CityBuilder.Client.Net;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Net
{
    /// <summary>The <c>set-stockpile</c> command on the client (CR-0028): its body and its intent.</summary>
    public sealed class SetStockpileTests
    {
        /// <summary>An id used by every test.</summary>
        private static readonly Guid RequestId = new Guid("6f1c0000-0000-4000-8000-000000000003");

        /// <summary>The body has the request id, the building and the flag, and nothing else.</summary>
        [Test]
        public void Body_HasTheBuildingAndTheFlagOnly()
        {
            string text = new ApiJson().Serialize(new SetStockpileRequestDto(RequestId, 4, true));

            Assert.That(text, Is.EqualTo("{\"requestId\":\"6f1c0000-0000-4000-8000-000000000003\",\"buildingId\":4,\"stockpile\":true}"));
        }

        /// <summary>A stockpile and an immediate sale of one building are different intents; each prints as a call and carries its flag.</summary>
        [Test]
        public void Intent_StockpileAndSellImmediatelyDiffer()
        {
            CommandIntent stockpile = CommandIntent.SetStockpile(4, true);
            CommandIntent immediate = CommandIntent.SetStockpile(4, false);

            Assert.That(stockpile, Is.EqualTo(CommandIntent.SetStockpile(4, true)));
            Assert.That(stockpile, Is.Not.EqualTo(immediate));
            Assert.That((stockpile.Stockpile, immediate.Stockpile), Is.EqualTo((true, false)));
            Assert.That(stockpile.ToString(), Is.EqualTo("SetStockpile(building 4, stockpile)"));
            Assert.That(immediate.ToString(), Is.EqualTo("SetStockpile(building 4, sell immediately)"));
        }
    }
}
