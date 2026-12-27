#nullable enable
using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Rules
{
    /// <summary>
    /// Makes the city's merchant orders and caravans (M1-05, <c>04</c> section 21): an integer function of the city's order seed, the order's
    /// number and the city at the second it appears (open chapter, unlocked goods, store limits). No clock, no randomness: the server and
    /// every replay make the same order. Consecutive numbers walk the tier's whole order space by an affine permutation (its multiplier and
    /// offset from SplitMix64 hashes of the seed), so no card (merchant, goods, amounts, price) comes back within that space (owner, M1-05
    /// decisions 6 and 7).
    /// </summary>
    public static class OrderGenerator
    {
        /// <summary>The kind of a board order in the hash.</summary>
        private const ulong _boardKind = 1;

        /// <summary>The kind of a caravan in the hash.</summary>
        private const ulong _caravanKind = 2;

        /// <summary>The salt of a multiplier.</summary>
        private const ulong _multiplierSalt = 0xA;

        /// <summary>The salt of an offset.</summary>
        private const ulong _offsetSalt = 0xB;

        /// <summary>Board order number <paramref name="number"/> as it appears at <paramref name="time"/>; null when no good can be asked.</summary>
        /// <param name="city">The city, read only.</param>
        /// <param name="content">The game content; it has orders.</param>
        /// <param name="number">The order's number, at least 1.</param>
        /// <param name="time">The city-clock second it appears.</param>
        /// <returns>The order, or null.</returns>
        /// <exception cref="ArgumentException">The content has no orders.</exception>
        public static MerchantOrder? BoardOrder(CityState city, GameContent content, long number, long time) =>
            Make(city, content, number, time, false);

        /// <summary>Caravan number <paramref name="number"/> as it arrives at <paramref name="time"/>; null when no good can be asked.</summary>
        /// <param name="city">The city, read only.</param>
        /// <param name="content">The game content; it has orders.</param>
        /// <param name="number">The caravan's number, at least 1.</param>
        /// <param name="time">The city-clock second it arrives.</param>
        /// <returns>The caravan, or null.</returns>
        /// <exception cref="ArgumentException">The content has no orders.</exception>
        public static MerchantOrder? Caravan(CityState city, GameContent content, long number, long time) =>
            Make(city, content, number, time, true);

        /// <summary>
        /// The first start of a caravan day strictly after <paramref name="time"/> on the city clock (<c>04</c> section 21): the first city
        /// second <c>t &gt; time</c> at which <c>origin + t − dayStartSecond</c> is a whole number of days.
        /// </summary>
        /// <param name="board">The city's board, for its clock origin.</param>
        /// <param name="orders">The content's orders, for the day's length and start.</param>
        /// <param name="time">The city-clock second.</param>
        /// <returns>The city-clock second of the next day start.</returns>
        public static long NextDayStart(OrderBoard board, OrdersDefinition orders, long time)
        {
            if (board is null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (orders is null)
            {
                throw new ArgumentNullException(nameof(orders));
            }

            long intoDay = IntegerMath.FloorMod(checked(board.ClockOriginUnixSec + time - orders.DayStartSecond), orders.DaySeconds);
            return checked(time + orders.DaySeconds - intoDay);
        }

        /// <summary>
        /// The order or caravan of a number (<c>04</c> section 21): its tier's shapes (who asks for which goods) each get a share of one
        /// order space, an affine permutation of the number picks a place in it, and a second permutation inside the shape picks the card.
        /// </summary>
        private static MerchantOrder? Make(CityState city, GameContent content, long number, long time, bool caravan)
        {
            if (city is null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            OrdersDefinition orders = content?.Orders ?? throw new ArgumentException("The content has no orders.", nameof(content));
            Building? store = LargestFinishedStore(city, orders.Building);
            if (store is null)
            {
                return null;
            }

            OrderTierDefinition tier = orders.TierFor(city.Chronicle.OpenChapter);
            ValueRange markup = caravan ? new ValueRange(orders.Caravan.MarkupPermille, orders.Caravan.MarkupPermille) : tier.MarkupPermille;
            List<Shape> shapes = Shapes(city, content!, orders, store, tier, caravan, markup, out List<long> lengths);
            if (shapes.Count == 0)
            {
                return null;
            }

            // The place in the tier's order space: consecutive numbers visit every place once before any comes back.
            long space = 0;
            ulong spaceHash = Mix((caravan ? _caravanKind : _boardKind) ^ ((ulong)tier.FromChapter << 32));
            for (int index = 0; index < shapes.Count; index++)
            {
                space = checked(space + lengths[index]);
                spaceHash = Mix(spaceHash ^ shapes[index].Hash);
            }

            long place = Permute(city.Orders.Seed, spaceHash, number % space, space);
            int shapeIndex = 0;
            while (place >= lengths[shapeIndex])
            {
                place -= lengths[shapeIndex];
                shapeIndex++;
            }

            Shape shape = shapes[shapeIndex];
            long digits = shape.CardDigits(city.Orders.Seed, place, lengths[shapeIndex], caravan ? 0 : orders.SmallOrderSharePermille);
            long level = digits % shape.PriceLevels;
            digits /= shape.PriceLevels;
            var amounts = new List<KeyValuePair<ItemId, long>>(shape.Goods.Count);
            long value = 0;
            for (int index = 0; index < shape.Goods.Count; index++)
            {
                long amount = shape.Ranges[index].Min + (digits % shape.Ranges[index].Span);
                digits /= shape.Ranges[index].Span;
                if (caravan)
                {
                    amount = checked(amount * orders.Caravan.AmountFactor);
                }

                amount = Math.Min(amount, OrderLimit(city, content!, store, shape.Goods[index], orders.StorageReserve));
                amounts.Add(new KeyValuePair<ItemId, long>(shape.Goods[index], amount));
                value = checked(value + (amount * orders.PriceOf(shape.Goods[index])));
            }

            // The price level spreads over the whole band of this card's value: levels 0..S−1 map to distinct prices from the band's floor
            // to its top, because the band of any value of the shape holds at least S prices.
            long lowest = IntegerMath.ApplyPermille(value, (int)markup.Min);
            long highest = IntegerMath.ApplyPermille(value, (int)markup.Max);
            long price = shape.PriceLevels < 2 ? lowest : lowest + IntegerMath.FloorDiv(level * (highest - lowest), shape.PriceLevels - 1);
            return new MerchantOrder(number, shape.Merchant, amounts, price, time, caravan ? orders.Caravan.DecorationOf(number) : null);
        }

        /// <summary>
        /// Every shape of the tier, by kinds count, then merchant sets in the tier's order, then each merchant's goods subsets by bit mask:
        /// its merchant, goods, ranges, the size of its card space and its share of the order space (each kinds count has the content's
        /// <see cref="OrdersDefinition.ShapeBudget"/>, split evenly among its shapes, a shape never more than its own cards), in
        /// <paramref name="lengths"/> in the shapes' order.
        /// </summary>
        private static List<Shape> Shapes(
            CityState city, GameContent content, OrdersDefinition orders, Building store, OrderTierDefinition tier, bool caravan, ValueRange markup, out List<long> lengths)
        {
            // The tier's merchants with something to ask: goods the city can make and the order building can store.
            var goods = new List<List<ItemId>>();
            var ids = new List<MerchantId>();
            for (int index = 0; index < tier.Merchants.Count; index++)
            {
                orders.TryGetMerchant(tier.Merchants[index], out MerchantDefinition? merchant);
                var available = new List<ItemId>();
                for (int item = 0; item < merchant!.Items.Count; item++)
                {
                    if (CanMake(city, content, merchant.Items[item]) && OrderLimit(city, content, store, merchant.Items[item], orders.StorageReserve) > 0)
                    {
                        available.Add(merchant.Items[item]);
                    }
                }

                if (available.Count > 0)
                {
                    goods.Add(available);
                    ids.Add(merchant.Id);
                }
            }

            var shapes = new List<Shape>();
            lengths = new List<long>();
            ValueRange kinds = caravan ? orders.Caravan.Kinds : tier.Kinds;
            long high = Math.Min(kinds.Max, goods.Count);
            for (long count = Math.Min(kinds.Min, goods.Count); count <= high && count > 0; count++)
            {
                int first = shapes.Count;
                AddSubsets(shapes, goods, ids, (int)count, 0, new List<int>(), orders, tier, caravan, markup);
                long share = Math.Max(1, orders.ShapeBudget / (shapes.Count - first));
                for (int index = first; index < shapes.Count; index++)
                {
                    lengths.Add(Math.Min(shapes[index].Space, share));
                }
            }

            return shapes;
        }

        /// <summary>Adds the shapes of every set of <paramref name="count"/> merchants from <paramref name="next"/> on, in the tier's order.</summary>
        private static void AddSubsets(
            List<Shape> shapes, List<List<ItemId>> goods, List<MerchantId> ids, int count, int next, List<int> chosen,
            OrdersDefinition orders, OrderTierDefinition tier, bool caravan, ValueRange markup)
        {
            if (chosen.Count == count)
            {
                MerchantId merchant = caravan ? orders.Caravan.Merchant : count == 1 ? ids[chosen[0]] : orders.Mixer;
                AddGoodsSubsets(shapes, goods, chosen, 0, new List<ItemId>(), merchant, tier, orders, caravan, markup);
                return;
            }

            for (int index = next; index <= goods.Count - (count - chosen.Count); index++)
            {
                chosen.Add(index);
                AddSubsets(shapes, goods, ids, count, index + 1, chosen, orders, tier, caravan, markup);
                chosen.RemoveAt(chosen.Count - 1);
            }
        }

        /// <summary>Adds a shape for every choice of a non-empty subset of each chosen merchant's goods (bit masks 1, 2, 3, … in turn).</summary>
        private static void AddGoodsSubsets(
            List<Shape> shapes, List<List<ItemId>> goods, List<int> chosen, int position, List<ItemId> picked, MerchantId merchant,
            OrderTierDefinition tier, OrdersDefinition orders, bool caravan, ValueRange markup)
        {
            if (position == chosen.Count)
            {
                shapes.Add(new Shape(merchant, picked, tier, orders, caravan, markup));
                return;
            }

            List<ItemId> own = goods[chosen[position]];
            for (int mask = 1; mask < 1 << own.Count; mask++)
            {
                var next = new List<ItemId>(picked);
                for (int bit = 0; bit < own.Count; bit++)
                {
                    if ((mask & (1 << bit)) != 0)
                    {
                        next.Add(own[bit]);
                    }
                }

                AddGoodsSubsets(shapes, goods, chosen, position + 1, next, merchant, tier, orders, caravan, markup);
            }
        }

        /// <summary>
        /// An affine permutation of <c>0..space − 1</c>: <c>(a × index + b) mod space</c>, with <c>a</c> (coprime to the space) and <c>b</c>
        /// from the seed and <paramref name="hash"/>. Distinct indexes below the space give distinct results.
        /// </summary>
        private static long Permute(long seed, ulong hash, long index, long space)
        {
            long multiplier = Coprime(1 + (long)(Mix((ulong)seed ^ hash ^ _multiplierSalt) % (ulong)space), space);
            long offset = (long)(Mix((ulong)seed ^ hash ^ _offsetSalt) % (ulong)space);
            return (MulMod(multiplier, index, space) + offset) % space;
        }

        /// <summary>Whether the city can make a good: a building type it may place (<see cref="CityQueries.IsUnlocked"/>) has a recipe that outputs it.</summary>
        private static bool CanMake(CityState city, GameContent content, ItemId item)
        {
            IReadOnlyList<BuildingDefinition> buildings = content.Buildings;
            for (int index = 0; index < buildings.Count; index++)
            {
                if (!CityQueries.IsUnlocked(city, content, buildings[index].Id))
                {
                    continue;
                }

                IReadOnlyList<BuildingLevelDefinition> levels = buildings[index].Levels;
                for (int level = 0; level < levels.Count; level++)
                {
                    RecipeDefinition? recipe = levels[level].Recipe;
                    if (recipe is not null && Outputs(recipe, item))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Whether a recipe outputs the good.</summary>
        private static bool Outputs(RecipeDefinition recipe, ItemId item)
        {
            for (int index = 0; index < recipe.Outputs.Count; index++)
            {
                if (recipe.Outputs[index].Item == item)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Selects one finished building for all limits. Valid content never shrinks a store at a higher level, and the same research
        /// bonuses apply to every building of this type, so the highest-level store supports every good a smaller store can hold.
        /// </summary>
        private static Building? LargestFinishedStore(CityState city, BuildingTypeId type)
        {
            Building? largest = null;
            IReadOnlyList<Building> buildings = city.Buildings;
            for (int index = 0; index < buildings.Count; index++)
            {
                Building building = buildings[index];
                if (building.TypeId == type && building.IsBuilt && (largest is null || building.Level > largest.Level))
                {
                    largest = building;
                }
            }

            return largest;
        }

        /// <summary>The quantity an order can ask for after reserving space for the given good.</summary>
        private static long OrderLimit(CityState city, GameContent content, Building store, ItemId item, long reserve) =>
            CityQueries.TryGetEffectiveLimit(city, content, store, item, out long limit) ? Math.Max(0, limit - reserve) : 0;

        /// <summary>The SplitMix64 finalizer: mixes the 64 bits of <paramref name="value"/> so that every input bit moves every output bit.</summary>
        private static ulong Mix(ulong value)
        {
            unchecked
            {
                ulong mixed = value + 0x9E3779B97F4A7C15UL;
                mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
                mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
                return mixed ^ (mixed >> 31);
            }
        }

        /// <summary>A hash of an id's text: its UTF-16 code units mixed one by one (ordinal, the same on every machine).</summary>
        private static ulong TextHash(string text)
        {
            ulong hash = 0;
            for (int index = 0; index < text.Length; index++)
            {
                hash = Mix(hash ^ text[index]);
            }

            return hash;
        }

        /// <summary>The first number from <paramref name="start"/> (1 to <paramref name="space"/>), wrapping to 1, that shares no factor with the space.</summary>
        private static long Coprime(long start, long space)
        {
            long candidate = start;
            while (Gcd(candidate, space) != 1)
            {
                candidate = candidate >= space ? 1 : candidate + 1;
            }

            return candidate;
        }

        /// <summary>The greatest common divisor of two positive numbers (Euclid).</summary>
        private static long Gcd(long left, long right)
        {
            while (right != 0)
            {
                (left, right) = (right, left % right);
            }

            return left;
        }

        /// <summary><c>(left × right) mod modulus</c> without overflow, by doubling and adding (both factors below the modulus).</summary>
        private static long MulMod(long left, long right, long modulus)
        {
            ulong result = 0;
            ulong addend = (ulong)left;
            ulong factor = (ulong)right;
            ulong mod = (ulong)modulus;
            while (factor > 0)
            {
                if ((factor & 1) == 1)
                {
                    result = (result + addend) % mod;
                }

                addend = (addend << 1) % mod;
                factor >>= 1;
            }

            return (long)result;
        }

        /// <summary>
        /// One shape of a tier (<c>04</c> section 21): who asks for which goods, with the goods' ranges, how many price levels its band
        /// always holds, how many cards it has and its hash (from the merchant, goods, ranges and band).
        /// </summary>
        private sealed class Shape
        {
            /// <summary>Makes the shape of <paramref name="goods"/> asked by <paramref name="merchant"/> in <paramref name="tier"/>.</summary>
            public Shape(MerchantId merchant, List<ItemId> goods, OrderTierDefinition tier, OrdersDefinition orders, bool caravan, ValueRange markup)
            {
                Merchant = merchant;
                goods.Sort();
                Goods = goods;
                Ranges = new ValueRange[goods.Count];
                Hash = Mix((caravan ? _caravanKind : _boardKind) ^ TextHash(merchant.Value));
                long cards = 1;
                long lowestValue = 0;
                for (int index = 0; index < goods.Count; index++)
                {
                    tier.TryGetAmount(goods[index], out Ranges[index]);
                    cards = checked(cards * Ranges[index].Span);
                    lowestValue = checked(lowestValue + (Ranges[index].Min * (caravan ? orders.Caravan.AmountFactor : 1) * orders.PriceOf(goods[index])));
                    Hash = Mix(Hash ^ TextHash(goods[index].Value) ^ ((ulong)Ranges[index].Min << 32) ^ (ulong)Ranges[index].Max);
                }

                Hash = Mix(Hash ^ ((ulong)markup.Min << 32) ^ (ulong)markup.Max);

                // floor(x) − floor(y) ≥ floor(x − y): the band of any value of the shape holds at least this many prices (the lowest value's).
                PriceLevels = caravan ? 1 : 1 + IntegerMath.ApplyPermille(lowestValue, (int)(markup.Max - markup.Min));
                Space = checked(cards * PriceLevels);
            }

            /// <summary>Rounds up the lower third of a quantity range so even the narrowest range has a small amount.</summary>
            private static long SmallSpan(ValueRange range) => IntegerMath.CeilDiv(range.Span, 3);

            /// <summary>
            /// Selects a unique card from this shape. When tuned, reserve part of the shape's share for all-small amounts and use a
            /// separate permutation of the remaining cards. The split keeps the total share and uses each region only up to its capacity.
            /// </summary>
            public long CardDigits(long seed, long place, long share, int smallSharePermille)
            {
                if (smallSharePermille == 0)
                {
                    return Permute(seed, Hash, place, Space);
                }

                long smallCombinations = 1;
                for (int index = 0; index < Ranges.Length; index++)
                {
                    smallCombinations = checked(smallCombinations * SmallSpan(Ranges[index]));
                }

                long smallSpace = checked(smallCombinations * PriceLevels);
                long otherSpace = Space - smallSpace;
                if (otherSpace == 0)
                {
                    return Permute(seed, Hash, place, Space);
                }

                long preferred = IntegerMath.ApplyPermille(share, smallSharePermille);
                long smallShare = Math.Max(share - otherSpace, Math.Min(smallSpace, Math.Clamp(preferred, 0, share - 1)));
                bool small = place < smallShare;
                long regionPlace = small ? place : place - smallShare;
                long rank = Permute(seed, Hash, regionPlace, small ? smallSpace : otherSpace);
                long quantities = small
                    ? ExpandSmall(rank / PriceLevels)
                    : ExpandOther(rank / PriceLevels, smallCombinations);
                return checked((quantities * PriceLevels) + (rank % PriceLevels));
            }

            /// <summary>Expands a lower-thirds-only rank into the original mixed-radix quantity space.</summary>
            private long ExpandSmall(long rank)
            {
                long quantities = 0;
                long stride = 1;
                for (int index = 0; index < Ranges.Length; index++)
                {
                    long smallSpan = SmallSpan(Ranges[index]);
                    quantities += (rank % smallSpan) * stride;
                    rank /= smallSpan;
                    stride *= Ranges[index].Span;
                }

                return quantities;
            }

            /// <summary>Expands a rank in the complement of the lower-thirds box, in original mixed-radix quantity order.</summary>
            private long ExpandOther(long rank, long smallCombinations)
            {
                long quantities = 0;
                long suffix = Space / PriceLevels;
                long smallSuffix = smallCombinations;
                for (int index = Ranges.Length - 1; index >= 0; index--)
                {
                    long smallSpan = SmallSpan(Ranges[index]);
                    suffix /= Ranges[index].Span;
                    smallSuffix /= smallSpan;
                    long otherSuffix = suffix - smallSuffix;
                    long skip = smallSpan * otherSuffix;
                    if (rank >= skip)
                    {
                        // This digit is large, so every combination of the following digits is available.
                        return quantities + (smallSpan * suffix) + (rank - skip);
                    }

                    // A small digit must be followed by a suffix with at least one large digit.
                    quantities += (rank / otherSuffix) * suffix;
                    rank %= otherSuffix;
                }

                throw new InvalidOperationException("The rank must select an order with at least one larger quantity.");
            }

            /// <summary>The merchant who asks: the kind's own merchant, the mixer, or the caravan's.</summary>
            public MerchantId Merchant { get; }

            /// <summary>The goods, sorted by item id.</summary>
            public List<ItemId> Goods { get; }

            /// <summary>Each good's amount range in the tier, in the order of <see cref="Goods"/>.</summary>
            public ValueRange[] Ranges { get; }

            /// <summary>How many distinct prices the band of any card of the shape holds (1 for the caravan's single markup).</summary>
            public long PriceLevels { get; }

            /// <summary>How many cards the shape has: price levels × each good's span.</summary>
            public long Space { get; }

            /// <summary>The shape's hash, which seeds its card permutation.</summary>
            public ulong Hash { get; }
        }
    }
}
