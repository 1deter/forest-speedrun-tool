using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // The restart script (T-1750), run line by line against a pretend Windows:
    // what it starts, with which environment, and how many seconds after the
    // click. One `ping -n 2` is one second. Only the forms the script uses are
    // understood; any other line fails the test.
    public class RelaunchScriptTests
    {
        private const string Exe = @"C:\Games\The Forest\TheForest.exe";

        private sealed class Pc
        {
            public int OldGameEnds = 2;                 // seconds
            public int RunningEnds = 4;                 // Steam's Running flag drops
            public bool SteamUp = true;
            public bool SteamReachable = true;          // ActiveProcess\pid is not 0
            public Func<bool> SteamStarts = () => true; // whether an ask brings the game
            public int GameLives = int.MaxValue;        // seconds the started game stays up
            public int SteamStartsLater = -1;           // the exe asks Steam itself: up again after so many seconds

            public int ByHandAt = int.MaxValue;         // the runner starts the game themselves

            public int Now;
            public int Asked, AskedAt = -1, ExeAt = -1;
            public bool WindowShown, HungShown, Deleted;
            public Dictionary<string, string> GameEnv;
            public readonly List<string> Said = new List<string>();
            private readonly Dictionary<string, string> _env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            private int _up = -1, _upAgain = -1;

            private bool GameUp { get { return Now < OldGameEnds || Now >= ByHandAt || (_up >= 0 && Now - _up < GameLives) || (_upAgain >= 0 && Now >= _upAgain); } }

            public Pc Run(string argument = "")
            {
                string[] lines = ProfileSwitch.RelaunchScript(4321, Exe, true).Split(new[] { "\r\n" }, StringSplitOptions.None);
                int error = 0;
                for (int i = 0, steps = 0; i < lines.Length; i++)
                {
                    Assert.True(++steps < 20000, "the script does not end");
                    string line = lines[i].Replace("%~1", argument);
                    line = Regex.Replace(line, "%([a-z]+)%", m => _env[m.Groups[1].Value]);
                    string go = Step(line, ref error);
                    if (go == "exit") return this;
                    if (go == null) continue;
                    i = Array.IndexOf(lines, ":" + go);
                    Assert.True(i >= 0, "no label " + go);
                }
                return this;
            }

            /// The label to go to, "exit", or null for the next line.
            private string Step(string line, ref int error)
            {
                Match m;
                if (line.StartsWith("echo ")) Said.Add(line.Substring(5).Trim());
                if (line.Length == 0 || line[0] == ':' || line.StartsWith("rem ") || line.StartsWith("echo") || line.StartsWith("@echo") ||
                    line.StartsWith("chcp ") || line.StartsWith("cd /d ") || line == "pause >nul") return null;
                if (line == "exit /b") return "exit";
                if (line.StartsWith("goto ")) return line.Substring(5);
                if (line == "ping -n 2 127.0.0.1 >nul") { Now++; return null; }
                if (line == "del \"%~f0\"") { Deleted = true; return null; }
                if ((m = Regex.Match(line, @"^set /a ([a-z]+)\+=1$")).Success)
                {
                    _env[m.Groups[1].Value] = (int.Parse(_env[m.Groups[1].Value]) + 1).ToString();
                    return null;
                }
                if ((m = Regex.Match(line, @"^set (\w+)=(.*)$")).Success) { _env[m.Groups[1].Value] = m.Groups[2].Value; return null; }
                if ((m = Regex.Match(line, "^if \"(.*?)\"==\"(.*?)\" (.*)$")).Success) return m.Groups[1].Value == m.Groups[2].Value ? Step(m.Groups[3].Value, ref error) : null;
                if ((m = Regex.Match(line, @"^if (not )?errorlevel 1 (.*)$")).Success) return (error >= 1) != m.Groups[1].Success ? Step(m.Groups[2].Value, ref error) : null;
                if ((m = Regex.Match(line, @"^if (\d+) (geq|lss|equ) (\d+) (.*)$")).Success)
                {
                    int a = int.Parse(m.Groups[1].Value), b = int.Parse(m.Groups[3].Value);
                    bool yes = m.Groups[2].Value == "geq" ? a >= b : m.Groups[2].Value == "lss" ? a < b : a == b;
                    return yes ? Step(m.Groups[4].Value, ref error) : null;
                }
                if ((m = Regex.Match(line, @"^\((.*) \|\| (goto \w+)\)$")).Success)
                {
                    Step(m.Groups[1].Value, ref error);
                    return error >= 1 ? Step(m.Groups[2].Value, ref error) : null;
                }
                if (line.StartsWith("reg query \"" + ProfileSwitch.SteamAppKey + "\" /v Running")) { error = Now < RunningEnds ? 0 : 1; return null; }
                if (line == "reg query \"" + ProfileSwitch.SteamProcessKey + "\" /v pid 2>nul | find \"0x0\" >nul") { error = SteamReachable ? 1 : 0; return null; }
                if (line.StartsWith("tasklist /fi \"PID eq 4321\"")) { error = Now < OldGameEnds ? 0 : 1; return null; }
                if (line.StartsWith("tasklist /fi \"IMAGENAME eq steam.exe\"")) { error = SteamUp ? 0 : 1; return null; }
                if (line.StartsWith("tasklist /fi \"IMAGENAME eq TheForest.exe\"")) { error = GameUp ? 0 : 1; return null; }
                if (line == "start \"\" " + ProfileSwitch.RelaunchUrl)
                {
                    Asked++; AskedAt = Now;
                    if (SteamStarts()) _up = Now + 3;
                    return null;
                }
                if (line == "start \"\" \"" + Exe + "\"")
                {
                    ExeAt = _up = Now;
                    if (SteamStartsLater >= 0) _upAgain = Now + SteamStartsLater;
                    GameEnv = new Dictionary<string, string>(_env);
                    return null;
                }
                if (line == "start \"Forest Overlay\" cmd /c \"\"%~f0\" lost\"") { WindowShown = true; return null; }
                if (line == "start \"Forest Overlay\" cmd /c \"\"%~f0\" hung\"") { HungShown = true; return null; }
                throw new InvalidOperationException("not understood: " + line);
            }

            public string Env(string name) { string v; return GameEnv != null && GameEnv.TryGetValue(name, out v) ? v : null; }
        }

        [Fact]
        public void SteamStartsTheGameAsBefore()
        {
            Pc pc = new Pc().Run();
            Assert.Equal(1, pc.Asked);
            Assert.InRange(pc.AskedAt, 4, 5);
            Assert.Equal(-1, pc.ExeAt);
            Assert.False(pc.WindowShown);
            Assert.True(pc.Deleted);
        }

        [Fact]
        public void ASteamThatStillCountsTheOldGameIsNotAsked()
        {
            // I-0680: the ask was refused and the exe came 112 s after the click, without Steam.
            Pc pc = new Pc { RunningEnds = int.MaxValue, SteamStarts = () => false }.Run();
            Assert.Equal(0, pc.Asked);
            Assert.InRange(pc.ExeAt, 15, 20);
            Assert.Equal("242760", pc.Env("SteamAppId"));
            Assert.Equal("242760", pc.Env("SteamGameId"));
            Assert.Equal(ProfileSwitch.RelaunchByExe, pc.Env(ProfileSwitch.RelaunchVariable));
            Assert.False(pc.WindowShown);
            Assert.True(pc.Deleted);
        }

        [Fact]
        public void AGameStartedByHandMeanwhileIsLeftAlone()
        {
            Pc pc = new Pc { RunningEnds = int.MaxValue, ByHandAt = 10 }.Run();
            Assert.Equal(0, pc.Asked);
            Assert.Equal(-1, pc.ExeAt);
            Assert.True(pc.Deleted);
        }

        [Fact]
        public void AFlagLeftByASteamThatIsClosedStillAsksSteam()
        {
            Pc pc = new Pc { RunningEnds = int.MaxValue, SteamUp = false }.Run();
            Assert.Equal(1, pc.Asked);
            Assert.Equal(-1, pc.ExeAt);
        }

        [Fact]
        public void AnAskThatBringsNothingEndsInTheExeWithSteamsId()
        {
            Pc pc = new Pc { SteamStarts = () => false }.Run();
            Assert.Equal(1, pc.Asked);
            Assert.InRange(pc.ExeAt - pc.AskedAt, 90, 91);
            Assert.Equal("242760", pc.Env("SteamAppId"));
            Assert.False(pc.WindowShown);
        }

        [Theory]
        [InlineData(4)]              // v0.24.527's smoke: Running read as 0, the ask refused, the game had no saves
        [InlineData(int.MaxValue)]
        public void ASteamTheGameCannotReachOpensTheWindowNotAGameWithoutSaves(int runningEnds)
        {
            Pc pc = new Pc { SteamReachable = false, RunningEnds = runningEnds, SteamStarts = () => false }.Run();
            Assert.Equal(-1, pc.ExeAt);
            Assert.True(pc.WindowShown);
            Assert.False(pc.Deleted);
        }

        [Fact]
        public void WithNoSteamTheExeIsLeftToStartSteamItself()
        {
            // With the ids the game would run without Steam; without them it starts Steam, ends, and comes back.
            Pc pc = new Pc { SteamUp = false, SteamStarts = () => false, GameLives = 10, SteamStartsLater = 30 }.Run();
            Assert.InRange(pc.ExeAt - pc.AskedAt, 10, 11);
            Assert.Null(pc.Env("SteamAppId"));
            Assert.Null(pc.Env("SteamGameId"));
            Assert.Null(pc.Env(ProfileSwitch.RelaunchVariable));   // that Steam would hand it on to every later game
            Assert.False(pc.WindowShown);
            Assert.True(pc.Deleted);
        }

        [Theory]
        [InlineData(0)]    // never came up
        [InlineData(10)]   // ended by itself, as a refused one does
        public void AGameThatDoesNotStayUpOpensTheWindow(int lives)
        {
            Pc pc = new Pc { RunningEnds = int.MaxValue, GameLives = lives }.Run();
            Assert.True(pc.WindowShown);
            Assert.False(pc.Deleted);   // the window is this same file: it deletes it
        }

        [Theory]
        [InlineData(4)]              // Steam no longer marks it running
        [InlineData(int.MaxValue)]   // it still does
        public void AnOldGameThatNeverClosesGetsNoSecondOneBesideIt(int runningEnds)
        {
            Pc pc = new Pc { OldGameEnds = int.MaxValue, RunningEnds = runningEnds }.Run();
            Assert.Equal(0, pc.Asked);
            Assert.Equal(-1, pc.ExeAt);
            Assert.True(pc.HungShown);
            Assert.False(pc.Deleted);
        }

        [Fact]
        public void ASteamThatStartsSlowlyIsNotCalledAFailure()
        {
            Pc pc = new Pc { SteamUp = false, SteamStarts = () => false, GameLives = 10, SteamStartsLater = 120 }.Run();
            Assert.False(pc.WindowShown);
        }

        [Theory]
        [InlineData("lost", "The Forest is not running")]
        [InlineData("hung", "The Forest did not close")]
        public void TheWindowSaysWhatToDoStartsNothingAndDeletesTheFile(string argument, string says)
        {
            Pc pc = new Pc().Run(argument);
            Assert.Equal(says, pc.Said.First(l => l.Length > 0).Substring(0, says.Length));
            Assert.DoesNotContain(pc.Said, l => l.StartsWith(argument == "lost" ? "The Forest did not close" : "The Forest is not running"));
            Assert.Equal(0, pc.Asked);
            Assert.Equal(-1, pc.ExeAt);
            Assert.True(pc.Deleted);
            Assert.Contains(pc.Said, l => l.Contains(argument == "lost" ? "Close Steam" : "Task Manager"));
            Assert.Contains(pc.Said, l => l.Contains("Press any key"));
        }

        [Fact]
        public void NoSteamAppIdFileIsWritten()
        {
            string a = ProfileSwitch.RelaunchScript(1, Exe);
            Assert.DoesNotContain("steam_appid", a);
            // the only redirections are to nul
            Assert.Empty(Regex.Matches(a, @">(?!nul)"));
        }

        [Fact]
        public void TheNoticeIsOnlyForAGameTheScriptStartedWithoutSteam()
        {
            Assert.True(ProfileSwitch.StartedWithoutSteam("exe", false));
            Assert.False(ProfileSwitch.StartedWithoutSteam("exe", true));
            Assert.False(ProfileSwitch.StartedWithoutSteam("exe", null));
            Assert.False(ProfileSwitch.StartedWithoutSteam("", false));
            Assert.False(ProfileSwitch.StartedWithoutSteam(null, false));
            Assert.Contains("unknown", ProfileSwitch.RelaunchedLine(null));
            Assert.Contains("NO", ProfileSwitch.RelaunchedLine(false));
            Assert.Contains("yes", ProfileSwitch.RelaunchedLine(true));
        }
    }
}
