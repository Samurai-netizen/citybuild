#nullable enable

using System;
using System.Collections;
using System.IO;
using System.Threading;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Town;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace CityBuilder.Client.Tests.PlayMode
{
    /// <summary>Checks localized prompts and the shared dialog bounds in the running UI.</summary>
    public sealed class TownDialogLocalizationTests
    {
        /// <summary>Changing locale keeps the decoration dialog's bounds and translates its body and confirmation, including research cancellation.</summary>
        [UnityTest]
        public IEnumerator TownPrompts_TranslateAndKeepTheirBounds()
        {
            Language previousLanguage = Loc.CurrentLanguage;
            var host = new GameObject("Town dialog test");
            var api = new ApiClient("http://localhost:8080", 30, new ControllableTransport(), allowInsecureHttp: true);
            var sender = new CommandSender(api, new ClientCityStore(), CommandPolicy.Default);
            string fixture = File.ReadAllText(Path.Combine(Application.dataPath, "_Project", "Tests", "Fixtures", "content.json"));
            ContentResponseDto data = new ApiJson().Deserialize<ContentResponseDto>(fixture)!;
            GameContent content = GameContentFactory.Create(ContentMapper.ToData(data)).Content!;
            TownDialog dialog = TownDialog.Create(host.transform)!;
            using var flow = new TownFlow(content, dialog, sender, CancellationToken.None);
            flow.Update(new CityState(0, 1, 1, 100, Array.Empty<Building>(), Array.Empty<ResearchId>(),
                new ActiveResearch(new ResearchId("trade_charter"), 0, 600),
                placedDecorations: new[] { new PlacedDecoration(new DecorationId("well"), 3, 3) }));
            try
            {
                Loc.SetLanguage(Language.En);
                yield return null;
                Assert.That(flow.AskPutAway(new GridCoordinate(3, 3)), Is.True);
                yield return null;
                yield return null;
                VisualElement root = dialog.Root!;
                VisualElement card = root.Q("town-card");
                Button confirm = root.Q<Button>(TownDialog.ConfirmName);
                Rect english = card.worldBound;
                Assert.That(english.height, Is.Positive);
                Assert.That(confirm.text, Is.EqualTo("Put away"));

                Loc.SetLanguage(Language.Ru);
                Assert.That(flow.AskPutAway(new GridCoordinate(3, 3)), Is.True);
                yield return null;
                yield return null;
                Assert.That(confirm.text, Is.EqualTo("Убрать украшение"));
                Assert.That(root.Q<Label>(TownDialog.TextName).text, Does.Contain("Украшения"));
                Assert.That(card.worldBound, Is.EqualTo(english));

                flow.AskCancelResearch();
                yield return null;
                Assert.That(confirm.text, Is.EqualTo("Отменить исследование"));
                Assert.That(card.worldBound, Is.EqualTo(english));
            }
            finally
            {
                Loc.ResetToResources(previousLanguage);
                Object.DestroyImmediate(host);
            }
        }
    }
}
