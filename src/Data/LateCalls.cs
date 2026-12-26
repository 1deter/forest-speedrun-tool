using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Calls the game has set for later (Unity's Invoke), put off by a time
    // that was not to count: a replay the watcher looked at. How long such a
    // call still has cannot be asked, so none is touched before it comes.
    // One that comes in between waits, and is set anew at the end with what it
    // had left at the beginning. One still to come then owes the time that
    // passed: when it comes it is set once more, that much later. One that
    // repeats is to be taken off by the caller as it waits or is set later.
    //
    // Who it is called on is compared as an object; a call is that and its name.
    // ------------------------------------------------------------------
    public sealed class LateCalls
    {
        public struct Call
        {
            public object On;
            public string Name;
            public float After;       // seconds from the end on
            public float Every;       // and again each so many seconds; 0 = once
        }

        private readonly Dictionary<object, Dictionary<string, float>> _owed = new Dictionary<object, Dictionary<string, float>>();
        private readonly List<Call> _waits = new List<Call>();
        private bool _held;
        private float _from;

        public bool Held { get { return _held; } }

        public void Begin(float t)
        {
            _held = true;
            _from = t;
            _waits.Clear();
        }

        /// It comes: true = let it. Else it waits for the end, or, `again` above 0, is to be set once more that much later.
        public bool Comes(object on, string name, float t, out float again, float every = 0f)
        {
            again = 0f;
            float owed = Take(on, name);
            if (_held)
            {
                Call c;
                c.On = on;
                c.Name = name;
                c.After = t - _from + owed;
                c.Every = every;
                for (int i = 0; i < _waits.Count; i++) if (_waits[i].On.Equals(on) && _waits[i].Name == name) return false;
                _waits.Add(c);
                return false;
            }
            again = owed;
            return owed <= 0f;
        }

        /// Before End: this one is still to come.
        public void Owes(object on, string name, float t)
        {
            if (!_held) return;
            Dictionary<string, float> all;
            if (!_owed.TryGetValue(on, out all)) _owed[on] = all = new Dictionary<string, float>();
            float was;
            all.TryGetValue(name, out was);
            all[name] = was + t - _from;
        }

        /// This call came meanwhile and waits.
        public bool Waits(object on, string name)
        {
            for (int i = 0; i < _waits.Count; i++) if (_waits[i].On.Equals(on) && _waits[i].Name == name) return true;
            return false;
        }

        /// Those that came meanwhile, to be set anew.
        public Call[] End()
        {
            _held = false;
            Call[] all = _waits.ToArray();
            _waits.Clear();
            return all;
        }

        /// The game sets its calls anew from now, whatever they owed.
        public void Forget(object on)
        {
            _owed.Remove(on);
            for (int i = _waits.Count - 1; i >= 0; i--) if (_waits[i].On.Equals(on)) _waits.RemoveAt(i);
        }

        /// Those that are gone for good owe nothing any more.
        public void Prune(Predicate<object> gone)
        {
            List<object> old = null;
            foreach (object on in _owed.Keys) if (gone(on)) { if (old == null) old = new List<object>(); old.Add(on); }
            for (int i = 0; old != null && i < old.Count; i++) _owed.Remove(old[i]);
        }

        /// Another level: none of them is there any more.
        public void Clear()
        {
            _held = false;
            _owed.Clear();
            _waits.Clear();
        }

        private float Take(object on, string name)
        {
            Dictionary<string, float> all;
            float owed;
            if (!_owed.TryGetValue(on, out all) || !all.TryGetValue(name, out owed)) return 0f;
            all.Remove(name);
            if (all.Count == 0) _owed.Remove(on);
            return owed;
        }
    }
}
