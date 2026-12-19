#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Chronicle
{
    /// <summary>
    /// The Chronicle on the screen (M1-04): a thin component over a <see cref="ChronicleScreenModel"/> and a <see cref="ChronicleTrackerModel"/>.
    /// It loads <c>UI/Chronicle</c> and <c>UI/ChronicleGoal</c> from <c>Resources</c>. The goal tracker under the HUD shows the next goal and a
    /// badge with the rewards ready, and opens and closes the sheet; the sheet lists the chapters with one card per goal of an opened chapter and
    /// scrolls up and down only (OD-17). A press on Claim only raises <see cref="ClaimRequested"/> with the goal's id: what is sent is the flow's,
    /// and nothing here calls the server. Opening the sheet raises <see cref="Opened"/> so the other menus close (<see cref="MenuGroup"/>,
    /// OD-16). <c>GameRoot</c> creates it once the start has connected, with <see cref="Create"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChronicleScreen : MonoBehaviour
    {
        /// <summary>The screen layout (UXML), loaded by name from <c>Assets/_Project/Resources</c>.</summary>
        private const string LayoutPath = "UI/Chronicle";

        /// <summary>The layout of one goal, cloned once per goal of an opened chapter.</summary>
        private const string GoalLayoutPath = "UI/ChronicleGoal";

        /// <summary>The panel settings the UI shares with the other screens.</summary>
        private const string PanelSettingsPath = "UI/PanelSettings";

        /// <summary>The root's padding in panel units before the safe area is added.</summary>
        private const float BasePadding = 8f;

        /// <summary>
        /// Over the inspector (0.8, which hides the tracker anyway) and under the research screen (0.9), the build menu (1) and the welcome-back
        /// report (2.5): the tracker stands where the research sheet opens, so the sheet covers it rather than the other way round.
        /// </summary>
        public const float SortingOrder = 0.85f;

        /// <summary>The name of the root element in <c>Chronicle.uxml</c>.</summary>
        public const string RootName = "chronicle-root";

        /// <summary>The name of the sheet that is shown and hidden.</summary>
        public const string PanelName = "chronicle-panel";

        /// <summary>The name of the sheet's title.</summary>
        public const string TitleName = "chronicle-title";

        /// <summary>The name of the element the chapters go into.</summary>
        public const string ChaptersName = "chronicle-chapters";

        /// <summary>The name of the scroll view around the chapters.</summary>
        public const string ScrollName = "chronicle-scroll";

        /// <summary>The name of the sheet's close button.</summary>
        public const string CloseName = "chronicle-close";

        /// <summary>The name of the goal tracker, the button that opens and closes the sheet.</summary>
        public const string TrackerName = "chronicle-tracker";

        /// <summary>The name of the tracker's goal sentence.</summary>
        public const string TrackerTitleName = "chronicle-tracker-title";

        /// <summary>The name of the tracker's progress.</summary>
        public const string TrackerProgressName = "chronicle-tracker-progress";

        /// <summary>The name of the tracker's badge with the rewards ready to claim.</summary>
        public const string TrackerBadgeName = "chronicle-tracker-badge";

        /// <summary>The name of the root element of one goal in <c>ChronicleGoal.uxml</c>.</summary>
        public const string GoalName = "chronicle-goal";

        /// <summary>The name of a goal's sentence.</summary>
        public const string GoalTextName = "chronicle-goal-text";

        /// <summary>The name of a goal's reward.</summary>
        public const string GoalRewardName = "chronicle-goal-reward";

        /// <summary>The name of a goal's progress.</summary>
        public const string GoalProgressName = "chronicle-goal-progress";

        /// <summary>The name of a goal's note (why Claim is off).</summary>
        public const string GoalNoteName = "chronicle-goal-note";

        /// <summary>The name of a goal's Claim button.</summary>
        public const string GoalClaimName = "chronicle-goal-claim";

        /// <summary>The USS class of the sheet while it is closed.</summary>
        private const string HiddenClass = UiKit.Hidden;

        /// <summary>The USS class of the tracker while it is hidden.</summary>
        private const string TrackerHiddenClass = UiKit.Hidden;

        /// <summary>The goal elements, in the order of the model's chapters and goals.</summary>
        private readonly List<GoalElements> _goals = new List<GoalElements>();

        /// <summary>The chapter title labels, in the order of the model's chapters.</summary>
        private readonly List<Label> _chapterTitle = new List<Label>();

        /// <summary>The chapter status labels, in the order of the model's chapters.</summary>
        private readonly List<Label> _chapterStatus = new List<Label>();

        /// <summary>The goal layout; null before <see cref="Create"/>.</summary>
        private VisualTreeAsset? _goalLayout;

        /// <summary>The UI document of the screen; null before <see cref="Create"/> made it.</summary>
        private UIDocument? _document;

        /// <summary>What the sheet shows now, or null before the first <see cref="Show"/>.</summary>
        private ChronicleScreenModel? _model;

        /// <summary>What the tracker shows now, or null before the first <see cref="ShowTracker"/>.</summary>
        private ChronicleTrackerModel? _tracker;

        /// <summary>The chapters with their status and goal ids, such as <c>1:Open:c1_a,c1_b|2:Locked:</c>; the elements are made again when it changes.</summary>
        private string _structure = string.Empty;

        /// <summary>The elements the screen writes to; null until <c>Start</c> found them.</summary>
        private Elements? _elements;

        /// <summary>Whether the sheet is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Whether the tracker is hidden because a building's menu is open (<see cref="SetDockHidden"/>).</summary>
        public bool IsDockHidden { get; private set; }

        /// <summary>Raised when the player presses Claim on a goal whose button works; the argument is the goal's id.</summary>
        public event Action<string>? ClaimRequested;

        /// <summary>Raised when the sheet goes from closed to open (never for a call that changes nothing), so the other menus can close (<see cref="MenuGroup"/>).</summary>
        public event Action? Opened;

        /// <summary>What the sheet shows now; null before the first <see cref="Show"/>.</summary>
        public ChronicleScreenModel? Model => _model;

        /// <summary>What the tracker shows now; null before the first <see cref="ShowTracker"/>.</summary>
        public ChronicleTrackerModel? Tracker => _tracker;

        /// <summary>The root of the screen's element tree; null when the layout was not loaded.</summary>
        public VisualElement? Root => _document == null ? null : _document.rootVisualElement;

        /// <summary>
        /// Makes the screen: a child object of <paramref name="parent"/> with a <see cref="UIDocument"/> of the shared panel settings. The
        /// elements are found in <c>Start</c>, when the document's tree exists. Returns null, after logging one error that names the assets,
        /// when one is missing.
        /// </summary>
        /// <param name="parent">The object the screen's object goes under.</param>
        public static ChronicleScreen? Create(Transform parent)
        {
            var panelSettings = Resources.Load<PanelSettings>(PanelSettingsPath);
            var layout = Resources.Load<VisualTreeAsset>(LayoutPath);
            var goalLayout = Resources.Load<VisualTreeAsset>(GoalLayoutPath);
            if (panelSettings == null || layout == null || goalLayout == null)
            {
                ClientLog.Error(
                    "ChronicleScreen: cannot show the Chronicle, an asset is missing under Assets/_Project/Resources: " +
                    $"{PanelSettingsPath} {(panelSettings == null ? "missing" : "found")}, " +
                    $"{LayoutPath} {(layout == null ? "missing" : "found")}, " +
                    $"{GoalLayoutPath} {(goalLayout == null ? "missing" : "found")}.");
                return null;
            }

            // A UIDocument builds its tree when it is enabled, so it gets its settings while the object is still inactive.
            var screenObject = new GameObject("Chronicle Screen");
            screenObject.transform.SetParent(parent, false);
            screenObject.SetActive(false);
            var screen = screenObject.AddComponent<ChronicleScreen>();
            screen._goalLayout = goalLayout;
            screen._document = screenObject.AddComponent<UIDocument>();
            screen._document.panelSettings = panelSettings;
            screen._document.visualTreeAsset = layout;
            screen._document.sortingOrder = SortingOrder;
            screenObject.SetActive(true);
            return screen;
        }

        /// <summary>Shows <paramref name="model"/> in the sheet; a model equal to the one shown changes nothing.</summary>
        /// <param name="model">What to show.</param>
        /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
        public void Show(ChronicleScreenModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            if (Equals(_model, model))
            {
                return;
            }

            _model = model;
            Refresh();
        }

        /// <summary>Shows <paramref name="model"/> in the tracker; a model equal to the one shown changes nothing.</summary>
        /// <param name="model">What to show.</param>
        /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
        public void ShowTracker(ChronicleTrackerModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            if (Equals(_tracker, model))
            {
                return;
            }

            _tracker = model;
            WriteTracker();
        }

        /// <summary>Re-applies localized texts on the sheet title, static labels, chapters, and tracker after a language switch.</summary>
        public void RefreshLanguage()
        {
            UxmlLocalizer.Apply(Root);
            if (_elements != null)
            {
                _elements.Title.text = ChronicleScreenModel.TitleText;
            }

            Refresh();
        }

        /// <summary>Opens or closes the sheet; the tracker hides while it is open. Opening a closed sheet raises <see cref="Opened"/>.</summary>
        public void SetOpen(bool open)
        {
            bool opens = open && !IsOpen;
            IsOpen = open;
            Elements? e = _elements;
            if (e != null)
            {
                e.Panel.EnableInClassList(HiddenClass, !open);
                WriteTracker();
            }

            if (opens)
            {
                Opened?.Invoke();
            }
        }

        /// <summary>Hides the tracker while a building's menu is open, as the dock's buttons are (CR-0008 D22); false brings it back.</summary>
        /// <param name="hidden">Whether a building's menu is open.</param>
        public void SetDockHidden(bool hidden)
        {
            IsDockHidden = hidden;
            WriteTracker();
        }

        /// <summary>The player pressed Claim on the goal <paramref name="id"/>: what a finger on the button does, as a call. Does nothing unless the model allows it.</summary>
        /// <returns>True when <see cref="ClaimRequested"/> was raised.</returns>
        public bool PressClaim(string id)
        {
            GoalCardModel? goal = FindGoal(id);
            if (goal == null || !goal.ShowsClaim || !goal.ClaimEnabled)
            {
                return false;
            }

            ClaimRequested?.Invoke(id);
            return true;
        }

        /// <summary>The Claim button of the goal <paramref name="id"/>, for a test to read; null when the sheet shows no such goal.</summary>
        public Button? ClaimButton(string id)
        {
            for (int index = 0; index < _goals.Count; index++)
            {
                if (_goals[index].Id == id)
                {
                    return _goals[index].Claim;
                }
            }

            return null;
        }

        /// <summary>Whether a screen position (pixels, origin bottom left) is over the sheet or the tracker. The ground ignores a press there.</summary>
        public bool IsOverUi(Vector2 screenPosition)
        {
            return UiRoot.IsOver(Root, screenPosition);
        }

        /// <summary>Unity calls it before the first frame: the document's tree exists now, so the elements are found and the models are shown.</summary>
        private void Start()
        {
            VisualElement? root = Root;
            Elements? elements = root == null ? null : Elements.Find(root);
            if (root == null || elements == null)
            {
                ClientLog.Error("ChronicleScreen: the layout lacks one of its elements (" + RootName + ", " + PanelName + ", ... see the name constants).");
                return;
            }

            _elements = elements;
            elements.Title.text = ChronicleScreenModel.TitleText;
            elements.Tracker.clicked += () => SetOpen(!IsOpen);
            elements.Close.clicked += () => SetOpen(false);
            UiRoot.BindAndPadBySafeArea(root, BasePadding);
            UxmlLocalizer.Apply(root);
            SetOpen(IsOpen);
            Refresh();
        }

        /// <summary>Writes the tracker's words, its badge, and whether it shows (not while the sheet is open or a building's menu is).</summary>
        private void WriteTracker()
        {
            Elements? e = _elements;
            ChronicleTrackerModel? tracker = _tracker;
            if (e == null)
            {
                return;
            }

            bool shown = tracker != null && tracker.IsShown && !IsOpen && !IsDockHidden;
            e.Tracker.EnableInClassList(TrackerHiddenClass, !shown);
            if (tracker == null)
            {
                return;
            }

            e.TrackerTitle.text = tracker.Title;
            SetLine(e.TrackerProgress, tracker.ProgressText);
            SetLine(e.TrackerBadge, tracker.ReadyCount > 0 ? tracker.ReadyCount.ToString(CultureInfo.InvariantCulture) : string.Empty);
        }

        /// <summary>Writes the model's words into the elements; makes the chapter and goal elements again when the structure changed.</summary>
        private void Refresh()
        {
            Elements? e = _elements;
            ChronicleScreenModel? model = _model;
            WriteTracker();
            if (e == null || model == null)
            {
                return;
            }

            e.Title.text = ChronicleScreenModel.TitleText;
            string structure = StructureOf(model);
            if (structure != _structure)
            {
                _structure = structure;
                Build(e, model);
            }

            int goal = 0;
            for (int chapter = 0; chapter < model.Chapters.Count && chapter < _chapterStatus.Count; chapter++)
            {
                if (chapter < _chapterTitle.Count)
                {
                    _chapterTitle[chapter].text = model.Chapters[chapter].Title;
                }

                _chapterStatus[chapter].text = model.Chapters[chapter].StatusText;
                foreach (GoalCardModel card in model.Chapters[chapter].Goals)
                {
                    if (goal < _goals.Count)
                    {
                        Write(_goals[goal], card);
                    }

                    goal++;
                }
            }
        }

        /// <summary>A text of the chapters' numbers, statuses and goal ids, equal for two models that need the same elements.</summary>
        private static string StructureOf(ChronicleScreenModel model)
        {
            var text = new StringBuilder();
            foreach (ChapterModel chapter in model.Chapters)
            {
                text.Append(chapter.Number).Append(':').Append(chapter.Status).Append(':');
                foreach (GoalCardModel goal in chapter.Goals)
                {
                    text.Append(goal.Id).Append(',');
                }

                text.Append('|');
            }

            return text.ToString();
        }

        /// <summary>Empties the list and makes, for each chapter, a heading with its title and status and one goal element per goal.</summary>
        private void Build(Elements e, ChronicleScreenModel model)
        {
            e.Chapters.Clear();
            _goals.Clear();
            _chapterTitle.Clear();
            _chapterStatus.Clear();
            foreach (ChapterModel chapter in model.Chapters)
            {
                var heading = new VisualElement();
                heading.AddToClassList("chronicle-chapter");
                heading.EnableInClassList("chronicle-chapter--locked", chapter.Status == ChapterStatus.Locked);
                var title = new Label(chapter.Title);
                title.AddToClassList("chronicle-chapter-title");
                title.AddToClassList("t-heading");
                var status = new Label(chapter.StatusText);
                status.AddToClassList("chronicle-chapter-status");
                status.AddToClassList("t-small");
                heading.Add(title);
                heading.Add(status);
                BookSurface.Apply(heading);
                e.Chapters.Add(heading);
                _chapterTitle.Add(title);
                _chapterStatus.Add(status);
                foreach (GoalCardModel goal in chapter.Goals)
                {
                    GoalElements elements = MakeGoal(goal.Id);
                    BookSurface.Apply(elements.Root);
                    e.Chapters.Add(elements.Root);
                    _goals.Add(elements);
                }
            }
        }

        /// <summary>Clones the goal layout for the goal <paramref name="id"/> and hooks its Claim button to <see cref="PressClaim"/>.</summary>
        private GoalElements MakeGoal(string id)
        {
            VisualElement clone = _goalLayout!.Instantiate();
            UxmlLocalizer.Apply(clone);
            var goal = new GoalElements
            {
                Id = id,
                Root = clone.Q<VisualElement>(GoalName),
                Text = clone.Q<Label>(GoalTextName),
                Reward = clone.Q<Label>(GoalRewardName),
                Progress = clone.Q<Label>(GoalProgressName),
                Note = clone.Q<Label>(GoalNoteName),
                Claim = clone.Q<Button>(GoalClaimName),
            };
            goal.Claim.clicked += () => PressClaim(id);
            return goal;
        }

        /// <summary>Writes one goal's words, marks its state, and shows its Claim button only while its reward waits.</summary>
        private static void Write(GoalElements goal, GoalCardModel model)
        {
            goal.Text.text = model.Text;
            SetLine(goal.Reward, model.RewardText);
            SetLine(goal.Progress, model.ProgressText);
            SetLine(goal.Note, model.ClaimNote);
            goal.Root.EnableInClassList("card--done", model.Status == GoalStatus.Completed || model.Status == GoalStatus.Claimed);
            goal.Root.EnableInClassList("chronicle-goal--claimed", model.Status == GoalStatus.Claimed);
            goal.Claim.style.display = model.ShowsClaim ? DisplayStyle.Flex : DisplayStyle.None;
            goal.Claim.SetEnabled(model.ClaimEnabled);
        }

        /// <summary>Sets a label's text and hides the label when the text is empty, so an empty line takes no room.</summary>
        private static void SetLine(Label label, string text)
        {
            label.text = text;
            label.style.display = text.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>The card of the goal <paramref name="id"/>, or null when the sheet shows no such goal.</summary>
        private GoalCardModel? FindGoal(string id)
        {
            if (_model == null)
            {
                return null;
            }

            foreach (ChapterModel chapter in _model.Chapters)
            {
                foreach (GoalCardModel goal in chapter.Goals)
                {
                    if (goal.Id == id)
                    {
                        return goal;
                    }
                }
            }

            return null;
        }

        /// <summary>The elements of one goal on the screen, found once when the goal is made.</summary>
        private sealed class GoalElements
        {
            /// <summary>The goal's id.</summary>
            public string Id = string.Empty;

            /// <summary>The goal's root element.</summary>
            public VisualElement Root = null!;

            /// <summary>The labels the screen writes.</summary>
            public Label Text = null!, Reward = null!, Progress = null!, Note = null!;

            /// <summary>The Claim button.</summary>
            public Button Claim = null!;
        }

        /// <summary>The elements of the screen layout the screen writes to, found by name once.</summary>
        private sealed class Elements
        {
            /// <summary>The sheet that is shown and hidden, and the element the chapters go into.</summary>
            public VisualElement Panel = null!, Chapters = null!;

            /// <summary>The sheet's title and the tracker's labels.</summary>
            public Label Title = null!, TrackerTitle = null!, TrackerProgress = null!, TrackerBadge = null!;

            /// <summary>The tracker and the sheet's close button.</summary>
            public Button Tracker = null!, Close = null!;

            /// <summary>Finds every element in <paramref name="root"/>; null when one is missing.</summary>
            public static Elements? Find(VisualElement root)
            {
                var found = new Elements
                {
                    Panel = root.Q<VisualElement>(PanelName),
                    Chapters = root.Q<VisualElement>(ChaptersName),
                    Title = root.Q<Label>(TitleName),
                    TrackerTitle = root.Q<Label>(TrackerTitleName),
                    TrackerProgress = root.Q<Label>(TrackerProgressName),
                    TrackerBadge = root.Q<Label>(TrackerBadgeName),
                    Tracker = root.Q<Button>(TrackerName),
                    Close = root.Q<Button>(CloseName),
                };
                bool complete = found.Panel != null && found.Chapters != null && found.Title != null && found.TrackerTitle != null
                    && found.TrackerProgress != null && found.TrackerBadge != null && found.Tracker != null && found.Close != null;
                return complete ? found : null;
            }
        }
    }
}
