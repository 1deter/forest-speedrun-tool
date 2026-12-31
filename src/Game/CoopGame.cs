using System;
using System.Collections;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine.SceneManagement;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What an official co-op run reads of the game's co-op (T-2806): the
    // Steam lobby's own data (the host's line for the teammates' tools,
    // Data/CoopInvite), who is the host, how many other players there are
    // and how many of them wait at the end panel.
    //
    // Reads only, but for the one lobby data line the host writes. Nothing
    // goes over the game's own network and no game state changes: a player
    // without the tool notices nothing.
    //
    // The end panel's count is the game's own (IL activateEndCrash.Update;
    // game-notes *The end button in multiplayer*): the entries of
    // Scene.SceneTracker.allPlayerEntities whose IPlayerState.CurrentView
    // equals the local player's, while that is EndCrash (10) or, for the
    // shutdown button, 12.
    // ------------------------------------------------------------------
    public static class CoopGame
    {
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const int EndCrashView = 10, EndShutdownView = 12;

        private static ManualLogSource _log;
        private static bool _bound, _lobbyFailed, _viewFailed;
        private static Func<bool> _running, _client;
        private static PropertyInfo _inLobby, _init;
        private static MemberInfo _lobbyInstance, _lobbyInfo, _lobbyId;
        private static MethodInfo _setData, _getData;
        private static FieldInfo _tracker;
        private static Func<object> _inventory;
        private static Func<object, int> _view, _otherView;
        private static MemberInfo _entities;
        private static MethodInfo _getState;
        private static readonly object[] NoArgs = new object[0];

        public static void Install(ManualLogSource log) { _log = log; }

        /// A co-op game runs (hosted or joined).
        public static bool Running { get { Bind(); return Read(_running); } }

        /// The game's own HOST GAME, lobby and join screens.
        public static bool AtLobbyScene { get { return SceneManager.GetActiveScene().name == "SteamStartSceneNGUI"; } }

        /// This player joined another's game.
        public static bool IsClient { get { Bind(); return Read(_client); } }

        private static bool Read(Func<bool> f)
        {
            try { return f != null && f(); }
            catch (Exception) { return false; }
        }

        private static void Bind()
        {
            if (_bound) return;
            _bound = true;
            Type bolt = AnyType("BoltNetwork");
            if (bolt != null)
            {
                _running = FastField.StaticProperty<bool>(bolt.GetProperty("isRunning", Stat));
                _client = FastField.StaticProperty<bool>(bolt.GetProperty("isClient", Stat));
            }
            Type lobby = GameBridge.FindGameType("CoopLobby");
            if (lobby != null)
            {
                _inLobby = lobby.GetProperty("IsInLobby", Stat);
                _lobbyInstance = Member(lobby, "Instance", Stat);
                _lobbyInfo = _lobbyInstance != null ? Member(TypeOf(_lobbyInstance), "Info", Inst) : null;
                _lobbyId = _lobbyInfo != null ? Member(TypeOf(_lobbyInfo), "LobbyId", Inst) : null;
            }
            Type steam = AnyType("Steamworks.SteamMatchmaking");
            if (steam != null && _lobbyId != null)
            {
                Type id = TypeOf(_lobbyId);
                _setData = steam.GetMethod("SetLobbyData", Stat, null, new[] { id, typeof(string), typeof(string) }, null);
                _getData = steam.GetMethod("GetLobbyData", Stat, null, new[] { id, typeof(string) }, null);
            }
            Type scene = GameBridge.FindGameType("TheForest.Utils.Scene");
            if (scene != null) _tracker = scene.GetField("SceneTracker", Stat);
            if (_tracker != null) _entities = Member(_tracker.FieldType, "allPlayerEntities", Inst);
            Type player = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            FieldInfo inventory = player != null ? player.GetField("Inventory", Stat) : null;
            if (inventory != null)
            {
                // Read every frame of a co-op run: no garbage.
                _inventory = FastField.Static<object>(inventory);
                _view = FastField.InstanceProperty<int>(inventory.FieldType.GetProperty("CurrentView", Inst));
            }
            Type state = AnyType("IPlayerState"), entity = AnyType("BoltEntity");
            if (state != null && entity != null)
            {
                _otherView = FastField.InstanceProperty<int>(state.GetProperty("CurrentView"));
                MethodInfo[] all = entity.GetMethods(Inst);
                for (int i = 0; i < all.Length; i++)
                    if (all[i].Name == "GetState" && all[i].IsGenericMethodDefinition && all[i].GetParameters().Length == 0)
                        _getState = all[i].MakeGenericMethod(state);
            }
            Type setup = GameBridge.FindGameType("TheForest.Utils.GameSetup");
            if (setup != null) _init = setup.GetProperty("Init", Stat);
            string missing = "";
            if (_init == null) missing += " GameSetup.Init";
            if (_running == null || _client == null) missing += " BoltNetwork.isRunning/isClient";
            if (_inLobby == null || _lobbyId == null) missing += " CoopLobby.Instance.Info.LobbyId";
            if (_setData == null || _getData == null) missing += " SteamMatchmaking.SetLobbyData/GetLobbyData";
            if (_entities == null) missing += " SceneTracker.allPlayerEntities";
            if (_view == null) missing += " PlayerInventory.CurrentView";
            if (_getState == null || _otherView == null) missing += " BoltEntity.GetState/IPlayerState.CurrentView";
            if (missing.Length > 0 && _log != null) _log.LogWarning("Co-op run: not found in this game:" + missing + ".");
        }

        /// Why a co-op run cannot start in this game, or null.
        public static string Unusable()
        {
            Bind();
            return _running == null || _client == null || _inLobby == null || _setData == null || _getData == null
                ? "co-op runs did not set up in this game - restart the game; if it stays, tell the author" : null;
        }

        // The Steam lobby this game is in, as Steam's own id; null = none.
        private static object LobbyId()
        {
            Bind();
            if (_inLobby == null || _lobbyId == null || !(bool)_inLobby.GetValue(null, null)) return null;
            object lobby = Get(_lobbyInstance, null);
            object info = lobby != null ? Get(_lobbyInfo, lobby) : null;
            return info != null ? Get(_lobbyId, info) : null;
        }

        /// This player goes in with a saved character (CONTINUE on the invitation
        /// screen; the game itself turns it to New when there is none). Settled
        /// by the time the player stands in the world (IL, tasks/notes/T-2806.md 7).
        public static bool SavedCharacter
        {
            get
            {
                Bind();
                try { return _init != null && _init.GetValue(null, null).ToString() == "Continue"; }
                catch (Exception) { return false; }
            }
        }

        /// The host's line into the lobby's data. False: no lobby yet, or it did not take.
        public static bool WriteInvite(string line)
        {
            try
            {
                object id = LobbyId();
                return id != null && _setData != null && (bool)_setData.Invoke(null, new[] { id, CoopInvite.Key, line });
            }
            catch (Exception ex) { LobbyError("written", ex); return false; }
        }

        /// In a Steam lobby now.
        public static bool InLobby
        {
            get
            {
                try { return LobbyId() != null; }
                catch (Exception ex) { LobbyError("found", ex); return false; }
            }
        }

        /// The line in the lobby's data: "" = none, null = no lobby.
        public static string ReadInvite() { return ReadData(CoopInvite.Key); }

        /// The game's own mark on the lobby as its owner exits to the menu
        /// (IL, tasks/notes/T-2806.md 1 and 5: CoopLobby.Destroy). A teammate's
        /// game stays in the lobby, and in the dead world.
        public static bool HostLeft { get { return ReadData("destroyed") == "YES"; } }

        private static string ReadData(string key)
        {
            try
            {
                object id = LobbyId();
                if (id == null || _getData == null) return null;
                return (string)_getData.Invoke(null, new[] { id, key }) ?? "";
            }
            catch (Exception ex) { LobbyError("read", ex); return null; }
        }

        private static void LobbyError(string what, Exception ex)
        {
            if (_lobbyFailed || _log == null) return;
            _lobbyFailed = true;
            _log.LogWarning("Co-op run: the lobby's data was not " + what + ": " + (ex.InnerException ?? ex).Message);
        }

        /// The other players in the game; -1 = not read.
        public static int Others()
        {
            IList l = Entities();
            return l != null ? l.Count : -1;
        }

        private static IList Entities()
        {
            Bind();
            try
            {
                object tracker = _tracker != null ? _tracker.GetValue(null) : null;
                return tracker != null && _entities != null ? Get(_entities, tracker) as IList : null;
            }
            catch (Exception) { return null; }
        }

        /// The local player waits at the end panel; `others` / `waiting` as
        /// the game counts them (-1 = not read). Asked every frame: only the own
        /// view's cached getter runs until the player is at the panel.
        public static bool AtEndPanel(out int others, out int waiting)
        {
            others = waiting = -1;
            Bind();
            try
            {
                object inv = _inventory != null ? _inventory() : null;
                if (inv == null || _view == null) return false;
                int view = _view(inv);
                if (view != EndCrashView && view != EndShutdownView) return false;
                IList l = Entities();
                if (l == null || _getState == null || _otherView == null) return true;
                int n = 0;
                for (int i = 0; i < l.Count; i++)
                {
                    UnityEngine.Object other = l[i] as UnityEngine.Object;
                    object state = other != null ? _getState.Invoke(other, NoArgs) : null;
                    if (state != null && _otherView(state) == view) n++;
                }
                others = l.Count;
                waiting = n;
                return true;
            }
            catch (Exception ex)
            {
                if (!_viewFailed && _log != null)
                {
                    _viewFailed = true;
                    _log.LogWarning("Co-op run: the players at the end panel were not read: " + (ex.InnerException ?? ex).Message);
                }
                others = waiting = -1;
                return false;
            }
        }

        private static MemberInfo Member(Type t, string name, BindingFlags flags)
        {
            return (MemberInfo)t.GetProperty(name, flags) ?? t.GetField(name, flags);
        }

        private static Type TypeOf(MemberInfo m)
        {
            PropertyInfo p = m as PropertyInfo;
            return p != null ? p.PropertyType : ((FieldInfo)m).FieldType;
        }

        private static object Get(MemberInfo m, object on)
        {
            PropertyInfo p = m as PropertyInfo;
            return p != null ? p.GetValue(on, null) : ((FieldInfo)m).GetValue(on);
        }

        // Bolt and Steamworks live outside Assembly-CSharp.
        private static Type AnyType(string name)
        {
            Assembly[] all = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < all.Length; i++)
            {
                try { Type t = all[i].GetType(name, false); if (t != null) return t; }
                catch (Exception) { }
            }
            return null;
        }
    }
}
