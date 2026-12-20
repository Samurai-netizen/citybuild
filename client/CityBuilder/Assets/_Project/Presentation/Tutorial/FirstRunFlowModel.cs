#nullable enable

using System;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Tutorial
{
    /// <summary>Stage of the first-run opening flow (M1-10 part C).</summary>
    public enum FirstRunStage
    {
        /// <summary>Not active (returning account, skipped, or already completed).</summary>
        Inactive,

        /// <summary>Showing one of the three opening premise cards (<c>premise_1..3</c>).</summary>
        Premise,

        /// <summary>Showing the name-your-town moment.</summary>
        NameTown,
    }

    /// <summary>Immutable data for one premise card of the opening sequence (M1-10 part C).</summary>
    public sealed class PremiseCardModel : IEquatable<PremiseCardModel>
    {
        /// <summary>Creates a premise card.</summary>
        public PremiseCardModel(int index, string pictureResourcePath, string title, string body, string nextButtonText)
        {
            Index = index;
            PictureResourcePath = pictureResourcePath;
            Title = title;
            Body = body;
            NextButtonText = nextButtonText;
        }

        /// <summary>Zero-based card index (0, 1, or 2).</summary>
        public int Index { get; }

        /// <summary>Resources path for the card illustration (<c>UI/Pictures/premise_1..3</c>).</summary>
        public string PictureResourcePath { get; }

        /// <summary>Localized card title.</summary>
        public string Title { get; }

        /// <summary>Localized card story text.</summary>
        public string Body { get; }

        /// <summary>Localized primary button text ("Next" on cards 1–2, "Name the Town" on card 3).</summary>
        public string NextButtonText { get; }

        /// <inheritdoc/>
        public bool Equals(PremiseCardModel? other) =>
            other != null
            && Index == other.Index
            && PictureResourcePath == other.PictureResourcePath
            && Title == other.Title
            && Body == other.Body
            && NextButtonText == other.NextButtonText;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => Equals(obj as PremiseCardModel);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Index, PictureResourcePath, Title, Body, NextButtonText);
    }

    /// <summary>
    /// State machine for the first-run opening sequence (M1-10 part C): three short premise cards followed by the name-your-town
    /// moment. Starts only for a fresh Era I town (Chapter 1 open, town unnamed, no buildings placed, tutorial not skipped), so
    /// returning accounts never see it. Pure C#; no Unity objects.
    /// </summary>
    public sealed class FirstRunFlowModel
    {
        /// <summary>Total number of opening premise cards (AR-M1-10: <c>premise_1..3</c>).</summary>
        public const int CardCount = 3;

        /// <summary>Raised whenever <see cref="Stage"/> or <see cref="CardIndex"/> changes.</summary>
        public event Action? Changed;

        /// <summary>Current stage of the first-run sequence.</summary>
        public FirstRunStage Stage { get; private set; } = FirstRunStage.Inactive;

        /// <summary>Current premise card index (0..2) while <see cref="Stage"/> is <see cref="FirstRunStage.Premise"/>.</summary>
        public int CardIndex { get; private set; }

        /// <summary>Whether the first-run sequence has already been started or finished in this session.</summary>
        public bool HasTriggered { get; private set; }

        /// <summary>Returns whether a newly loaded snapshot should trigger the first-run opening sequence.</summary>
        public static bool ShouldStart(GameContent content, CityState city, ChronicleSnapshot? chronicle, bool tutorialSkipped)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            return !tutorialSkipped
                && content.Chapters.Count > 0
                && chronicle != null
                && chronicle.OpenChapter == 1
                && !city.Chronicle.TownNamed
                && city.Buildings.Count == 0;
        }

        /// <summary>Begins the premise sequence once if <see cref="ShouldStart"/> holds and it has not triggered yet.</summary>
        /// <returns>True when the sequence started.</returns>
        public bool TryStart(GameContent content, CityState city, ChronicleSnapshot? chronicle, bool tutorialSkipped)
        {
            if (HasTriggered || !ShouldStart(content, city, chronicle, tutorialSkipped))
            {
                return false;
            }

            HasTriggered = true;
            Stage = FirstRunStage.Premise;
            CardIndex = 0;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Returns the localized card model for the current <see cref="CardIndex"/>.</summary>
        public PremiseCardModel CurrentCard()
        {
            int idx = Math.Clamp(CardIndex, 0, CardCount - 1);
            int number = idx + 1;
            string keyPrefix = "premise.card" + number;
            string nextText = idx == CardCount - 1 ? Loc.Get("premise.begin") : Loc.Get("premise.next");
            return new PremiseCardModel(
                idx,
                "UI/Pictures/premise_" + number,
                Loc.Get(keyPrefix + ".title"),
                Loc.Get(keyPrefix + ".body"),
                nextText);
        }

        /// <summary>Advances to the next premise card, or into <see cref="FirstRunStage.NameTown"/> after the third card.</summary>
        public void Next()
        {
            if (Stage != FirstRunStage.Premise)
            {
                return;
            }

            if (CardIndex + 1 < CardCount)
            {
                CardIndex++;
            }
            else
            {
                Stage = FirstRunStage.NameTown;
            }

            Changed?.Invoke();
        }

        /// <summary>Skips the remaining premise cards directly to <see cref="FirstRunStage.NameTown"/>, or closes if already naming.</summary>
        public void Skip()
        {
            if (Stage == FirstRunStage.Premise)
            {
                Stage = FirstRunStage.NameTown;
                Changed?.Invoke();
            }
            else if (Stage == FirstRunStage.NameTown)
            {
                Complete();
            }
        }

        /// <summary>Ends the first-run flow (after naming the town or choosing Later).</summary>
        public void Complete()
        {
            if (Stage == FirstRunStage.Inactive)
            {
                return;
            }

            Stage = FirstRunStage.Inactive;
            Changed?.Invoke();
        }
    }
}
