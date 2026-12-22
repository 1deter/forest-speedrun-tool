// Two videos kept together by waiting only (T-1279, prototype).
//
// The rule: while playing, nothing is ever seeked. The side that is ahead
// pauses until the other has caught up. A pause keeps the player's buffer, a
// seek throws it away, and a seek that rebuffers is what made the old page
// chase itself. Only the side that is ahead is ever held, so the two can
// never both be waiting for each other.
//
// Players: { ready, state, now(), seek(t), play(), pause() } - state is
// YouTube's (1 playing, 2 paused, 3 buffering, 0 ended, 5 cued, -1 not started).
"use strict";

class PairSync {
  /// opts.hold: hold the side ahead by more than this (s of video time).
  constructor(players, opts) {
    this.P = players;
    this.refs = [0, 0];            // the video times that line up
    this.hold = (opts && opts.hold) || 0.06;
    this.mode = "paused";          // paused | lining | playing
    this.sides = players.map(() => ({ want: "pause", askedAt: -1e9, ran: false, lead: 0.12, resumeAt: 0, readySince: 0 }));
    this.rate = 1;
    this.stats = { holds: 0, seeks: 0, pausedByUser: 0 };
  }

  run(i) { return this.P[i].now() - this.refs[i]; }

  /// Both to the same run time; play: start them together once both can.
  lineUp(runTime, play, now) {
    this.P.forEach((p, i) => { this.ask(i, "pause", now); p.seek(this.refs[i] + runTime); this.stats.seeks++; });
    this.mode = play ? "lining" : "paused";
    this.since = now;
    for (const s of this.sides) s.readySince = 0;
  }
  play(now) { this.mode = "lining"; this.since = now; for (const s of this.sides) s.readySince = 0; }
  pause(now) { this.mode = "paused"; this.P.forEach((p, i) => this.ask(i, "pause", now)); }

  ask(i, want, now) {
    const s = this.sides[i];
    s.want = want; s.askedAt = now; s.ran = false;
    if (want === "play") this.P[i].play(); else this.P[i].pause();
  }

  /// Every ~50 ms (a timer, not the frame loop: a hidden tab stops frames).
  tick(now) {
    if (this.mode === "paused") return;
    const P = this.P;
    if (P.some(p => !p.ready)) return;
    if (P.some(p => p.state === 0)) { this.pause(now); return; }

    if (this.mode === "lining") {
      // Both have settled after the seek (not buffering for 0.3 s): go together.
      let all = true;
      P.forEach((p, i) => {
        const s = this.sides[i];
        if (p.state === 3 || now - s.askedAt < 300) { s.readySince = 0; all = false; return; }
        if (!s.readySince) s.readySince = now;
        if (now - s.readySince < 300) all = false;
      });
      // A player that only buffers once it plays is caught by the hold rule.
      if (!all && now - this.since < 8000) return;
      P.forEach((p, i) => this.ask(i, "play", now));
      this.mode = "playing";
      return;
    }

    for (let i = 0; i < 2; i++) {
      const p = P[i], s = this.sides[i], o = this.sides[1 - i], other = P[1 - i];
      const ahead = this.run(i) - this.run(1 - i);
      if (s.want === "play") {
        if (p.state === 1) {
          if (!s.ran) {
            s.ran = true;
            // How long this player takes from being asked to play: held sides are let go that much early.
            if (s.resumeAt) { s.lead = s.lead * 0.6 + Math.min(1, (now - s.resumeAt) / 1000) * 0.4; s.resumeAt = 0; }
          }
          s.settled = s.settled || now;
          if (ahead > this.hold && now - s.settled > 300 && o.want === "play") {
            this.ask(i, "pause", now); s.settled = 0; s.held = true; this.stats.holds++;
          }
        } else {
          s.settled = 0;
          // Paused by the viewer in the video itself: it had been playing since we asked.
          if (p.state === 2 && s.ran && now - s.askedAt > 1000) { this.stats.pausedByUser++; this.pause(now); return; }
          // The command got lost (or autoplay was refused once): ask again.
          if (p.state === 2 && !s.ran && now - s.askedAt > 2000) { s.resumeAt = 0; this.ask(i, "play", now); }
        }
      } else if (s.held) {
        // Held: go once the other is nearly here, and only while it moves.
        if (p.state === 2 && other.state === 1 && ahead <= s.lead * this.rate) {
          s.held = false; s.resumeAt = now; this.ask(i, "play", now);
        }
      }
    }
  }
}

if (typeof module !== "undefined") module.exports = { PairSync };
