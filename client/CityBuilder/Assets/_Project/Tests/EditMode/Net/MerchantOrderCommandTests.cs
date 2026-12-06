#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Feedback;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Net
{
    /// <summary>
    /// The <c>fulfil-order</c> and <c>dismiss-order</c> commands on the client (M1-05): their bodies (<c>slot</c> <c>null</c> names the caravan),
    /// their paths, their intents and their sentences.
    /// </summary>
    public sealed class MerchantOrderCommandTests
    {
        /// <summary>An id used by every test.</summary>
        private static readonly Guid RequestId = new Guid("6f1c0000-0000-4000-8000-000000000005");

        /// <summary>A fulfil's body has the request id, the Trading Post, the slot and the order number, and nothing else: no goods, no price.</summary>
        [Test]
        public void FulfilBody_HasTheBuildingTheSlotAndTheNumber()
        {
            string text = new ApiJson().Serialize(new FulfilOrderRequestDto(RequestId, 2, 0, 1));

            Assert.That(text, Is.EqualTo("{\"requestId\":\"6f1c0000-0000-4000-8000-000000000005\",\"buildingId\":2,\"slot\":0,\"orderNumber\":1}"));
        }

        /// <summary>The caravan's fulfil sends <c>slot</c> as JSON <c>null</c> (<c>05</c>, M1-05 decision 13).</summary>
        [Test]
        public void FulfilBody_TheCaravanHasANullSlot()
        {
            string text = new ApiJson().Serialize(new FulfilOrderRequestDto(RequestId, 2, null, 1));

            Assert.That(text, Is.EqualTo("{\"requestId\":\"6f1c0000-0000-4000-8000-000000000005\",\"buildingId\":2,\"slot\":null,\"orderNumber\":1}"));
        }

        /// <summary>A dismiss's body has the request id, the slot and the order number: no building, nothing paid.</summary>
        [Test]
        public void DismissBody_HasTheSlotAndTheNumber()
        {
            string text = new ApiJson().Serialize(new DismissOrderRequestDto(RequestId, 1, 2));

            Assert.That(text, Is.EqualTo("{\"requestId\":\"6f1c0000-0000-4000-8000-000000000005\",\"slot\":1,\"orderNumber\":2}"));
        }

        /// <summary>The client posts a fulfil to <c>/commands/fulfil-order</c> with the token and reads the snapshot that comes back.</summary>
        [Test]
        public async Task FulfilOrderAsync_PostsToItsPath()
        {
            FakeTransport transport = new FakeTransport().Answer(200, Fixtures.Read("snapshot-command-fulfil-order.json"));
            ApiClient client = NewClient(transport);

            ApiResult<CitySnapshotDto> result = await client.FulfilOrderAsync(new FulfilOrderRequestDto(RequestId, 2, 2, 3), CancellationToken.None);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value!.City.Orders!.Slots[2].RefillAt, Is.EqualTo(6526));
            Assert.That((transport.Requests[0].Method, transport.Requests[0].Url, transport.Requests[0].AccessToken), Is.EqualTo(("POST", "http://localhost:8080/api/v1/commands/fulfil-order", "tok")));
        }

        /// <summary>The client posts a dismiss to <c>/commands/dismiss-order</c> with the token and reads the snapshot that comes back.</summary>
        [Test]
        public async Task DismissOrderAsync_PostsToItsPath()
        {
            FakeTransport transport = new FakeTransport().Answer(200, Fixtures.Read("snapshot-command-dismiss-order.json"));
            ApiClient client = NewClient(transport);

            ApiResult<CitySnapshotDto> result = await client.DismissOrderAsync(new DismissOrderRequestDto(RequestId, 1, 2), CancellationToken.None);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That((transport.Requests[0].Method, transport.Requests[0].Url, transport.Requests[0].AccessToken), Is.EqualTo(("POST", "http://localhost:8080/api/v1/commands/dismiss-order", "tok")));
        }

        /// <summary>
        /// A fulfil intent is its building, slot and order: two taps on one card are one intent (a double tap sends once); another card, slot
        /// or building is another; the caravan's has no slot; each prints as a call.
        /// </summary>
        [Test]
        public void FulfilIntent_IsTheBuildingTheSlotAndTheOrder()
        {
            CommandIntent card = CommandIntent.FulfilOrder(2, 0, 1);
            CommandIntent caravan = CommandIntent.FulfilCaravan(2, 1);

            Assert.That(card, Is.EqualTo(CommandIntent.FulfilOrder(2, 0, 1)));
            Assert.That(card, Is.Not.EqualTo(CommandIntent.FulfilOrder(2, 0, 4)));
            Assert.That(card, Is.Not.EqualTo(CommandIntent.FulfilOrder(5, 0, 1)));
            Assert.That(card, Is.Not.EqualTo(caravan));
            Assert.That((card.Kind, card.BuildingId, card.OrderSlot, card.OrderNumber), Is.EqualTo((CommandKind.FulfilOrder, 2, (int?)0, 1L)));
            Assert.That((caravan.Kind, caravan.BuildingId, caravan.OrderSlot, caravan.OrderNumber), Is.EqualTo((CommandKind.FulfilOrder, 2, (int?)null, 1L)));
            Assert.That(card.ToString(), Is.EqualTo("FulfilOrder(building 2, slot 0, order 1)"));
            Assert.That(caravan.ToString(), Is.EqualTo("FulfilOrder(building 2, caravan, order 1)"));
        }

        /// <summary>A dismiss intent is its slot and order; it differs from a fulfil of the same card and prints as a call.</summary>
        [Test]
        public void DismissIntent_IsTheSlotAndTheOrder()
        {
            CommandIntent dismiss = CommandIntent.DismissOrder(1, 2);

            Assert.That(dismiss, Is.EqualTo(CommandIntent.DismissOrder(1, 2)));
            Assert.That(dismiss, Is.Not.EqualTo(CommandIntent.DismissOrder(1, 7)));
            Assert.That((dismiss.Kind, dismiss.OrderSlot, dismiss.OrderNumber, dismiss.ToString()), Is.EqualTo((CommandKind.DismissOrder, (int?)1, 2L, "DismissOrder(slot 1, order 2)")));
        }

        /// <summary>A slot below 0 or an order number below 1 names no card: no request is worth making.</summary>
        [Test]
        public void Intents_RefuseANegativeSlotOrANumberBelowOne()
        {
            Assert.That(() => CommandIntent.FulfilOrder(2, -1, 1), Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => CommandIntent.FulfilOrder(2, 0, 0), Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => CommandIntent.FulfilCaravan(2, 0), Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => CommandIntent.DismissOrder(-1, 1), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        /// <summary>A fulfil the server accepted says the order was fulfilled; a dismiss says it was sent away.</summary>
        [Test]
        public void Success_SaysWhatHappenedToTheOrder()
        {
            Assert.That(
                (FeedbackMessages.ForSuccess(CommandKind.FulfilOrder), FeedbackMessages.ForSuccess(CommandKind.DismissOrder)),
                Is.EqualTo(("Order fulfilled", "Order sent away")));
        }

        /// <summary>A client for <paramref name="transport"/> with a token.</summary>
        private static ApiClient NewClient(FakeTransport transport)
        {
            var client = new ApiClient("http://localhost:8080", 15, transport, allowInsecureHttp: true);
            client.SetAccessToken("tok");
            return client;
        }
    }
}
