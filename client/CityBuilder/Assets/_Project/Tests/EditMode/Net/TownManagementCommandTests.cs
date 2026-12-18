#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Feedback;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Net
{
    /// <summary>
    /// The six town-management commands on the client (M1-06): <c>rename-city</c>, <c>move-building</c>, <c>demolish-building</c>,
    /// <c>place-decoration</c>, <c>put-away-decoration</c> and <c>cancel-research</c>. Their bodies (only their fields), their paths, their
    /// intents and their sentences.
    /// </summary>
    public sealed class TownManagementCommandTests
    {
        /// <summary>An id used by every test.</summary>
        private static readonly Guid RequestId = new Guid("6f1c0000-0000-4000-8000-000000000006");

        /// <summary>The request id as JSON writes it, at the start of every body.</summary>
        private const string Id = "{\"requestId\":\"6f1c0000-0000-4000-8000-000000000006\"";

        /// <summary>Each body has the request id and the command's own fields, in the order of <c>05</c>, and nothing else: no cost, no refund.</summary>
        [Test]
        public void Bodies_HaveOnlyTheirFields()
        {
            var json = new ApiJson();

            Assert.That(json.Serialize(new RenameCityRequestDto(RequestId, "Ashby on Lea")), Is.EqualTo(Id + ",\"name\":\"Ashby on Lea\"}"));
            Assert.That(json.Serialize(new MoveBuildingRequestDto(RequestId, 3, 6, 5)), Is.EqualTo(Id + ",\"buildingId\":3,\"x\":6,\"y\":5}"));
            Assert.That(json.Serialize(new DemolishBuildingRequestDto(RequestId, 3, true)), Is.EqualTo(Id + ",\"buildingId\":3,\"confirmLoss\":true}"));
            Assert.That(json.Serialize(new PlaceDecorationRequestDto(RequestId, "well", 2, 7)), Is.EqualTo(Id + ",\"decorationId\":\"well\",\"x\":2,\"y\":7}"));
            Assert.That(json.Serialize(new PutAwayDecorationRequestDto(RequestId, 2, 7)), Is.EqualTo(Id + ",\"x\":2,\"y\":7}"));
            Assert.That(json.Serialize(new CancelResearchRequestDto(RequestId, "trade_charter")), Is.EqualTo(Id + ",\"researchId\":\"trade_charter\"}"));
        }

        /// <summary>Each intent, sent by the command sender, posts to its own path with the token, and the snapshot that comes back is taken.</summary>
        [TestCase("rename", "rename-city")]
        [TestCase("move", "move-building")]
        [TestCase("demolish", "demolish-building")]
        [TestCase("place", "place-decoration")]
        [TestCase("putAway", "put-away-decoration")]
        [TestCase("cancel", "cancel-research")]
        public async Task Intent_PostsToItsPath(string intentName, string path)
        {
            FakeTransport transport = new FakeTransport().Answer(200, Fixtures.Read("snapshot-command-rename-city.json"));
            ApiClient client = NewClient(transport);

            var sender = new CommandSender(client, new ClientCityStore(() => 0), CommandPolicy.Default);

            CommandOutcome outcome = await sender.SendAsync(IntentOf(intentName), CancellationToken.None);

            Assert.That(outcome.IsSuccess, Is.True, outcome.Error?.ToString());
            Assert.That(
                (transport.Requests[0].Method, transport.Requests[0].Url, transport.Requests[0].AccessToken),
                Is.EqualTo(("POST", "http://localhost:8080/api/v1/commands/" + path, "tok")));
        }

        /// <summary>
        /// Each intent is its arguments: the same arguments are one intent (a double tap sends once), others another; a demolish with and
        /// without the loss confirmed differ; each prints as a call.
        /// </summary>
        [Test]
        public void Intents_AreTheirArguments()
        {
            Assert.That(CommandIntent.RenameCity("Ashby"), Is.EqualTo(CommandIntent.RenameCity("Ashby")));
            Assert.That(CommandIntent.RenameCity("Ashby"), Is.Not.EqualTo(CommandIntent.RenameCity("Barton")));
            Assert.That(CommandIntent.MoveBuilding(3, 6, 5), Is.Not.EqualTo(CommandIntent.MoveBuilding(3, 6, 4)));
            Assert.That(CommandIntent.DemolishBuilding(3, false), Is.Not.EqualTo(CommandIntent.DemolishBuilding(3, true)));
            Assert.That(CommandIntent.PlaceDecoration("well", 2, 7), Is.Not.EqualTo(CommandIntent.PlaceDecoration("statue", 2, 7)));
            Assert.That(CommandIntent.PutAwayDecoration(2, 7), Is.Not.EqualTo(CommandIntent.PlaceDecoration("well", 2, 7)));
            Assert.That(CommandIntent.CancelResearch("masonry"), Is.Not.EqualTo(CommandIntent.StartResearch("masonry")));

            Assert.That(CommandIntent.RenameCity("Ashby").ToString(), Is.EqualTo("RenameCity(Ashby)"));
            Assert.That(CommandIntent.MoveBuilding(3, 6, 5).ToString(), Is.EqualTo("MoveBuilding(building 3 to 6,5)"));
            Assert.That(CommandIntent.DemolishBuilding(3, true).ToString(), Is.EqualTo("DemolishBuilding(building 3, loss confirmed)"));
            Assert.That(CommandIntent.DemolishBuilding(3, false).ToString(), Is.EqualTo("DemolishBuilding(building 3)"));
            Assert.That(CommandIntent.PlaceDecoration("well", 2, 7).ToString(), Is.EqualTo("PlaceDecoration(well at 2,7)"));
            Assert.That(CommandIntent.PutAwayDecoration(2, 7).ToString(), Is.EqualTo("PutAwayDecoration(2,7)"));
            Assert.That(CommandIntent.CancelResearch("masonry").ToString(), Is.EqualTo("CancelResearch(masonry)"));
            Assert.That(CommandIntent.DemolishBuilding(3, true).ConfirmLoss, Is.True);
        }

        /// <summary>A blank decoration or research id names nothing, so no request is worth making; a name is checked by the name field, not here.</summary>
        [Test]
        public void Intents_RefuseBlankIds()
        {
            Assert.That(() => CommandIntent.PlaceDecoration(" ", 2, 7), Throws.ArgumentException);
            Assert.That(() => CommandIntent.CancelResearch(""), Throws.ArgumentException);
            Assert.That(() => CommandIntent.RenameCity(null!), Throws.ArgumentNullException);
        }

        /// <summary>Each accepted command says what happened in a few words.</summary>
        [Test]
        public void Success_SaysWhatHappened()
        {
            Assert.That(FeedbackMessages.ForSuccess(CommandKind.RenameCity), Is.EqualTo("Town renamed"));
            Assert.That(FeedbackMessages.ForSuccess(CommandKind.MoveBuilding), Is.EqualTo("Building moved"));
            Assert.That(FeedbackMessages.ForSuccess(CommandKind.DemolishBuilding), Is.EqualTo("Building demolished"));
            Assert.That(FeedbackMessages.ForSuccess(CommandKind.PlaceDecoration), Is.EqualTo("Decoration placed"));
            Assert.That(FeedbackMessages.ForSuccess(CommandKind.PutAwayDecoration), Is.EqualTo("Decoration put away"));
            Assert.That(FeedbackMessages.ForSuccess(CommandKind.CancelResearch), Is.EqualTo("Research cancelled"));
        }

        /// <summary>The intent the test case names.</summary>
        private static CommandIntent IntentOf(string name)
        {
            switch (name)
            {
                case "rename":
                    return CommandIntent.RenameCity("Ashby on Lea");
                case "move":
                    return CommandIntent.MoveBuilding(3, 6, 5);
                case "demolish":
                    return CommandIntent.DemolishBuilding(3, false);
                case "place":
                    return CommandIntent.PlaceDecoration("well", 2, 7);
                case "putAway":
                    return CommandIntent.PutAwayDecoration(2, 7);
                default:
                    return CommandIntent.CancelResearch("trade_charter");
            }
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
