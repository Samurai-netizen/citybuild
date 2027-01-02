#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Tutorial;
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
    /// <summary>First-launch naming with the real UI tree and successive city updates (CR-0023).</summary>
    public sealed class FirstRunOverlayTests
    {
        /// <summary>The guide follows the next usable control as the name draft changes and submits once.</summary>
        [UnityTest]
        public IEnumerator NameTown_CityRefreshPreservesDraftAndSubmitsOnce()
        {
            string json = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Tests/Fixtures/content.json"));
            var dto = new ApiJson().Deserialize<ContentResponseDto>(json)!;
            GameContent content = GameContentFactory.Create(ContentMapper.ToData(dto)).Content!;
            var city = CityFactory.CreateStarterCity(content);
            var flow = new FirstRunFlowModel();
            var host = new GameObject("First launch");
            try
            {
                var overlay = FirstRunOverlay.Create(host.transform, flow)!;
                var submissions = new List<string>();
                overlay.TownNameSubmitted += submissions.Add;
                overlay.SetTownContext(content, city);
                var chapter = new ChronicleSnapshot(1, Array.Empty<GoalProgress>());
                Assert.That(flow.TryStart(content, city, chapter, tutorialSkipped: false), Is.True);
                yield return null;

                VisualElement root = overlay.GetComponent<UIDocument>().rootVisualElement;
                Button next = root.Q<Button>(FirstRunOverlay.PremiseNextName);
                Assert.That(next.ClassListContains("firstrun-guide-target"), Is.True);
                flow.Skip();
                yield return null;
                TextField input = root.Q<TextField>(FirstRunOverlay.NameInputName);
                Button confirm = root.Q<Button>(FirstRunOverlay.NameConfirmName);
                Assert.That(input.ClassListContains("firstrun-guide-target"), Is.True);
                Assert.That(confirm.ClassListContains("firstrun-guide-target"), Is.False);
                input.value = "Новый Город";
                Assert.That(input.ClassListContains("firstrun-guide-target"), Is.False);
                Assert.That(confirm.ClassListContains("firstrun-guide-target"), Is.True);
                Assert.That(confirm.enabledSelf, Is.True);
                overlay.SetTownContext(content, CityFactory.CreateStarterCity(content));
                Assert.That(confirm.enabledSelf, Is.True);
                input.value = string.Empty;
                overlay.SetTownContext(content, city);
                Assert.That(input.value, Is.Empty);
                Assert.That(confirm.enabledSelf, Is.False);
                Assert.That(input.ClassListContains("firstrun-guide-target"), Is.True);
                Assert.That(confirm.ClassListContains("firstrun-guide-target"), Is.False);
                input.value = "Иван-город";
                overlay.SetTownContext(content, city);
                using (var submit = NavigationSubmitEvent.GetPooled())
                {
                    submit.target = confirm;
                    confirm.SendEvent(submit);
                }

                yield return null;
                Assert.That(submissions, Is.EqualTo(new[] { "Иван-город" }));
                Assert.That(flow.Stage, Is.EqualTo(FirstRunStage.Inactive));
            }
            finally
            {
                Object.Destroy(host);
            }
        }
    }
}
