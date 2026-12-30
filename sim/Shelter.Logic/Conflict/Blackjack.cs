using System;
using System.Collections.Generic;
using System.Linq;
using Shelter.Logic.Rng;

namespace Shelter.Logic.Conflict
{
    public enum TablePhase { Betting = 0, Insurance = 1, Playing = 2, Over = 3 }

    public enum HandResult { None = 0, Lost = 1, Tie = 2, Won = 3, Blackjack = 4 }

    /// <summary>Cards in front of somebody. A card is 0 to 51: its rank is card % 13, with the ace at 0.</summary>
    public sealed class CardHand
    {
        public readonly List<int> Cards = new List<int>();
        public double Bet;
        public bool IsDone, IsFromSplit, IsDoubled;
        public HandResult Result;

        /// <summary>A picture card counts 10, and an ace 11 as long as that fits.</summary>
        public int Total
        {
            get
            {
                int total = Cards.Sum(ValueOf);
                return IsSoft ? total + 10 : total;
            }
        }

        /// <summary>An ace counts as 11.</summary>
        public bool IsSoft { get { return Cards.Any(card => card % 13 == 0) && Cards.Sum(ValueOf) <= 11; } }
        public bool IsBust { get { return Total > 21; } }

        /// <summary>An ace with a ten or a picture, dealt and not made by splitting.</summary>
        public bool IsBlackjack { get { return Cards.Count == 2 && Total == 21 && !IsFromSplit; } }

        public static int ValueOf(int card) { return Math.Min(10, card % 13 + 1); }
    }

    /// <summary>Somebody else at the table. They play against the dealer too, not against you.</summary>
    public sealed class TableGuest
    {
        public string Name;

        /// <summary>miner, hunter, leader or outlaw.</summary>
        public string Kind;

        /// <summary>The colony they lead or the gang they run.</summary>
        public string Id;
        public CardHand Hand = new CardHand();
    }

    /// <summary>
    /// The real rules, with one real deck: whoever counts the cards gains a little. Nothing here ever looks at
    /// whether you are winning. The money is the colony's business: it is asked before every bet.
    /// </summary>
    public sealed class Blackjack
    {
        public const int DeckSize = 52, ShuffleAfter = 26;
        private const int DealerStands = 17, SuspiciousCount = 4;
        private const double SuspiciousRaise = 3.0;

        private readonly IRandomSource _rng;
        private readonly Func<double, bool> _pay;
        private readonly Action<double> _receive;
        private readonly List<int> _deck = new List<int>();
        private int _next, _count;
        private double _smallestBet = double.MaxValue;

        public Blackjack(IRandomSource rng, Func<double, bool> pay, Action<double> receive, IEnumerable<TableGuest> guests = null)
        {
            _rng = rng;
            _pay = pay;
            _receive = receive;
            Guests = (guests ?? Enumerable.Empty<TableGuest>()).ToList();
            Shuffle();
        }

        public IReadOnlyList<TableGuest> Guests { get; }
        public List<CardHand> Hands { get; } = new List<CardHand>();
        public CardHand Dealer { get; private set; } = new CardHand();
        public TablePhase Phase { get; private set; }

        /// <summary>Which of your hands is being played.</summary>
        public int Current { get; private set; }
        public double Insurance { get; private set; }

        /// <summary>The dealer's second card lies face down until the end.</summary>
        public bool IsHidden { get; private set; }

        /// <summary>The deck was shuffled before this round, and whether that was because you counted too well.</summary>
        public bool WasShuffled { get; private set; }
        public bool IsWatched { get; private set; }
        public int Rounds { get; private set; }

        /// <summary>What you got back in this round, and what you put in.</summary>
        public double Paid { get; private set; }
        public double Staked { get; private set; }

        public CardHand Hand { get { return Phase == TablePhase.Playing ? Hands[Current] : null; } }

        // ------------------------------------------------------------ the deck ---

        private void Shuffle()
        {
            _deck.Clear();
            _deck.AddRange(Enumerable.Range(0, DeckSize));
            for (int i = DeckSize - 1; i > 0; i--)
            {
                int other = _rng.NextInt(0, i + 1);
                (_deck[i], _deck[other]) = (_deck[other], _deck[i]);
            }
            _next = _count = 0;
        }

        /// <summary>For tests: these come first.</summary>
        internal void Stack(params int[] cards)
        {
            _deck.RemoveAll(cards.Contains);
            _deck.InsertRange(0, cards);
            _next = 0;
        }

        private void Give(CardHand hand)
        {
            if (_next >= _deck.Count) Shuffle(); // five people and a run of small cards
            int card = _deck[_next++], value = CardHand.ValueOf(card);
            if (value >= 2 && value <= 6) _count++;
            if (value == 10 || value == 1) _count--;
            hand.Cards.Add(card);
        }

        // ------------------------------------------------------------- playing ---

        /// <summary>A new round. Null, or why not.</summary>
        public string Deal(double bet)
        {
            if (Phase == TablePhase.Insurance || Phase == TablePhase.Playing) return "이 판은 아직 끝나지 않았습니다";
            if (!_pay(bet)) return "그만큼 없습니다";

            _smallestBet = Math.Min(_smallestBet, bet);
            IsWatched = _count >= SuspiciousCount && bet >= _smallestBet * SuspiciousRaise;
            WasShuffled = IsWatched || _next >= ShuffleAfter;
            if (WasShuffled) Shuffle();

            Rounds++;
            Current = 0;
            Insurance = Paid = 0.0;
            Staked = bet;
            Hands.Clear();
            Hands.Add(new CardHand { Bet = bet });
            Dealer = new CardHand();
            IsHidden = true;
            foreach (TableGuest guest in Guests) guest.Hand = new CardHand();
            for (int i = 0; i < 2; i++)
            {
                Give(Hands[0]);
                foreach (TableGuest guest in Guests) Give(guest.Hand);
                Give(Dealer);
            }
            bool showsAce = Dealer.Cards[0] % 13 == 0;
            Phase = showsAce ? TablePhase.Insurance : TablePhase.Playing;
            if (!showsAce) LookUnderneath();
            return null;
        }

        /// <summary>Half the bet that the dealer has blackjack.</summary>
        public string Insure(bool isWanted)
        {
            if (Phase != TablePhase.Insurance) return "너무 늦었습니다";
            double half = Hands[0].Bet / 2.0;
            if (isWanted && !_pay(half)) return "그만큼 없습니다";
            Insurance = isWanted ? half : 0.0;
            Staked += Insurance;
            Phase = TablePhase.Playing;
            LookUnderneath();
            return null;
        }

        /// <summary>Nobody puts in more money against a blackjack that is already there.</summary>
        private void LookUnderneath()
        {
            if (Dealer.IsBlackjack || Hands[0].IsBlackjack) Finish();
        }

        public string Hit()
        {
            if (Hand == null) return "진행할 판이 없습니다";
            Give(Hand);
            if (Hand.Total >= 21) Stand();
            return null;
        }

        public string Stand()
        {
            if (Hand == null) return "진행할 판이 없습니다";
            Hand.IsDone = true;
            while (Current < Hands.Count && Hands[Current].IsDone) Current++;
            if (Current >= Hands.Count) Finish();
            return null;
        }

        public bool CanDouble { get { return Hand != null && Hand.Cards.Count == 2; } }

        public string Double()
        {
            if (!CanDouble) return "처음 두 장에서만 가능합니다";
            CardHand hand = Hand;
            if (!_pay(hand.Bet)) return "그만큼 없습니다";
            Staked += hand.Bet;
            hand.Bet *= 2.0;
            hand.IsDoubled = true;
            Give(hand);
            return Stand();
        }

        public bool CanSplit
        {
            get { return CanDouble && Hands.Count == 1 && CardHand.ValueOf(Hand.Cards[0]) == CardHand.ValueOf(Hand.Cards[1]); }
        }

        public string Split()
        {
            if (!CanSplit) return "같은 숫자 한 쌍만, 한 번만 나눌 수 있습니다";
            CardHand first = Hand;
            if (!_pay(first.Bet)) return "그만큼 없습니다";
            Staked += first.Bet;
            CardHand second = new CardHand { Bet = first.Bet, IsFromSplit = true };
            first.IsFromSplit = true;
            second.Cards.Add(first.Cards[1]);
            first.Cards.RemoveAt(1);
            Hands.Add(second);
            Give(first);
            Give(second);
            bool areAces = first.Cards[0] % 13 == 0; // one card each, and that is it
            foreach (CardHand hand in Hands) hand.IsDone = areAces || hand.Total == 21;
            if (first.IsDone) Stand();
            return null;
        }

        // --------------------------------------------------------- how it ends ---

        private void Finish()
        {
            Phase = TablePhase.Over;
            IsHidden = false;
            if (!Dealer.IsBlackjack)
            {
                foreach (TableGuest guest in Guests) PlayGuest(guest.Hand);
                bool isAnybodyLeft = Hands.Concat(Guests.Select(g => g.Hand)).Any(h => !h.IsBust && !h.IsBlackjack);
                while (isAnybodyLeft && Dealer.Total < DealerStands) Give(Dealer);
            }
            else if (Insurance > 0.0) Paid += Insurance * 3.0; // the bet back, and twice that

            foreach (TableGuest guest in Guests) guest.Hand.Result = ResultOf(guest.Hand);
            foreach (CardHand hand in Hands)
            {
                hand.Result = ResultOf(hand);
                Paid += hand.Bet * PaysBack[(int)hand.Result];
            }
            if (Paid > 0.0) _receive(Paid);
        }

        /// <summary>By result: for every credit in the bet, the bet itself included.</summary>
        private static readonly double[] PaysBack = { 0.0, 0.0, 1.0, 2.0, 2.5 };

        private HandResult ResultOf(CardHand hand)
        {
            if (hand.IsBust) return HandResult.Lost;
            if (hand.IsBlackjack != Dealer.IsBlackjack) return hand.IsBlackjack ? HandResult.Blackjack : HandResult.Lost;
            if (Dealer.IsBust || hand.Total > Dealer.Total) return HandResult.Won;
            return hand.Total == Dealer.Total ? HandResult.Tie : HandResult.Lost;
        }

        /// <summary>What most people do: careful when the dealer shows a weak card.</summary>
        private void PlayGuest(CardHand hand)
        {
            int shown = CardHand.ValueOf(Dealer.Cards[0]);
            int enough = shown >= 2 && shown <= 6 ? 13 : 17;
            while (hand.Total < enough) Give(hand);
        }
    }
}
