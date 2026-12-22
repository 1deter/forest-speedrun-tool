namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The Kind words of a trigger row on Practice > EDIT (T-1285, author
    // 2026-12-22): the clock's are FIRST INPUT / ITEM / EVENT, a
    // checkpoint's and the end's ITEM / EVENT / KEY. No ZONE: zones are
    // drawn in the world editor ("that's what the zone editor is for"); no
    // KEY start: starting by hand is the free timer's. A trigger of a kind
    // its list lacks (a zone, an old spot's manual start) lights none, and
    // stays as it is until another kind is picked. Pure, tested.
    // ------------------------------------------------------------------
    public static class TriggerKinds
    {
        public const int ClockFirstInput = 0, ClockItem = 1, ClockEvent = 2;
        public const int SplitItem = 0, SplitEvent = 1, SplitKey = 2;

        /// The lit word of `t`'s Kind list (`clock`: the start's), -1 for none.
        public static int Index(Trigger t, bool clock)
        {
            if (clock)
            {
                if (t.IsFirstInput) return ClockFirstInput;
                if (t.Kind == TriggerKind.Item) return ClockItem;
                if (t.Kind == TriggerKind.Event) return ClockEvent;
                return -1;
            }
            if (t.Kind == TriggerKind.Item) return SplitItem;
            if (t.Kind == TriggerKind.Event) return SplitEvent;
            if (t.Kind == TriggerKind.Manual) return SplitKey;
            return -1;
        }

        /// The trigger a click on word `pick` makes: a new one of that kind,
        /// nothing kept from the old (an item not picked yet, an event not
        /// picked yet). An unknown word leaves `was`.
        public static Trigger Picked(Trigger was, bool clock, int pick)
        {
            Trigger t = new Trigger();
            if (clock && pick == ClockFirstInput) return FirstInput();
            if (pick == (clock ? ClockItem : SplitItem))
            {
                t.Kind = TriggerKind.Item;
                t.Compare = Comparison.Changed;
                return t;
            }
            if (pick == (clock ? ClockEvent : SplitEvent))
            {
                t.Kind = TriggerKind.Event;
                t.EventName = "";
                return t;
            }
            if (!clock && pick == SplitKey)
            {
                t.Kind = TriggerKind.Manual;
                return t;
            }
            return was;
        }

        /// The default start of a timed spot (author, 2026-12-14 and 2026-12-22):
        /// the clock starts on the first input.
        public static Trigger FirstInput()
        {
            Trigger t = new Trigger();
            t.Kind = TriggerKind.Event;
            t.EventName = TriggerParser.FirstInput;
            return t;
        }

        /// An item trigger picked in the editor: any change of that item.
        public static void PickItem(ref Trigger t, int itemId)
        {
            t.Kind = TriggerKind.Item;
            t.ItemId = itemId;
            t.Compare = Comparison.Changed;
            t.Amount = 0;
            t.Relative = false;
        }

        /// What an older item trigger waits for, for the editor's row under the
        /// item ("3 or more", "2 or more over the start"); "" for a change one.
        public static string OldItemRule(Trigger t)
        {
            if (t.Kind != TriggerKind.Item || t.Compare == Comparison.Changed) return "";
            string n = t.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string what = t.Compare == Comparison.AtLeast ? n + " or more"
                        : t.Compare == Comparison.AtMost ? n + " or fewer"
                        : "exactly " + n;
            return t.Relative ? what + " over the start" : what;
        }

        /// The trigger of an editor row (-2 the clock, -3 the end, else a
        /// checkpoint's place) set to `t`; false when the row is gone.
        public static bool Set(Segment s, int slot, Trigger t)
        {
            if (s == null) return false;
            if (slot == -2) { s.Start = t; return true; }
            if (slot == -3) { s.End = t; return true; }
            if (slot < 0 || slot >= s.Checkpoints.Count) return false;
            s.Checkpoints[slot] = t;
            return true;
        }

        /// The zone editor's remove on the start: a start zone goes back to the
        /// first input (true); any other start is left alone.
        public static bool RemoveStartZone(Segment s)
        {
            if (s == null || s.Start.Kind != TriggerKind.Zone) return false;
            s.Start = FirstInput();
            return true;
        }
    }
}
