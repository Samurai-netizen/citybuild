#nullable enable

using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Ui
{
    /// <summary>
    /// The UI kit's names and helpers (CR-0014): the <c>Resources</c> paths of the kit templates in <c>UI/Kit/</c>, the names of the parts a view looks
    /// up inside a cloned template, the shared <c>hidden</c> class, and the few things a view does to a kit piece in C# (show or hide it, set a progress
    /// bar's fill, clone a template into a parent). The look itself is in <c>Common.uss</c>; the page <c>docs/how-to/ui-kit.md</c> says which piece to use
    /// for what. Stateless helpers.
    /// </summary>
    public static class UiKit
    {
        /// <summary>The shared class that hides an element (<c>display: none</c>); a screen needs no hidden class of its own.</summary>
        public const string Hidden = "hidden";

        /// <summary>The template of a sheet's header: its title and the round close button.</summary>
        public const string SheetHeader = "UI/Kit/SheetHeader";

        /// <summary>The template of a bottom action bar over the map (placement, roads, trips): a prompt, a detail, a hint and a row of buttons.</summary>
        public const string ActionBar = "UI/Kit/ActionBar";

        /// <summary>The template of a centred dialog over a scrim: a title, a text, and a row of buttons.</summary>
        public const string Dialog = "UI/Kit/Dialog";

        /// <summary>The template of a stepper: minus, the value, plus.</summary>
        public const string Stepper = "UI/Kit/Stepper";

        /// <summary>The template of a progress bar: the track and its fill.</summary>
        public const string Progress = "UI/Kit/Progress";

        /// <summary>The template of a timer: the time left over a progress bar (a building's job in the inspector).</summary>
        public const string Timer = "UI/Kit/Timer";

        /// <summary>The template of a row of goods: icon, name, amount.</summary>
        public const string GoodsRow = "UI/Kit/GoodsRow";

        /// <summary>The template of an empty state: a line of text and an optional button.</summary>
        public const string EmptyState = "UI/Kit/EmptyState";

        /// <summary>Every kit template, for the tests and the gallery.</summary>
        public static readonly string[] Templates = { SheetHeader, ActionBar, Dialog, Stepper, Progress, Timer, GoodsRow, EmptyState };

        /// <summary>
        /// The kit's own blocks, their variants and parts that <c>Common.uss</c> defines (named block, block--variant, block__part), for the tests and the
        /// gallery. The older shared classes (<c>btn</c>, <c>t-*</c>, <c>panel-*</c>, <c>box</c>, <c>chip-dark</c>, <c>ribbon</c>, ...) are kit too.
        /// </summary>
        public static readonly string[] Blocks =
        {
            "hidden", "layer", "layer--bottom", "layer--center", "sheet-header", "sheet-header__title", "dialog", "dialog__title",
            "dialog__buttons", "card", "card--active", "card--locked", "card--done", "card--ready", "card__head", "card__actions", "stepper", "stepper__value",
            "progress", "progress__fill", "progress--gold", "timer", "timer__text", "badge", "badge--inline", "pill", "pill--go", "pill--warn", "pill--stop",
            "pill--info", "pill--dark", "pill--plain", "dot", "dot--go", "dot--warn", "dot--stop", "toast", "toast--success", "toast--error", "goods-row", "goods-row__icon", "goods-row__name", "goods-row__amount", "goods-row--short",
            "action-bar", "action-bar__texts", "action-bar__buttons", "empty-state", "tab", "tab--active", "seal", "icon-sm", "icon-md", "icon-lg", "icon-xl",
        };

        /// <summary>A title label (sheet header, dialog).</summary>
        public const string TitleName = "kit-title";

        /// <summary>The round close button of a sheet header.</summary>
        public const string CloseName = "kit-close";

        /// <summary>The main line of an action bar.</summary>
        public const string PromptName = "kit-prompt";

        /// <summary>The detail line of an action bar (a cost, a walk).</summary>
        public const string DetailName = "kit-detail";

        /// <summary>The hint line of an action bar (why it cannot go ahead).</summary>
        public const string HintName = "kit-hint";

        /// <summary>The row a screen puts its buttons into (action bar, dialog).</summary>
        public const string ButtonsName = "kit-buttons";

        /// <summary>The text of a dialog or an empty state.</summary>
        public const string TextName = "kit-text";

        /// <summary>The optional button of an empty state.</summary>
        public const string ActionName = "kit-action";

        /// <summary>The minus button of a stepper.</summary>
        public const string MinusName = "kit-minus";

        /// <summary>The value label of a stepper.</summary>
        public const string ValueName = "kit-value";

        /// <summary>The plus button of a stepper.</summary>
        public const string PlusName = "kit-plus";

        /// <summary>The fill of a progress bar; its width is the share done.</summary>
        public const string FillName = "kit-fill";

        /// <summary>The class of a progress bar's fill: how <see cref="SetProgress"/> finds the fill of a screen's own bar, which keeps the screen's names.</summary>
        public const string FillClass = "progress__fill";

        /// <summary>The icon of a goods row.</summary>
        public const string IconName = "kit-icon";

        /// <summary>The name label of a goods row.</summary>
        public const string NameName = "kit-name";

        /// <summary>The amount label of a goods row.</summary>
        public const string AmountName = "kit-amount";

        /// <summary>Shows or hides an element by the shared <see cref="Hidden"/> class.</summary>
        /// <param name="element">The element to show or hide.</param>
        /// <param name="shown">Whether it is shown.</param>
        public static void SetShown(VisualElement element, bool shown)
        {
            bool wasHidden = element.ClassListContains(Hidden);
            element.EnableInClassList(Hidden, !shown);
            if (shown && wasHidden && element.panel != null
                && (element.ClassListContains("panel-parchment") || element.ClassListContains("sheet")))
            {
                CityBuilder.Client.Presentation.Moments.UiMotionHooks.AnimateOpen(element);
            }
        }

        /// <summary>The whole percent of <paramref name="done"/> out of <paramref name="total"/>, from 0 to 100; 0 for a total of zero or less.</summary>
        /// <param name="done">The part done, in any unit (seconds, goods).</param>
        /// <param name="total">The whole, in the same unit.</param>
        public static int Percent(long done, long total)
        {
            if (total <= 0 || done <= 0)
            {
                return 0;
            }

            // decimal holds done * 100 exactly for every long, so the share never overflows and rounds down.
            return done >= total ? 100 : (int)((decimal)done * 100 / total);
        }

        /// <summary>
        /// Sets the fill of a progress bar (a clone of <see cref="Progress"/> or <see cref="Timer"/>, or a screen's own bar whose fill has the
        /// <see cref="FillClass"/>) to the share done.
        /// </summary>
        /// <param name="progress">The progress bar.</param>
        /// <param name="done">The part done.</param>
        /// <param name="total">The whole.</param>
        public static void SetProgress(VisualElement progress, long done, long total)
        {
            VisualElement? fill = progress.Q(FillName) ?? progress.Q(className: FillClass);
            if (fill != null)
            {
                fill.style.width = Length.Percent(Percent(done, total));
            }
        }

        /// <summary>Clones a kit template into a parent and returns the template's own root (the element under the clone's container).</summary>
        /// <param name="template">One of the template paths, such as <see cref="Stepper"/>.</param>
        /// <param name="parent">The element the clone is added to.</param>
        public static VisualElement Add(string template, VisualElement parent)
        {
            var asset = Resources.Load<VisualTreeAsset>(template);
            if (asset == null)
            {
                throw new System.ArgumentException("No kit template at Resources/" + template + ".uxml", nameof(template));
            }

            int before = parent.childCount;
            asset.CloneTree(parent);
            return parent[before];
        }
    }
}
