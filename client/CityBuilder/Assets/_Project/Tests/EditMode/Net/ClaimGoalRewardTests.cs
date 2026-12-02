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
    /// The <c>claim-goal-reward</c> command on the client (M1-04): its body, its path, its intent and its sentence.
    /// </summary>
    public sealed class ClaimGoalRewardTests
    {
        /// <summary>An id used by every test.</summary>
        private static readonly Guid RequestId = new Guid("6f1c0000-0000-4000-8000-000000000004");

        /// <summary>The body has the request id and the goal id, and nothing else: no coins, no time.</summary>
        [Test]
        public void Body_HasTheGoalOnly()
        {
            string text = new ApiJson().Serialize(new ClaimGoalRewardRequestDto(RequestId, "c1_cottage"));

            Assert.That(text, Is.EqualTo("{\"requestId\":\"6f1c0000-0000-4000-8000-000000000004\",\"goalId\":\"c1_cottage\"}"));
        }

        /// <summary>The client posts it to <c>/commands/claim-goal-reward</c> with the token and reads the snapshot that comes back.</summary>
        [Test]
        public async Task ClaimGoalRewardAsync_PostsToItsPath()
        {
            FakeTransport transport = new FakeTransport().Answer(200, Fixtures.Read("snapshot-command-claim-goal-reward.json"));
            var client = new ApiClient("http://localhost:8080", 15, transport, allowInsecureHttp: true);
            client.SetAccessToken("tok");

            ApiResult<CitySnapshotDto> result = await client.ClaimGoalRewardAsync(new ClaimGoalRewardRequestDto(RequestId, "c1_cottage"), CancellationToken.None);

            Assert.That(result.IsSuccess, Is.True);
            Assert.That((transport.Requests[0].Method, transport.Requests[0].Url, transport.Requests[0].AccessToken), Is.EqualTo(("POST", "http://localhost:8080/api/v1/commands/claim-goal-reward", "tok")));
        }

        /// <summary>Two claims of one goal are the same intent (a double tap sends once); another goal's is not; it prints as a call; a blank id is refused.</summary>
        [Test]
        public void Intent_IsTheGoal()
        {
            CommandIntent claim = CommandIntent.ClaimGoalReward("c1_cottage");

            Assert.That(claim, Is.EqualTo(CommandIntent.ClaimGoalReward("c1_cottage")));
            Assert.That(claim, Is.Not.EqualTo(CommandIntent.ClaimGoalReward("c1_woodcutter")));
            Assert.That((claim.Kind, claim.ContentId, claim.ToString()), Is.EqualTo((CommandKind.ClaimGoalReward, "c1_cottage", "ClaimGoalReward(c1_cottage)")));
            Assert.That(() => CommandIntent.ClaimGoalReward(" "), Throws.ArgumentException);
        }

        /// <summary>A claim the server accepted says so.</summary>
        [Test]
        public void Success_SaysTheRewardWasClaimed()
        {
            Assert.That(FeedbackMessages.ForSuccess(CommandKind.ClaimGoalReward), Is.EqualTo("Reward claimed"));
        }
    }
}
