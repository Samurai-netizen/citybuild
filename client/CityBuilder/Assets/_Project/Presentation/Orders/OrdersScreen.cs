#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Orders
{
    /// <summary>
    /// The order board on screen (M1-05): the Orders button of the dock with the badge of the cards ready to fulfil (the HUD's mark), and the
    /// sheet with one card per slot and the caravan (<c>Resources/UI/Orders.uxml</c>, <c>OrderCard.uxml</c>). It shows an
    /// <see cref="OrderBoardModel"/> and raises an event per press; it decides nothing (<see cref="OrdersFlow"/> does). A card shows the
    /// merchant's portrait from <c>Resources/UI/Portraits/por_&lt;merchant&gt;_calm</c>, or the initials on a coloured circle when there is none.
    /// </summary>
    public sealed class OrdersScreen : MonoBehaviour
    {
        /// <summary>Local browsing independent of the command state.</summary>
        private LedgerIndex _ledger = null!;

        /// <summary>The shared panel settings under <c>Resources</c>.</summary>
        private const string PanelSettingsPath = "UI/PanelSettings";

        /// <summary>The screen's layout under <c>Resources</c>.</summary>
        private const string LayoutPath = "UI/Orders";

        /// <summary>One card's layout under <c>Resources</c>.</summary>
        private const string CardLayoutPath = "UI/OrderCard";

        /// <summary>Where a merchant's portrait is under <c>Resources</c>, before its id.</summary>
        private const string PortraitPathPrefix = "UI/Portraits/por_";

        /// <summary>The calm portrait's ending (AR-M1-05 names <c>calm</c> and <c>glad</c>).</summary>
        private const string PortraitPathSuffix = "_calm";

        /// <summary>The padding around the screen before the safe area is added.</summary>
        private const float BasePadding = 8f;

        /// <summary>How many placeholder circle colours there are (<c>orders-card-portrait--0</c> … <c>--5</c>).</summary>
        private const int PortraitColours = 6;

        /// <summary>Above the inspector and the research sheet, under the toasts, as the Chronicle.</summary>
        public const float SortingOrder = 0.85f;

        /// <summary>The name of the root element.</summary>
        public const string RootName = "orders-root";

        /// <summary>The name of the sheet.</summary>
        public const string PanelName = "orders-panel";

        /// <summary>The name of the sheet's title.</summary>
        public const string TitleName = "orders-title";

        /// <summary>The name of the closed board's words.</summary>
        public const string ClosedName = "orders-closed";

        /// <summary>The name of the kit's empty state around the closed board's words, shown while the board is closed.</summary>
        public const string ClosedStateName = "orders-closed-state";

        /// <summary>The name of the next caravan's countdown.</summary>
        public const string NextCaravanName = "orders-next-caravan";

        /// <summary>The name of the scroll view that holds the selected order.</summary>
        public const string CardsName = "orders-cards";

        /// <summary>The name of the container with one visible order at a time.</summary>
        public const string RowName = "orders-row";

        /// <summary>The name of the sheet's close button.</summary>
        public const string CloseName = "orders-close";

        /// <summary>The name of the Orders button of the dock.</summary>
        public const string ToggleName = "orders-toggle";

        /// <summary>The name of the Orders button's badge.</summary>
        public const string BadgeName = "orders-badge";

        /// <summary>The name of a card's root.</summary>
        public const string CardName = "orders-card";

        /// <summary>The name of a card's portrait.</summary>
        public const string CardPortraitName = "orders-card-portrait";

        /// <summary>The name of a card's initials.</summary>
        public const string CardInitialsName = "orders-card-initials";

        /// <summary>The name of a card's merchant.</summary>
        public const string CardMerchantName = "orders-card-merchant";

        /// <summary>The name of a card's goods.</summary>
        public const string CardGoodsName = "orders-card-goods";

        /// <summary>The name of a card's price.</summary>
        public const string CardPriceName = "orders-card-price";

        /// <summary>The name of a card's decoration.</summary>
        public const string CardDecorationName = "orders-card-decoration";

        /// <summary>The name of an empty slot's countdown.</summary>
        public const string CardRefillName = "orders-card-refill";

        /// <summary>The name of a card's Fulfil button.</summary>
        public const string CardFulfilName = "orders-card-fulfil";

        /// <summary>The name of a card's Dismiss button.</summary>
        public const string CardDismissName = "orders-card-dismiss";

        /// <summary>The name of a card's note.</summary>
        public const string CardNoteName = "orders-card-note";

        /// <summary>The sheet's title.</summary>
        public static string TitleText => Loc.Get("orders.screen_title");

        /// <summary>The Orders button's word while the sheet is closed.</summary>
        public static string ToggleText => Loc.Get("orders.title");

        /// <summary>The Orders button's word while the sheet is open, as Build and Research say.</summary>
        public static string CloseText => Loc.Get("common.close");

        /// <summary>The class of a note that is news (a command on its way), not a warning.</summary>
        private const string BusyNoteClass = "orders-card-note--busy";

        /// <summary>The words of a good's Send button.</summary>
        public static string SendText => Loc.Get("trip.send");

        /// <summary>The card layout, cloned once per card.</summary>
        private VisualTreeAsset? _cardLayout;

        /// <summary>The document that shows the layout.</summary>
        private UIDocument? _document;

        /// <summary>The elements, found in <see cref="Start"/>; null before.</summary>
        private Elements? _elements;

        /// <summary>The cards on screen, in the model's order (slots, then the caravan).</summary>
        private readonly List<CardElements> _cards = new List<CardElements>();

        /// <summary>The portraits loaded so far by merchant id (null: none in Resources).</summary>
        private readonly Dictionary<string, Texture2D?> _portraits = new Dictionary<string, Texture2D?>(StringComparer.Ordinal);

        /// <summary>The model shown, or null before the first.</summary>
        private OrderBoardModel? _model;

        /// <summary>A text of the cards shown (kind and number each), so the elements are made again only when it changes.</summary>
        private string _structure = string.Empty;

        /// <summary>Whether the sheet is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Whether a building's menu is open, which hides the Orders button.</summary>
        public bool IsDockHidden { get; private set; }

        /// <summary>The player pressed Fulfil: the card's slot (null for the caravan), its order number and the Trading Post.</summary>
        public event Action<int?, long, int>? FulfilRequested;

        /// <summary>The player pressed Dismiss: the card's slot and its order number.</summary>
        public event Action<int, long>? DismissRequested;

        /// <summary>The player pressed Send on a missing good: the source, the Trading Post and the item id.</summary>
        public event Action<int, int, string>? SendGoodsRequested;

        /// <summary>The sheet opened (the menu group closes the others).</summary>
        public event Action? Opened;

        /// <summary>The sheet closed.</summary>
        public event Action? Closed;

        /// <summary>The model shown, for tests; null before the first.</summary>
        public OrderBoardModel? Model => _model;

        /// <summary>The root of the document's tree, or null before it exists.</summary>
        public VisualElement? Root => _document == null ? null : _document.rootVisualElement;

        /// <summary>The badge's text now, for tests: the ready count, or empty when none is ready.</summary>
        public string BadgeText => _elements == null ? string.Empty : _elements.Badge.text;

        /// <summary>
        /// Makes the screen: a child object of <paramref name="parent"/> with a <see cref="UIDocument"/> of the shared panel settings. The
        /// elements are found in <c>Start</c>. Returns null, after logging one error that names the assets, when one is missing.
        /// </summary>
        /// <param name="parent">The object the screen's object goes under.</param>
        public static OrdersScreen? Create(Transform parent)
        {
            var panelSettings = Resources.Load<PanelSettings>(PanelSettingsPath);
            var layout = Resources.Load<VisualTreeAsset>(LayoutPath);
            var cardLayout = Resources.Load<VisualTreeAsset>(CardLayoutPath);
            if (panelSettings == null || layout == null || cardLayout == null)
            {
                ClientLog.Error(
                    "OrdersScreen: cannot show the order board, an asset is missing under Assets/_Project/Resources: " +
                    $"{PanelSettingsPath} {(panelSettings == null ? "missing" : "found")}, " +
                    $"{LayoutPath} {(layout == null ? "missing" : "found")}, " +
                    $"{CardLayoutPath} {(cardLayout == null ? "missing" : "found")}.");
                return null;
            }

            // A UIDocument builds its tree when it is enabled, so it gets its settings while the object is still inactive.
            var screenObject = new GameObject("Orders Screen");
            screenObject.transform.SetParent(parent, false);
            screenObject.SetActive(false);
            var screen = screenObject.AddComponent<OrdersScreen>();
            screen._cardLayout = cardLayout;
            screen._document = screenObject.AddComponent<UIDocument>();
            screen._document.panelSettings = panelSettings;
            screen._document.visualTreeAsset = layout;
            screen._document.sortingOrder = SortingOrder;
            screenObject.SetActive(true);
            return screen;
        }

        /// <summary>Shows <paramref name="model"/>: the badge, and the sheet's cards.</summary>
        /// <param name="model">What to show.</param>
        /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
        public void Show(OrderBoardModel model)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            Refresh();
        }

        /// <summary>Re-applies localized texts on the sheet title, toggle button, static labels, and order cards after a language switch.</summary>
        public void RefreshLanguage()
        {
            UxmlLocalizer.Apply(Root);
            if (_elements != null)
            {
                _elements.Title.text = TitleText;
                _elements.Toggle.text = IsOpen ? CloseText : ToggleText;
            }

            Refresh();
        }

        /// <summary>Opens or closes the sheet; the Orders button says Close while it is open. Opening a closed sheet raises <see cref="Opened"/>, closing an open one <see cref="Closed"/>.</summary>
        public void SetOpen(bool open)
        {
            bool opens = open && !IsOpen;
            bool closes = !open && IsOpen;
            IsOpen = open;
            if (_elements != null)
            {
                UiKit.SetShown(_elements.Panel, open);
                UiKit.SetShown(_elements.Toggle, !open && !IsDockHidden);
                _elements.Toggle.EnableInClassList("dock-current", open);
                _elements.Toggle.text = open ? CloseText : ToggleText;
            }

            if (opens)
            {
                Opened?.Invoke();
            }

            if (closes)
            {
                Closed?.Invoke();
            }
        }

        /// <summary>Hides the Orders button while a building's menu is open, as the dock's other buttons are (CR-0008 D22); false brings it back.</summary>
        public void SetDockHidden(bool hidden)
        {
            IsDockHidden = hidden;
            if (_elements != null)
            {
                UiKit.SetShown(_elements.Toggle, !hidden && !IsOpen);
            }
        }

        /// <summary>The player pressed Fulfil on the card at <paramref name="index"/> (slots, then the caravan). Does nothing unless the model allows it.</summary>
        /// <returns>True when <see cref="FulfilRequested"/> was raised.</returns>
        public bool PressFulfil(int index)
        {
            OrderCardModel? card = CardAt(index);
            if (card == null || !card.FulfilEnabled || card.TradingPostId == null)
            {
                return false;
            }

            FulfilRequested?.Invoke(card.Slot, card.Number, card.TradingPostId.Value);
            return true;
        }

        /// <summary>The player pressed Dismiss on the card at <paramref name="index"/>. Does nothing unless the model allows it.</summary>
        /// <returns>True when <see cref="DismissRequested"/> was raised.</returns>
        public bool PressDismiss(int index)
        {
            OrderCardModel? card = CardAt(index);
            if (card == null || !card.ShowsDismiss || !card.DismissEnabled || card.Slot == null)
            {
                return false;
            }

            DismissRequested?.Invoke(card.Slot.Value, card.Number);
            return true;
        }

        /// <summary>The player pressed Send on good <paramref name="good"/> of the card at <paramref name="index"/>. Does nothing unless the line offers it.</summary>
        /// <returns>True when <see cref="SendGoodsRequested"/> was raised.</returns>
        public bool PressSendGoods(int index, int good)
        {
            OrderCardModel? card = CardAt(index);
            if (card == null || good < 0 || good >= card.Goods.Count || !card.Goods[good].CanSendGoods)
            {
                return false;
            }

            OrderGoodModel line = card.Goods[good];
            SendGoodsRequested?.Invoke(line.SendGoodsSourceId!.Value, line.SendGoodsTargetId!.Value, line.ItemId);
            return true;
        }

        /// <summary>The Fulfil button of the card at <paramref name="index"/>, for a test to read; null when there is none.</summary>
        public Button? FulfilButton(int index)
        {
            return index >= 0 && index < _cards.Count ? _cards[index].Fulfil : null;
        }

        /// <summary>Whether a screen position (pixels, origin bottom left) is over the sheet or the Orders button. The ground ignores a press there.</summary>
        public bool IsOverUi(Vector2 screenPosition)
        {
            return UiRoot.IsOver(Root, screenPosition);
        }

        /// <summary>Unity calls it before the first frame: the document's tree exists now, so the elements are found and the model is shown.</summary>
        private void Start()
        {
            VisualElement? root = Root;
            Elements? elements = root == null ? null : Elements.Find(root);
            if (root == null || elements == null)
            {
                ClientLog.Error("OrdersScreen: the layout lacks one of its elements (" + RootName + ", " + PanelName + ", ... see the name constants).");
                return;
            }

            _elements = elements;
            elements.Title.text = TitleText;
            elements.Toggle.clicked += () => SetOpen(!IsOpen);
            elements.Close.clicked += () => SetOpen(false);
            root.RegisterCallback<GeometryChangedEvent>(_ => UiRoot.PadBySafeArea(root, BasePadding));
            _ledger = new LedgerIndex(root.Q<ScrollView>("ledger-index"), elements.Scroll, elements.Row);
            UxmlLocalizer.Apply(root);
            SetOpen(IsOpen);
            SetDockHidden(IsDockHidden);
            Refresh();
        }

        /// <summary>The card at <paramref name="index"/> of the model (slots, then the caravan), or null.</summary>
        private OrderCardModel? CardAt(int index)
        {
            OrderBoardModel? model = _model;
            if (model == null || index < 0)
            {
                return null;
            }

            if (index < model.Slots.Count)
            {
                return model.Slots[index];
            }

            return index == model.Slots.Count ? model.Caravan : null;
        }

        /// <summary>Writes the model into the elements; makes the card elements again when the cards changed.</summary>
        private void Refresh()
        {
            Elements? e = _elements;
            OrderBoardModel? model = _model;
            if (e == null || model == null)
            {
                return;
            }

            e.Title.text = TitleText;
            e.Toggle.EnableInClassList("dock-current", IsOpen);
            e.Toggle.text = IsOpen ? CloseText : ToggleText;
            SetLine(e.Badge, model.ReadyCount > 0 ? model.ReadyCount.ToString(CultureInfo.InvariantCulture) : string.Empty);
            e.Closed.text = model.ClosedText;
            UiKit.SetShown(e.ClosedState, model.ClosedText.Length > 0);
            SetLine(e.NextCaravan, model.NextCaravanText);
            string structure = StructureOf(model);
            if (structure != _structure)
            {
                _structure = structure;
                Build(e, model);
            }

            for (int index = 0; index < _cards.Count; index++)
            {
                OrderCardModel? card = CardAt(index);
                if (card != null)
                {
                    Write(_cards[index], card);
                    _ledger.Write(index, card.IsEmpty ? card.RefillText : card.MerchantName,
                        card.IsEmpty ? string.Empty : card.PriceText + (card.FulfilEnabled ? " · " + Loc.Get("inspector.status.ready") : string.Empty),
                        card.FulfilEnabled);
                }
            }
        }

        /// <summary>A text of the cards' kinds, numbers and goods counts, equal for two models that need the same elements.</summary>
        private static string StructureOf(OrderBoardModel model)
        {
            var text = new StringBuilder();
            foreach (OrderCardModel card in model.Slots)
            {
                text.Append(card.Number).Append(':').Append(card.Goods.Count).Append(',');
            }

            if (model.Caravan != null)
            {
                text.Append("c").Append(model.Caravan.Number).Append(':').Append(model.Caravan.Goods.Count);
            }

            return text.ToString();
        }

        /// <summary>Empties the row and makes one card element per slot and one for the caravan.</summary>
        private void Build(Elements e, OrderBoardModel model)
        {
            _ledger.Clear();
            _cards.Clear();
            int count = model.Slots.Count + (model.Caravan == null ? 0 : 1);
            for (int index = 0; index < count; index++)
            {
                CardElements card = MakeCard(index, CardAt(index)!);
                OrderCardModel order = CardAt(index)!;
                string key = $"{order.Slot}:{order.Number}";
                _ledger.Add(key, card.Root, Portrait(order.MerchantId));
                _cards.Add(card);
            }

            _ledger.Finish();
        }

        /// <summary>Clones the card layout for the card at <paramref name="index"/>, with one line per good, and hooks its buttons.</summary>
        private CardElements MakeCard(int index, OrderCardModel model)
        {
            VisualElement clone = _cardLayout!.Instantiate();
            UxmlLocalizer.Apply(clone);
            var card = new CardElements
            {
                Root = clone.Q<VisualElement>(CardName),
                Portrait = clone.Q<VisualElement>(CardPortraitName),
                Initials = clone.Q<Label>(CardInitialsName),
                Merchant = clone.Q<Label>(CardMerchantName),
                Goods = clone.Q<VisualElement>(CardGoodsName),
                Price = clone.Q<Label>(CardPriceName),
                Decoration = clone.Q<Label>(CardDecorationName),
                Refill = clone.Q<Label>(CardRefillName),
                Fulfil = clone.Q<Button>(CardFulfilName),
                Dismiss = clone.Q<Button>(CardDismissName),
                Note = clone.Q<Label>(CardNoteName),
            };
            card.Fulfil.clicked += () => PressFulfil(index);
            card.Dismiss.clicked += () => PressDismiss(index);
            for (int good = 0; good < model.Goods.Count; good++)
            {
                int line = good;
                VisualElement row = UiKit.Add(UiKit.GoodsRow, card.Goods);
                UiIcons.Show(row.Q<VisualElement>(UiKit.IconName), UiIcons.ForItem(new ItemId(model.Goods[good].ItemId)));
                var send = new Button(() => PressSendGoods(index, line)) { text = SendText };
                send.AddToClassList("btn");
                send.AddToClassList("btn--quiet");
                send.AddToClassList("btn--sm");
                send.AddToClassList("orders-good-send");
                row.Add(send);
                card.GoodRows.Add(row);
                card.GoodNames.Add(row.Q<Label>(UiKit.NameName));
                card.GoodAmounts.Add(row.Q<Label>(UiKit.AmountName));
                card.GoodSends.Add(send);
            }

            ShowPortrait(card, model);
            return card;
        }

        /// <summary>Shows the merchant's portrait, or the initials on a tile whose colour follows the merchant id.</summary>
        private void ShowPortrait(CardElements card, OrderCardModel model)
        {
            Texture2D? picture = Portrait(model.MerchantId);
            bool shown = !model.IsEmpty;
            card.Portrait.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
            card.Portrait.EnableInClassList("orders-card-portrait--picture", picture != null);
            card.Portrait.AddToClassList("orders-card-portrait--" + ColourOf(model.MerchantId).ToString(CultureInfo.InvariantCulture));
            card.Portrait.style.backgroundImage = picture == null ? new StyleBackground(StyleKeyword.None) : new StyleBackground(picture);
            card.Initials.text = picture == null ? model.Initials : string.Empty;
        }

        /// <summary>The calm portrait of <paramref name="merchantId"/> under Resources, loaded once; null when there is none.</summary>
        private Texture2D? Portrait(string merchantId)
        {
            if (merchantId.Length == 0)
            {
                return null;
            }

            if (!_portraits.TryGetValue(merchantId, out Texture2D? picture))
            {
                picture = Resources.Load<Texture2D>(PortraitPathPrefix + merchantId + PortraitPathSuffix);
                _portraits[merchantId] = picture;
            }

            return picture;
        }

        /// <summary>A placeholder colour from 0 to 5 that stays the same for one merchant id.</summary>
        private static int ColourOf(string merchantId)
        {
            int sum = 0;
            foreach (char letter in merchantId)
            {
                sum += letter;
            }

            return sum % PortraitColours;
        }

        /// <summary>Writes one card's words, marks its kind, and shows its buttons as the model says.</summary>
        private static void Write(CardElements card, OrderCardModel model)
        {
            card.Root.EnableInClassList("card--active", model.IsCaravan);
            card.Root.EnableInClassList("card--locked", model.IsEmpty);
            card.Root.EnableInClassList("orders-card--empty", model.IsEmpty);
            SetLine(card.Merchant, model.MerchantName);
            SetLine(card.Price, model.PriceText);
            SetLine(card.Decoration, model.DecorationText);
            SetLine(card.Refill, model.RefillText);
            SetLine(card.Note, model.IsEmpty ? string.Empty : model.FulfilNote);
            card.Note.EnableInClassList(BusyNoteClass, model.IsBusy);
            for (int good = 0; good < card.GoodNames.Count && good < model.Goods.Count; good++)
            {
                OrderGoodModel line = model.Goods[good];
                card.GoodNames[good].text = line.Name;
                card.GoodSends[good].text = SendText;
                card.GoodAmounts[good].text = line.AmountText;
                card.GoodRows[good].EnableInClassList("goods-row--short", line.IsShort);
                card.GoodSends[good].style.display = line.CanSendGoods ? DisplayStyle.Flex : DisplayStyle.None;
            }

            card.Fulfil.style.display = model.IsEmpty ? DisplayStyle.None : DisplayStyle.Flex;
            card.Fulfil.SetEnabled(model.FulfilEnabled);
            card.Dismiss.style.display = model.ShowsDismiss ? DisplayStyle.Flex : DisplayStyle.None;
            card.Dismiss.SetEnabled(model.DismissEnabled);
        }

        /// <summary>Sets a label's text and hides the label when the text is empty, so an empty line takes no room.</summary>
        private static void SetLine(Label label, string text)
        {
            label.text = text;
            label.style.display = text.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>The elements of one card on the screen, found once when the card is made.</summary>
        private sealed class CardElements
        {
            /// <summary>The card's root and the circle or picture of the merchant.</summary>
            public VisualElement Root = null!, Portrait = null!, Goods = null!;

            /// <summary>The labels the screen writes.</summary>
            public Label Initials = null!, Merchant = null!, Price = null!, Decoration = null!, Refill = null!, Note = null!;

            /// <summary>The card's buttons.</summary>
            public Button Fulfil = null!, Dismiss = null!;

            /// <summary>One kit goods row (icon, name, amount) with its Send button per good, in the card's order.</summary>
            public readonly List<VisualElement> GoodRows = new List<VisualElement>();

            /// <summary>The goods' names.</summary>
            public readonly List<Label> GoodNames = new List<Label>();

            /// <summary>The goods' amounts, held against asked.</summary>
            public readonly List<Label> GoodAmounts = new List<Label>();

            /// <summary>The goods' Send buttons.</summary>
            public readonly List<Button> GoodSends = new List<Button>();
        }

        /// <summary>The elements of the screen layout the screen writes to, found by name once.</summary>
        private sealed class Elements
        {
            /// <summary>The sheet that is shown and hidden, the row the cards go into, and the empty state shown while the board is closed.</summary>
            public VisualElement Panel = null!, Row = null!, ClosedState = null!;

            /// <summary>The scroll view the row scrolls sideways in.</summary>
            public ScrollView Scroll = null!;

            /// <summary>The sheet's title, the closed board's words, the next caravan's countdown and the badge.</summary>
            public Label Title = null!, Closed = null!, NextCaravan = null!, Badge = null!;

            /// <summary>The Orders button and the sheet's close button.</summary>
            public Button Toggle = null!, Close = null!;

            /// <summary>Finds every element in <paramref name="root"/>; null when one is missing.</summary>
            public static Elements? Find(VisualElement root)
            {
                var found = new Elements
                {
                    Panel = root.Q<VisualElement>(PanelName),
                    Row = root.Q<VisualElement>(RowName),
                    ClosedState = root.Q<VisualElement>(ClosedStateName),
                    Scroll = root.Q<ScrollView>(CardsName),
                    Title = root.Q<Label>(TitleName),
                    Closed = root.Q<Label>(ClosedName),
                    NextCaravan = root.Q<Label>(NextCaravanName),
                    Badge = root.Q<Label>(BadgeName),
                    Toggle = root.Q<Button>(ToggleName),
                    Close = root.Q<Button>(CloseName),
                };
                bool complete = found.Panel != null && found.Row != null && found.ClosedState != null && found.Scroll != null && found.Title != null && found.Closed != null
                    && found.NextCaravan != null && found.Badge != null && found.Toggle != null && found.Close != null;
                return complete ? found : null;
            }
        }
    }
}
