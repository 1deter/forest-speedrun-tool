using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// How one piece of the game's interface was drawn: a text, a picture or a bar.
    public struct UiState
    {
        public string Text;      // a label's
        public string Pic;       // a sprite's or a picture's name
        public float Fill;       // of a bar, 0 to 1
        public int W, H;
        public Vector3 P;        // from its card's own place
        public float Sx, Sy;     // against its card's size
        public uint Color;       // rrggbbaa
        public bool Turned;      // it stands turned by Turn degrees against its card; else as the game has it
        public float Turn;

        /// As it stands in the file.
        public string Write()
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            return Line(Text) + "|" + Line(Pic) + "|" + F(Fill) + "|" + W.ToString(inv) + "|" + H.ToString(inv) + "|" +
                   F(P.x) + "|" + F(P.y) + "|" + F(P.z) + "|" + F(Sx) + "|" + F(Sy) + "|" + Color.ToString("x8", inv) + (Turned ? "|" + F(Turn) : "");
        }

        /// From field `at` on. False when it is broken.
        public static bool Read(string[] p, int at, out UiState s)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            s = new UiState();
            float x, y, z;
            if (p.Length < at + 11 || !N(p[at + 2], out s.Fill) || !int.TryParse(p[at + 3], NumberStyles.Integer, inv, out s.W) ||
                !int.TryParse(p[at + 4], NumberStyles.Integer, inv, out s.H) || !N(p[at + 5], out x) || !N(p[at + 6], out y) || !N(p[at + 7], out z) ||
                !N(p[at + 8], out s.Sx) || !N(p[at + 9], out s.Sy) || !uint.TryParse(p[at + 10], NumberStyles.AllowHexSpecifier, inv, out s.Color)) return false;
            s.Turned = p.Length > at + 11 && N(p[at + 11], out s.Turn);
            s.Text = Words(p[at]);
            s.Pic = Words(p[at + 1]);
            s.P = new Vector3(x, y, z);
            return true;
        }

        // A line of the file holds no line break and no bar between fields.
        internal static string Line(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.IndexOf('\\') < 0 && s.IndexOf('\n') < 0 && s.IndexOf('\r') < 0 && s.IndexOf('|') < 0) return s;
            return s.Replace("\\", "\\\\").Replace("\r", "").Replace("\n", "\\n").Replace("|", "\\i");
        }

        internal static string Words(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] != '\\' || i + 1 >= s.Length) { sb.Append(s[i]); continue; }
                i++;
                sb.Append(s[i] == 'n' ? '\n' : s[i] == 'i' ? '|' : s[i]);
            }
            return sb.ToString();
        }

        private static string F(float v) { return ActorSet.Q(v, 1000f).ToString("0.###", CultureInfo.InvariantCulture); }

        internal static bool N(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }
    }

    // ------------------------------------------------------------------
    // The cards the game showed over the inventory in a run (T-1281): the
    // hovered item's name, text and numbers, the hints on the mat, and which
    // cursor picture it was. Kept is what was DRAWN, piece by piece, not
    // why: the texts are made from the runner's own amounts, wear and key
    // bindings, in their language. The same state of a piece is written
    // once however often it comes back. Own lines in the .run, which older
    // readers and the site skip:
    //
    //   uw|<n>|<card>|<path>          a piece (BagTrack.PathHash below its card), n from 0
    //   us|<n>|<text>|<picture>|<fill>|<w>|<h>|<x>|<y>|<z>|<sx>|<sy>|<rrggbbaa>[|<turned by>]
    //   u|<t>|<piece>|<state>         it is drawn so from t on, nothing = not drawn
    //   up|<t>|<card>|<x>|<y>|<z>     the card is there: from the middle of
    //                                 the screen in screen heights, z = depth
    //
    // Out of the menus (T-1520) the same for what the HUD shows at a
    // building: the count over a blueprint, a trap's and those at the holders (logs,
    // sticks, a rabbit cage: Holder on, one for each the game has) stand on something in
    // the world, so their `up` is that place in it, and goes evenly between two
    // close in time; the HUD's own icons stand still on the screen, no `up`.
    // From Extra on it is whatever else the game's HUD lets stand on something in the world (a drying
    // rack, a garden, a fire); those are not known by number, so the run says which it means:
    //
    //   uc|<card>|<path>              where the card is in the game's HUD
    //
    // Card Lines is the game's lines at the bottom left (GATHER LOGS 1/92, an item taken, a
    // tutorial; T-1603). They come and go, several of a kind at once, so a piece's path starts with
    // its kind and which of them it is, and its place is from the piece it hangs on: a line that
    // slides in is then one piece that moves, not all of its texts anew.
    //
    //   ul|<kind>                     a kind of line that came up, by its name in the game
    //
    // The last card is the game's pause menu (T-1670), its options pages too. The game draws it in
    // panels that slide and fade by themselves, so its pieces have the colour they were seen in.
    // The text of the ghost tint's box there is its swatch's colour (OptionRows.SwatchText, T-2030); the box itself is clear since T-2256.
    // ------------------------------------------------------------------
    public sealed class UiTrack
    {
        /// The cards; Game/UiWatch says what they are in the game.
        public const int Item = 0, Clothes = 1, Remove = 2, Equip = 3, Cursor = 4, Mat = 5, Cog = 6, Blueprint = 7, Trap = 8, Icons = 9, Holder = 10, Holders = 16, Extra = Holder + Holders, Extras = 64, Lines = Extra + Extras, Pause = Lines + 1, Cards = Pause + 1;

        /// Out of the inventory: shown while no menu is open, and the pause menu; the others belong to the inventory.
        public static bool InWorld(int card) { return card >= Blueprint; }
        /// The run says where it is in the game's HUD (`uc`); the others have a place of their own that is known.
        public static bool Placed(int card) { return card >= Extra && card < Lines; }
        /// Stands on a place in the world.
        public static bool Follows(int card) { return card == Blueprint || card == Trap || (card >= Holder && card < Lines); }

        // Safety stops, far above two hours of play.
        public const int MaxWidgets = 4000;   // all of the options pages are some 800
        public const int MaxKinds = 200;
        public const int MaxStates = 60000;
        public const int MaxChanges = 400000;

        public struct Change
        {
            public float T;
            public int Of;       // a piece, or the card of a place
            public int State;    // -1 = not drawn
            public Vector3 P;
        }

        public sealed class Widget
        {
            public int Card;
            public uint Path;
            internal readonly KeyList<Change> Changes = new KeyList<Change>(4);
        }

        public readonly List<Widget> Widgets = new List<Widget>();
        public readonly KeyList<UiState> States = new KeyList<UiState>(4);
        internal readonly List<string> StateLines = new List<string>();
        internal readonly KeyList<Change> Changes = new KeyList<Change>(4), Moves = new KeyList<Change>(4);
        private readonly KeyList<Change>[] _places = new KeyList<Change>[Cards];
        private readonly Dictionary<string, int> _known = new Dictionary<string, int>();

        /// The kinds of line that came up, each once.
        public readonly List<string> Kinds = new List<string>();

        public void Kind(string kind)
        {
            if (!string.IsNullOrEmpty(kind) && Kinds.Count < MaxKinds && !Kinds.Contains(kind)) Kinds.Add(kind);
        }

        /// Where each card from Extra on is in the game's HUD; null = not said.
        private readonly string[] _where = new string[Extras];
        internal readonly List<int> Told = new List<int>();   // those said, in their order

        /// The card (Extra or more) is the one at `path`. The first word counts.
        public void Tell(int card, string path)
        {
            if (!Placed(card) || string.IsNullOrEmpty(path) || _where[card - Extra] != null) return;
            _where[card - Extra] = path;
            Told.Add(card);
        }

        public string WhereOf(int card) { return Placed(card) ? _where[card - Extra] : null; }

        public UiTrack()
        {
            for (int i = 0; i < Cards; i++) _places[i] = new KeyList<Change>(4);
        }

        public bool Empty { get { return Changes.Count == 0; } }
        public int Count { get { return Changes.Count + Moves.Count; } }

        // --- recording -----------------------------------------------------------

        /// A piece that is drawn: its number, -1 when the run holds no more. The same piece has the same
        /// number, also when the game built its interface anew.
        public int Add(int card, uint path)
        {
            for (int i = 0; i < Widgets.Count; i++) if (Widgets[i].Card == card && Widgets[i].Path == path) return i;
            if (Widgets.Count >= MaxWidgets) return -1;
            Widget w = new Widget();
            w.Card = card;
            w.Path = path;
            Widgets.Add(w);
            return Widgets.Count - 1;
        }

        /// It is drawn so from t on.
        public void Draw(float t, int widget, UiState s)
        {
            s.Text = s.Text ?? "";
            s.Pic = s.Pic ?? "";
            string line = s.Write();
            int n;
            if (!_known.TryGetValue(line, out n))
            {
                if (States.Count >= MaxStates) { Hide(t, widget); return; }   // rather none than another's text
                n = AddState(line, s);
            }
            Set(ActorSet.KeyTime(t), widget, n);
        }

        /// It is no longer drawn.
        public void Hide(float t, int widget) { Set(ActorSet.KeyTime(t), widget, -1); }

        /// The card stands there from t on.
        public void Place(float t, int card, Vector3 p)
        {
            p = new Vector3(ActorSet.Q(p.x, 10000f), ActorSet.Q(p.y, 10000f), ActorSet.Q(p.z, 1000f));
            KeyList<Change> own = _places[card];
            if (Moves.Count >= MaxChanges || (own.Count > 0 && (own[own.Count - 1].P - p).sqrMagnitude < 1e-8f)) return;
            AddPlace(ActorSet.KeyTime(t), card, p);
        }

        private const float FollowStep = 0.03f;
        private const float FollowGap = 0.25f;
        private readonly float[] _followed = new float[Cards];   // when it was last read

        /// A card that stands on something in the world is there now; `came`: it was not up before.
        public void Follow(float t, int card, Vector3 p, bool came)
        {
            t = ActorSet.KeyTime(t);
            KeyList<Change> own = _places[card];
            float before = _followed[card];
            _followed[card] = t;
            if (own.Count > 0)
            {
                Change last = own[own.Count - 1];
                if ((p - last.P).sqrMagnitude < FollowStep * FollowStep) return;
                if (!came && before > last.T && Moves.Count < MaxChanges) AddPlace(before, card, last.P);   // it stayed until then
            }
            if (Moves.Count < MaxChanges) AddPlace(t, card, new Vector3(ActorSet.Q(p.x, 100f), ActorSet.Q(p.y, 100f), ActorSet.Q(p.z, 100f)));
        }

        private int AddState(string line, UiState s)
        {
            States.Add(s);
            StateLines.Add(line);
            _known[line] = States.Count - 1;
            return States.Count - 1;
        }

        private void Set(float t, int widget, int state)
        {
            if (widget < 0 || widget >= Widgets.Count || Changes.Count >= MaxChanges) return;
            KeyList<Change> own = Widgets[widget].Changes;
            if ((own.Count > 0 ? own[own.Count - 1].State : -1) == state) return;
            Change c = new Change();
            c.T = t;
            c.Of = widget;
            c.State = state;
            own.Add(c);
            Changes.Add(c);
        }

        private void AddPlace(float t, int card, Vector3 p)
        {
            Change c = new Change();
            c.T = t;
            c.Of = card;
            c.P = p;
            _places[card].Add(c);
            Moves.Add(c);
        }

        // --- playing back ------------------------------------------------------------

        /// The state (a number in States) a piece is drawn in at t; -1 = not drawn.
        public int StateAt(int widget, float t)
        {
            KeyList<Change> own = Widgets[widget].Changes;
            int at = Last(own, t);
            return at >= 0 && own[at].State < States.Count ? own[at].State : -1;
        }

        public bool PlaceAt(int card, float t, out Vector3 p)
        {
            int at = Last(_places[card], t);
            p = at >= 0 ? _places[card][at].P : Vector3.zero;
            return at >= 0;
        }

        /// Where in the world a card stood at t.
        public bool FollowAt(int card, float t, out Vector3 p)
        {
            KeyList<Change> own = _places[card];
            int at = Last(own, t);
            p = at >= 0 ? own[at].P : Vector3.zero;
            if (at < 0 || at + 1 >= own.Count) return at >= 0;
            float span = own[at + 1].T - own[at].T;
            if (span > 0f && span <= FollowGap) p += (own[at + 1].P - p) * ((t - own[at].T) / span);
            return true;
        }

        /// It has pieces of the cards out of the menus (`world`), or of those in them.
        public bool HasAny(bool world)
        {
            for (int i = 0; i < Widgets.Count; i++) if (Widgets[i].Card < Cards && InWorld(Widgets[i].Card) == world) return true;
            return false;
        }

        public bool Has(int card)
        {
            for (int i = 0; i < Widgets.Count; i++) if (Widgets[i].Card == card) return true;
            return false;
        }

        private static int Last(KeyList<Change> own, float t)
        {
            int lo = 0, hi = own.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (own[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            return lo - 1;
        }

        // --- the lines -----------------------------------------------------------------

        public static bool IsLine(string first) { return first == "u" || first == "uc" || first == "ul" || first == "uw" || first == "us" || first == "up"; }

        /// One line of a file; a broken one, or one out of its order, is skipped.
        public void Parse(string[] p)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            int n, of;
            float t;
            if (p[0] == "uc")
            {
                if (p.Length >= 3 && int.TryParse(p[1], NumberStyles.None, inv, out of)) Tell(of, UiState.Words(p[2]));
                return;
            }
            if (p[0] == "ul")
            {
                if (p.Length >= 2) Kind(UiState.Words(p[1]));
                return;
            }
            if (p[0] == "uw")
            {
                uint path;
                if (p.Length < 4 || !int.TryParse(p[1], NumberStyles.None, inv, out n) || n != Widgets.Count ||
                    !int.TryParse(p[2], NumberStyles.None, inv, out of) || !uint.TryParse(p[3], NumberStyles.AllowHexSpecifier, inv, out path)) return;
                Widget w = new Widget();   // of a card that is not known here it is only never shown
                w.Card = of;
                w.Path = path;
                if (n < MaxWidgets) Widgets.Add(w);
                return;
            }
            if (p[0] == "us")
            {
                UiState s;
                if (p.Length < 3 || !int.TryParse(p[1], NumberStyles.None, inv, out n) || n != States.Count || n >= MaxStates) return;
                if (!UiState.Read(p, 2, out s)) return;
                AddState(string.Join("|", p, 2, Math.Min(p.Length - 2, 12)), s);
                return;
            }
            if (p.Length < 4 || !UiState.N(p[1], out t) || !int.TryParse(p[2], NumberStyles.None, inv, out of)) return;
            if (p[0] == "u")
            {
                if (p[3].Length == 0) n = -1;
                else if (!int.TryParse(p[3], NumberStyles.None, inv, out n)) return;
                if (of >= Widgets.Count) return;
                KeyList<Change> own = Widgets[of].Changes;
                if (own.Count == 0 || own[own.Count - 1].T <= t) Set(t, of, n);
                return;
            }
            float x, y, z;
            if (p[0] != "up" || p.Length < 6 || of >= Cards || Moves.Count >= MaxChanges || !UiState.N(p[3], out x) || !UiState.N(p[4], out y) || !UiState.N(p[5], out z)) return;
            KeyList<Change> places = _places[of];
            if (places.Count == 0 || places[places.Count - 1].T <= t) AddPlace(t, of, new Vector3(x, y, z));
        }
    }
}
