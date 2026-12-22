# The stat dial and held pictures: IL answers for T-1219 and T-1218

Read on 2026-12-22 with `tools/ILScan` from the installed `Assembly-CSharp.dll`;
no game was started and **nothing here was proved live**. "Read" = in the IL.
"Inferred" = my conclusion from it. "Data" = it sits in a prefab or scene, so
IL can't say it.

## Q1. What writes the dial

**Read.** `PlayerStats.Update()` (private, instance) writes it itself, **every
frame**, straight into the pieces; there is no drawing method apart from the
armour marks. It also runs while `timeScale` is 0 (it tests only that
`Scene.Atmosphere` exists and that this is no dedicated server).
It reaches the pieces by its private field `Hud` or by the static `Scene.HudGui`
(the same object: `Awake` copies one to the other).

All pieces are public instance fields of `HudGui`. `UISprite` fills are set by
the `fillAmount` property (`UIBasicSprite`, clamped to 0..1).

| Piece | Field (type) | What is set |
|---|---|---|
| Health | `HealthBar` (`UISprite`) | `fillAmount` |
| Health it is healing to | `HealthBarTarget` (`UISprite`) | `fillAmount`; `enabled` only while `Health < HealthTarget` |
| Stamina, energy | `StaminaBar`, `EnergyBar` (`UISprite`) | `fillAmount` |
| Stomach | `Stomach` (`UISprite`) | `fillAmount` |
| Starving timer | `StomachStarvation` (`UISprite`) | its object `SetActive`, `fillAmount` |
| Water | `Hydration` (`UISprite`) | `fillAmount` |
| Thirst damage timer | `ThirstDamageTimer` (`UISprite`) | its object `SetActive`, `fillAmount` |
| Armour rings | `ArmorBar`, `ColdArmorBar` (`UISprite`) | `fillAmount` |
| Armour marks | `ArmorNibbles` (`UISprite[]`) | `enabled` and `color`, **on change only** |
| Air | `AirReserve` (`UISprite`) | its object `SetActive`, `fillAmount` |
| "Low" marks | `HealthBarOutline`, `StaminaBarOutline`, `EnergyBarOutline`, `StomachOutline`, `ThirstOutline`, `AirReserveOutline` (`GameObject`) | `SetActive` |
| Damage flash | `StomachStarvationTween`, `ThirstDamageTimerTween` (`TweenColor`) | `ResetToBeginning()`, `PlayForward()` at each hit |
| Energy flash | `EnergyFlash` (`GameObject`) | `SetActive`, from two coroutines, not `Update` |

- The low marks are only switched on and off by the code. **Data:** whether they
  blink by a tween of their own.
- `ArmorNibbles` are written by `PlayerStats.UpdateArmorNibbles()` (private,
  instance, no arguments), called from `Awake`, the `OnDeserialized` routine,
  `AddArmorVisible` and `HitArmor`.
- `EnergyFlash` is on during `PlayerStats.AdrenalineRush` and during
  `WalkmanControler.RegenerationRoutine` (music playing, `Energy < 100`).
- Four places outside `Update` also write `StomachStarvation` (on) and
  `Hydration`: `setupFirstDayConditions`, `KillPlayer`, the `WakeFromKnockOut`
  and `OnDeserialized` routines.
- Not `PlayerStats`: the stealth eye (`EyeIcon`, `EyeIconFill1`, `EyeIconFill2`)
  is written by `playerStealthMeter.Update`; `FuelReserve` by
  `chainSawAttackSetup.Update` and `flameThrowerController.Update`.

**When to write over it.** Read: NGUI builds the picture for all panels in one
go, in the first `UIPanel.LateUpdate` of the frame. Inferred: values written in a
plugin's own `LateUpdate` may come after that and never show, because the game's
next `Update` puts the watcher's back first. A Harmony postfix on
`PlayerStats.Update` is always in time.
