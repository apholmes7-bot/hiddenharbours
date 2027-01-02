using System;

namespace HiddenHarbours.Economy.OwnLot
{
    public enum LotKind
    {
        Camper = 0, LampPost = 1, Brush = 2, Boards = 3, Junk = 4,
        Workbench = 5, SaltTable = 6, DryRack = 7, PotStack = 8, GardenBed = 9, HenPen = 10,
        SellTable = 11, FishTub = 12, StoreBox = 13,
        // Torn out, cut or dug up in four steps, and carried off by hand.
        Wild = 14, HeapCorner = 15, StoneHeap = 16,
        WoodPile = 17, ChopBlock = 18, RainBarrel = 19, Fence = 20, Gate = 21
    }

    /// <summary>How far a wild thing has come. Loose is out of the ground and lies there until somebody carries it off.</summary>
    public enum LotStep { Whole = 0, Half = 1, Loose = 2 }

    [Flags]
    public enum LotSteps { None = 0, Whole = 1, Half = 2, Loose = 4 }

    /// <summary>What hands and tables hold. The numbers are places in a count, so None stays 0 and nothing moves.</summary>
    public enum LotGoods { None = 0, RawFish = 1, SaltedFish = 2, DriedFish = 3, Egg = 4, Radishes = 5, BrokenPot = 6, MendedPot = 7,
        Brushwood = 8, Stump = 9, Stone = 10, Planks = 11, Net = 12, Barrel = 13, Hay = 14,
        Potatoes = 15, Carrots = 16, Cabbage = 17, Firewood = 18, MendedNet = 19 }

    /// <summary>What one press on a thing does now. The hint, the hands and the rules all read the same answer.</summary>
    public enum LotAct
    {
        None = 0, Clear, Take, PutIn, Salt, Mend, Sow, Water, Pull, TakeCoins, ChangePrice, Sleep,
        Wash, Paint, Chop, Mow, Gather, OpenGate, ShutGate,
        // Everything below is a no, and says why.
        ArmsDone = 20, NotDryYet, StillGrowing, NoEggYet, NoRoom, NotHere, NeedsBoard, NeedsPay, DoesNotFit, Empty, GrassInTheWay, BlocksTheWay, ShutsYouIn
    }

    public static class LotActs
    {
        public static bool IsNo(this LotAct act) => act == LotAct.None || act >= LotAct.ArmsDone;
        /// <summary>Goes on for as long as the button is held.</summary>
        public static bool GoesOn(this LotAct act) => act == LotAct.Clear || act == LotAct.Salt || act == LotAct.Mend || act == LotAct.Chop || act == LotAct.Wash || act == LotAct.Paint;
        /// <summary>One swing of the arms: once begun it lands, and it costs strength.</summary>
        public static bool IsStroke(this LotAct act) => act == LotAct.Clear || act == LotAct.Wash || act == LotAct.Paint || act == LotAct.Mow;
    }

    public enum VisitAnswer { NotYet = 0, Bought, TooDear, NothingForMe }

    /// <summary>One neighbour's stop at the table, as it went.</summary>
    public readonly struct LotVisit
    {
        public readonly int Day, Neighbour, Count, Coins;
        public readonly VisitAnswer Answer;
        public readonly LotGoods Goods;
        public LotVisit(int day, int neighbour, VisitAnswer answer, LotGoods goods, int count, int coins)
        {
            Day = day; Neighbour = neighbour; Answer = answer; Goods = goods; Count = count; Coins = coins;
        }
    }

    /// <summary>Things worth a sound or a small movement. No rule reads them back.</summary>
    public enum LotEventKind { Stroke, Cleared, FoundBoards, FoundCoins, FoundPot, Took, PutDown, Salted, Mended, Sown, Watered, Pulled, CoinsTaken, PriceChanged, Built, Refused, Woke, Changed, Sold, ShookHead,
        Loosened, Washed, Painted, Chopped, Mown, Gathered, GateMoved }

    public readonly struct LotEvent
    {
        public readonly LotEventKind Kind;
        public readonly int Thing, Number;
        public LotEvent(LotEventKind kind, int thing, int number) { Kind = kind; Thing = thing; Number = number; }
    }
}
