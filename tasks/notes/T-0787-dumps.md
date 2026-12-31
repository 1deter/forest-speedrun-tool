## crash-222314 (30 December, 22:24)
- Crashed: 2026-12-30 22:24:06 UTC
- access violation, read of 0x50 at mono.dll+0x158ccc in the function at 0x158c94
- The instruction: `mov rax, qword ptr [rax + rdx*8 + 0x30]`
- Registers: rax=0 rcx=10e rdx=4 rbx=154c2a150 rsp=efce80 rbp=4000 rsi=e1f rdi=e r8=7fffaf0cacd0 r9=0 r10=0 r11=246 r12=4000 r13=2000 r14=0 r15=7675230
- The walk (72 frames, end):
  - mono.dll+0x158ccc in the function at 0x158c94
  - mono.dll+0x15b49e in the function at 0x15b3b0, its texts: GC Warning: Finalization cycle involving %lx
  - mono.dll+0x156788 in the function at 0x1566ec, its texts: Back height not available: Rebuild collector with -DMAKE_BACK_GRAPH
  - mono.dll+0x157059 in the function at 0x156f0c, its texts: GC_try_to_collect_inner: finishing collection in progress | Initiating full world-stop collection %lu after %ld allocd bytes | Complete collection took %lu msecs
  - mono.dll+0x1571d4 in the function at 0x157164, its texts: GC Warning: Out of Memory!  Trying to continue ... | GC Warning: Out of Memory!  Returning NIL! | Memory available again ...
  - mono.dll+0x15739b in the function at 0x1572e4
  - mono.dll+0x155ce5 in the function at 0x155bd8
  - mono.dll+0x155da2 in the function at 0x155d44
  - mono.dll+0x155fbb in the function at 0x155f4c
  - mono.dll+0x7a3cc in the function at 0x7a308 = mono_array_new_specific
  - (jit) 5aa1bab
  - (jit) 5aca71b
  - (jit) faa2bd95
  - (jit) faa2549e
  - (jit) faa24dee
  - (jit) faa1cf9d
  - (jit) faa1cd7d
  - (jit) 5abf1db
  - mono.dll+0x125cdf in the function at 0x125738, its texts: Ignoring invocation of an instance method on a NULL instance. | info->vtable | ..\mono\mini\mini.c | * Assertion at %s:%d, condition `%s' not met
  - mono.dll+0x78499 in the function at 0x78428 = mono_runtime_invoke, its texts: Invoking method '%s' when running in no-exec mode.
  - TheForest.exe+0x634404 scripting_method_invoke
  - TheForest.exe+0x62f58a ScriptingInvocation::Invoke
  - TheForest.exe+0x6305fe ScriptingInvocation::InvokeChecked
  - TheForest.exe+0x837a42 MonoBehaviour::CallMethodInactive
  - TheForest.exe+0x838375 MonoBehaviour::CallAwake
  - TheForest.exe+0x83b468 MonoBehaviour::AddToManager
  - TheForest.exe+0x838ba2 MonoBehaviour::AwakeFromLoad
  - TheForest.exe+0x63e5ce AwakeFromLoadQueue::AwakeFromLoad
  - TheForest.exe+0x2a960c AwakeAndActivateClonedObjects
  - TheForest.exe+0x2aab9d InstantiateObject
  - TheForest.exe+0x80b7ea Object_CUSTOM_INTERNAL_CALL_Internal_InstantiateSingle
  - (jit) 1218a3268
  - (jit) 1218a3199
  - (jit) 1218a30c9
  - (jit) 1218a2fca
  - (jit) 113608bf3
  - (jit) 113608837
  - (jit) 1136085b2
  - (jit) 1136083dc
  - (jit) 113607d34
  - (jit) 11360779b
  - (jit) 5abf1db
  - mono.dll+0x125cdf in the function at 0x125738
  - mono.dll+0x78499 in the function at 0x78428 = mono_runtime_invoke
  - TheForest.exe+0x634404 scripting_method_invoke
  - TheForest.exe+0x62f58a ScriptingInvocation::Invoke
  - TheForest.exe+0x6305fe ScriptingInvocation::InvokeChecked
  - TheForest.exe+0x837a42 MonoBehaviour::CallMethodInactive
  - TheForest.exe+0x838375 MonoBehaviour::CallAwake
  - TheForest.exe+0x83b468 MonoBehaviour::AddToManager
  - TheForest.exe+0x838ba2 MonoBehaviour::AwakeFromLoad
  - TheForest.exe+0x63e5ce AwakeFromLoadQueue::AwakeFromLoad
  - TheForest.exe+0x19f8db GameObject::ActivateAwakeRecursively
  - TheForest.exe+0x19fb36 GameObject::Activate
  - (jit) f6792deb
  - (jit) cac287b7
  - (jit) c73b0659
  - (jit) c73b0771
  - mono.dll+0x125cdf in the function at 0x125738
  - mono.dll+0x78499 in the function at 0x78428 = mono_runtime_invoke
- mono.dll's texts on the stack: none
- Other threads: 97 without mono.dll or JIT code; 29 with it:
  - 1 thread(s): ntdll.dll+0x166474 in the function at 0x166460 = ZwWaitForSingleObject < KERNELBASE.dll+0x1427f in the function at 0x141d0 = WaitForSingleObjectEx < mono.dll+0xffd6 in the function at 0xffb0 < mono.dll+0x382fe in the function at 0x3829c < mono.dll+0xa388f in the function at 0xa3774 < mono.dll+0x158955 in the function at 0x15892c < kernel32.dll+0x2dda7 in the function at 0x2dd90 = BaseThreadInitThunk < ntdll.dll+0xc9c6c in the function at 0xc9c40 = RtlUserThreadStart
  - 1 thread(s): ntdll.dll+0x16a064 in the function at 0x16a050 = ZwWaitForAlertByThreadId < ntdll.dll+0x1a61d in the function at 0x1a070 < ntdll.dll+0x1bd1f in the function at 0x1bb30 < ntdll.dll+0x1cf92 in the function at 0x1cea0 = RtlEnterCriticalSection < mono.dll+0x15ca4b in the function at 0x15c9f8 < (jit) 5aa2735 < (jit) 6ff722a < (jit) 5abf1db < mono.dll+0x125cdf in the function at 0x125738
  - 16 thread(s): ntdll.dll+0x166474 in the function at 0x166460 = ZwWaitForSingleObject < KERNELBASE.dll+0x1427f in the function at 0x141d0 = WaitForSingleObjectEx < mono.dll+0x9fca7 in the function at 0x9fa58 < mono.dll+0xa388f in the function at 0xa3774 < mono.dll+0x158955 in the function at 0x15892c < kernel32.dll+0x2dda7 in the function at 0x2dd90 = BaseThreadInitThunk < ntdll.dll+0xc9c6c in the function at 0xc9c40 = RtlUserThreadStart
  - 1 thread(s): ntdll.dll+0x166a74 in the function at 0x166a60 = ZwDelayExecution < ntdll.dll+0xd31a4 in the function at 0xd3170 = RtlDelayExecution < KERNELBASE.dll+0x8ccc1 in the function at 0x8cc30 = SleepEx < mono.dll+0xa4cba in the function at 0xa4c64 < (jit) f6768545 < (jit) f6768425 < (jit) f6767e96 < (jit) 5abf1db < mono.dll+0x125cdf in the function at 0x125738
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa451e in the function at 0xa44d4 < (jit) f67e38c0 < (jit) f67e5195 < (jit) f67e5048 < (jit) f67e40cd < (jit) 5abf1db
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa451e in the function at 0xa44d4 < (jit) f67e38c0 < (jit) f67e3613 < (jit) dd18a0be < (jit) dd189db0 < (jit) 5abf1db
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0x7130c in the function at 0x71234 < (jit) 6ff8f9b < (jit) 6ff8df9 < (jit) f67939e7 < (jit) f67936e7 < (jit) 5abf1db
  - 6 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa451e in the function at 0xa44d4 < (jit) f67e38c0 < (jit) f67e3613 < (jit) fa9fa2a9 < (jit) fa9f9032 < (jit) fa9f8e6c
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa4486 in the function at 0xa43ec < (jit) fa9fc371 < (jit) fa9fbc64 < (jit) fa9fb84d < (jit) 5abf1db < mono.dll+0x125cdf in the function at 0x125738
- The last lines of LogOutput.log:
  > [Info   :ForestOverlay] Bridge #30: wait 1.5 -> done in 1.51 s
  > [Info   :ForestOverlay] Bridge #32: type UIButton 9999 max=60 -> ok, 4 line(s)
  > [Info   :ForestOverlay] Bridge #34: call #273432 GameObject.SendMessage OnClick -> ok, 1 line(s)
  > [Info   :ForestOverlay] Bridge #35: wait 1.5 -> done in 1.51 s
  > [Info   :ForestOverlay] Perf (30 s): 59.8 fps, worst 191 ms, 2 over 50 ms, GC x2 (GC frames 57 ms avg, 84 max) | overlay tick 0.18 ms avg, 33.36 max | GL 0.00 ms/frame, 0.0 passes (0.0 skipped), 0 verts/frame | heap +667
  > [Info   :ForestOverlay] System: AMD Ryzen 7 7800X3D 8-Core Processor  (16 threads), 63 GB | NVIDIA GeForce RTX 4080 SUPER (16045 MB, Direct3D11, multithreaded) | 1920x1080 windowed, vsync 0, fps cap 60 | quality 'Ultra L
  > [Info   :ForestOverlay] Frame (30 s, 1792 frames): 16.63 ms/frame = waiting 7.38 (GPU / render thread / present) + start to Update 8.43 (0.47 without a physics step, 8.54 with, 99% of frames) + Update to LateUpdate 0.08 
  > [Info   :ForestOverlay]   cameras: BG Cam 0.25 +0.10 after, Camera 0.15 +0.01 after, CameraGhostTint 0.12 +0.03 after
  > [Info   :ForestOverlay] Bridge #37: status -> ok, 4 line(s)
  > [Info   :ForestOverlay] Bridge #39: type TitleScreen -> ok, 2 line(s)
  > [Info   :ForestOverlay] Bridge #41: call #274354 TitleScreen.OnLoad -> ok, 1 line(s)
  > [Info   :ForestOverlay] Bridge #42: wait 1 -> done in 1.01 s
  > [Info   :ForestOverlay] Bridge #43: call #274354 TitleScreen.OnSlotSelection 1 -> ok, 1 line(s)
  > [Info   :ForestOverlay] Load timing: game timer 'Cleanup': 0 ms
  > [Info   :ForestOverlay] Load timing: game timer 'failsafe': 0 ms
  > [Info   :ForestOverlay] Load timing: game timer 'LoadAsync Start': 2 ms
  > [Info   :ForestOverlay] Player acquired via camRoot:Loading
  > [Info   :ForestOverlay] Bridge #44: call static:TheForest.Utils.SaveSlotUtils GetLocalSlotPath -> ok, 1 line(s)
  > [Info   :ForestOverlay] Load timing: game timer 'Query state': 0 ms
  > [Info   :ForestOverlay] Load timing: hitch 1803 ms
  > [Info   :ForestOverlay] Load timing: game timer 'Resume': 1.99 s
  > [Info   :ForestOverlay] Bridge #46: get static:ForestOverlay.Core.PracticePack Loaded -> ok, 1 line(s)
  > [Info   :ForestOverlay] Load timing: scene 'TitleScene' unloaded
  > [Info   :ForestOverlay] Load timing: game timer 'LoadSave Awake': 0 ms
  > [Info   :ForestOverlay] Threads: removed 1 older FocusLostAudio copy and its worker thread (1 this session).
  - Lines with `(off the main thread)` or `Stall:`: 1
    > [Info   :ForestOverlay] Stall: watching the main thread (a line when it stops for 10 s)

## crash1 (22 December, 23:59)
- Crashed: 2026-12-22 23:59:50 UTC
- access violation raised on purpose by code (no address with it): an assertion or a fatal error, see the texts at KERNELBASE.dll+0xc56ca in the function at 0xc5640 = RaiseException
- The instruction: `nop dword ptr [rax + rax]`
- Registers: rax=7ffd902c8069 rcx=2000028 rdx=7ffd903d762c rbx=0 rsp=6fe770 rbp=0 rsi=0 rdi=c0000005 r8=0 r9=0 r10=0 r11=0 r12=14b418540 r13=34 r14=12a57d508 r15=3
- The walk (30 frames, end):
  - KERNELBASE.dll+0xc56ca in the function at 0xc5640 = RaiseException
  - mono.dll+0x1158 in the function at 0x10c8, its texts: %s%s%s
  - mono.dll+0x117c in the function at 0x1164
  - mono.dll+0x37445 in the function at 0x373d0, its texts: GC_base (obj) == (char*)obj - offset | ..\mono\metadata\gc.c | * Assertion at %s:%d, condition `%s' not met
  - mono.dll+0x7a2e5 in the function at 0x7a288 = mono_object_new_alloc_specific
  - mono.dll+0x7b73e in the function at 0x7b64c = mono_object_new_specific, its texts: ActivationServices | System.Runtime.Remoting.Activation | CreateProxyForType | ..\mono\metadata\object.c
  - (jit) 53287f5
  - (jit) 7f4bb3ad
  - (jit) 10eb8dd8c
  - (jit) 3ff7212
  - (jit) 3ff6eef
  - (jit) 3ff64c5
  - (jit) 3ff6027
  - (jit) 3fee8c5
  - (jit) 3fe31bf
  - (jit) 533f1db
  - mono.dll+0x125cdf in the function at 0x125738, its texts: Ignoring invocation of an instance method on a NULL instance. | info->vtable | ..\mono\mini\mini.c | * Assertion at %s:%d, condition `%s' not met
  - mono.dll+0x78499 in the function at 0x78428 = mono_runtime_invoke, its texts: Invoking method '%s' when running in no-exec mode.
  - TheForest.exe+0x634404 scripting_method_invoke
  - TheForest.exe+0x62f58a ScriptingInvocation::Invoke
  - TheForest.exe+0x838117 MonoBehaviour::CallMethodIfAvailable
  - TheForest.exe+0x83afc5 MonoBehaviour::CallUpdateMethod
  - TheForest.exe+0x2a8f2f ??$CommonUpdate@VBehaviourManager@@@BaseBehaviourManager@@IEAAXXZ
  - TheForest.exe+0x4c690b PlayerLoop
  - TheForest.exe+0x5b62b ScreenManagerWin::OnWindowRegainedFocus
  - TheForest.exe+0x5b81a TitleBarTimerUpdateCallback
  - TheForest.exe+0x6f4dd PlayerWinMain
  - TheForest.exe+0xa168bc wcsncmp
  - kernel32.dll+0x2dda7 in the function at 0x2dd90 = BaseThreadInitThunk
  - ntdll.dll+0xc9c6c in the function at 0xc9c40 = RtlUserThreadStart
- mono.dll's texts on the stack: "* Assertion at %s:%d, condition `%s' not met\n" | '..\\mono\\metadata\\gc.c' | 'GC_base (obj) == (char*)obj - offset'
- Other threads: 101 without mono.dll or JIT code; 30 with it:
  - 1 thread(s): ntdll.dll+0x166474 in the function at 0x166460 = ZwWaitForSingleObject < KERNELBASE.dll+0x1427f in the function at 0x141d0 = WaitForSingleObjectEx < mono.dll+0xffd6 in the function at 0xffb0 < mono.dll+0x382fe in the function at 0x3829c < mono.dll+0xa388f in the function at 0xa3774 < mono.dll+0x158955 in the function at 0x15892c < kernel32.dll+0x2dda7 in the function at 0x2dd90 = BaseThreadInitThunk < ntdll.dll+0xc9c6c in the function at 0xc9c40 = RtlUserThreadStart
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0x7130c in the function at 0x71234 < (jit) 68792cb < (jit) 6879129 < (jit) 6877f7f < (jit) 533f1db < mono.dll+0x125cdf in the function at 0x125738
  - 16 thread(s): ntdll.dll+0x166474 in the function at 0x166460 = ZwWaitForSingleObject < KERNELBASE.dll+0x1427f in the function at 0x141d0 = WaitForSingleObjectEx < mono.dll+0x9fca7 in the function at 0x9fa58 < mono.dll+0xa388f in the function at 0xa3774 < mono.dll+0x158955 in the function at 0x15892c < kernel32.dll+0x2dda7 in the function at 0x2dd90 = BaseThreadInitThunk < ntdll.dll+0xc9c6c in the function at 0xc9c40 = RtlUserThreadStart
  - 1 thread(s): ntdll.dll+0x166a74 in the function at 0x166a60 = ZwDelayExecution < ntdll.dll+0xd31a4 in the function at 0xd3170 = RtlDelayExecution < KERNELBASE.dll+0x8ccc1 in the function at 0x8cc30 = SleepEx < mono.dll+0xa4cba in the function at 0xa4c64 < (jit) 7f16eb65 < (jit) 7f16ea65 < (jit) 7f16e526 < (jit) 533f1db < mono.dll+0x125cdf in the function at 0x125738
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa451e in the function at 0xa44d4 < (jit) 3f52e00 < (jit) 3f529f5 < (jit) 3f52798 < (jit) 3f51e9d < (jit) 533f1db
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa451e in the function at 0xa44d4 < (jit) 3f52e00 < (jit) 3f52863 < (jit) 3fce2fe < (jit) 3fce110 < (jit) 533f1db
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0x7130c in the function at 0x71234 < (jit) 68792cb < (jit) 6879129 < (jit) 7f195977 < (jit) 7f1956f7 < (jit) 533f1db
  - 6 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa451e in the function at 0xa44d4 < (jit) 3f52e00 < (jit) 3f52863 < (jit) fdb389a9 < (jit) fdb37732 < (jit) fdb3756c
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa4486 in the function at 0xa43ec < (jit) fdb3a931 < (jit) fdb3a4c4 < (jit) fdb3a0ad < (jit) 533f1db < mono.dll+0x125cdf in the function at 0x125738
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa451e in the function at 0xa44d4 < (jit) 3f52e00 < (jit) 3f52863 < (jit) 10eb75f3f < (jit) 533f1db < mono.dll+0x125cdf in the function at 0x125738
- The last lines of LogOutput.log:
  > [Info   :ForestOverlay] Load timing: game timer 'Resume': 2.46 s
  > [Info   :ForestOverlay] Bridge #9: get static:TheForest.Utils.LocalPlayer ScriptSetup.pmControl.ActiveStateName -> error: ScriptSetup is null
  > [Info   :ForestOverlay] Load timing: scene 'TitleScene' unloaded
  > [Info   :ForestOverlay] Load timing: game timer 'LoadSave Awake': 0 ms
  > [Info   :ForestOverlay] Threads: removed 1 older FocusLostAudio copy and its worker thread (1 this session).
  > [Info   :ForestOverlay] Pathfinding: AstarPath #755438 awake.
  > [Info   :ForestOverlay] Load timing: scene 'ForestMain_v08' loaded
  > [Info   :ForestOverlay] Deaths: god mode on (Cheats.GodMode).
  > [Info   :ForestOverlay] Load timing: hitch 1348 ms
  > [Info   :ForestOverlay] Bridge #11: get static:TheForest.Utils.LocalPlayer ScriptSetup.pmControl.ActiveStateName -> error: ScriptSetup is null
  > [Info   :ForestOverlay] Performance: terrain grass camera off (_TerrainEtc_/AFSGrassDisplacementCamera drew into a texture nothing reads; the grass reads the one of 'AFSGrassDisplacementCameraTest').
  > [Info   :ForestOverlay] Performance: skipped the endgame-animation asset clean-up at load (1 this session).
  > [Info   :ForestOverlay] Player acquired via tag:Player
  > [Info   :ForestOverlay] FirstPersonCharacter bound. LockView:True(1 arg) UnLockView:True Locked:True MovementLocked:True fall:True
  > [Info   :ForestOverlay] SimpleMouseRotator x2 resetOriginalRotation:True camera:True angles:True fixCameraRotation:True
  > [Info   :ForestOverlay] PlayerInventory bound. items:True count:True db:True amountOf:True
  > [Info   :ForestOverlay] InventoryItem fields. _itemId:True _amount:True
  > [Info   :ForestOverlay] Load timing: hitch 810 ms
  > [Info   :ForestOverlay] Performance: particle camera off, the main camera draws its layers (mask bits 2); mask -134218019 -> -134218017; sun shadows Sun=Soft, Moon=Soft -> Sun=Soft, Moon=Soft.
  > [Info   :ForestOverlay] Load timing: hitch 486 ms
  > [Info   :ForestOverlay] Load timing: hitch 373 ms
  > [Info   :ForestOverlay] Bridge #13: get static:TheForest.Utils.LocalPlayer ScriptSetup.pmControl.ActiveStateName -> ok, 1 line(s)
  > [Info   :ForestOverlay] Load timing: hitch 455 ms
  > [Info   :ForestOverlay] Load timing: scene 'MainSceneGreebles' loaded (additive)
  > [Info   :ForestOverlay] Load timing: scene 'MainSceneWorldStorySpots' loaded (additive)
  - Lines with `(off the main thread)` or `Stall:`: 1
    > [Info   :ForestOverlay] Stall: watching the main thread (a line when it stops for 10 s)

## 2026-12-19_131458
- Crashed: 2026-12-19 13:15:19 UTC
- access violation, read of 0x120ffc at TheForest.exe+0xa0ce64 memmove
- The instruction: `mov r9, qword ptr [rdx + rcx - 0x18]`
- Registers: rax=32 rcx=fe18ed70 rdx=ffffffff01f922a4 rbx=19def0 rsp=68d1f9f8 rbp=fc rsi=1a3240 rdi=fffffffffffe3304 r8=fffffffffff834a4 r9=0 r10=1a00000000000 r11=fe20bc4c r12=1 r13=14 r14=1ba093 r15=fe051060
- The walk (13 frames, end):
  - TheForest.exe+0xa0ce64 memmove
  - TheForest.exe+0x643c5c ReadFileCache
  - TheForest.exe+0x844c4d SerializedFile::ReadHeader
  - TheForest.exe+0x844f0e SerializedFile::InitializeRead
  - TheForest.exe+0x63ffbc PersistentManager::GetStreamNameSpaceInternal
  - TheForest.exe+0x6402c0 PersistentManager::GetSerializedFileInternalIfObjectAvailable
  - TheForest.exe+0x642290 PersistentManager::LoadObjectsThreaded
  - TheForest.exe+0x623e30 LoadOperation::Perform
  - TheForest.exe+0x6242c1 PreloadManager::Run
  - TheForest.exe+0x6245d9 PreloadManager::Run
  - TheForest.exe+0x6e19ec Thread::RunThreadWrapper
  - kernel32.dll+0x2dda7 in the function at 0x2dd90 = BaseThreadInitThunk
  - ntdll.dll+0xc9c6c in the function at 0xc9c40 = RtlUserThreadStart
- mono.dll's texts on the stack: none
- Other threads: 86 without mono.dll or JIT code; 21 with it:
  - 1 thread(s): ntdll.dll+0x166474 in the function at 0x166460 = ZwWaitForSingleObject < KERNELBASE.dll+0x1427f in the function at 0x141d0 = WaitForSingleObjectEx < mono.dll+0xffd6 in the function at 0xffb0 < mono.dll+0x382fe in the function at 0x3829c < mono.dll+0xa388f in the function at 0xa3774 < mono.dll+0x158955 in the function at 0x15892c < kernel32.dll+0x2dda7 in the function at 0x2dd90 = BaseThreadInitThunk < ntdll.dll+0xc9c6c in the function at 0xc9c40 = RtlUserThreadStart
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0x7130c in the function at 0x71234 < (jit) 6b84c9b < (jit) 6b84af9 < (jit) 6b83caf < (jit) 570f1db < mono.dll+0x125cdf in the function at 0x125738
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0x7130c in the function at 0x71234 < (jit) 6b84c9b < (jit) 6b84af9 < (jit) 693d3207 < (jit) 693d3017 < (jit) 570f1db
  - 16 thread(s): ntdll.dll+0x166474 in the function at 0x166460 = ZwWaitForSingleObject < KERNELBASE.dll+0x1427f in the function at 0x141d0 = WaitForSingleObjectEx < mono.dll+0x9fca7 in the function at 0x9fa58 < mono.dll+0xa388f in the function at 0xa3774 < mono.dll+0x158955 in the function at 0x15892c < kernel32.dll+0x2dda7 in the function at 0x2dd90 = BaseThreadInitThunk < ntdll.dll+0xc9c6c in the function at 0xc9c40 = RtlUserThreadStart
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < (jit) a0f4a793504d444d
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa451e in the function at 0xa44d4 < (jit) 69424840 < (jit) 694245e3 < (jit) f6999f2e < (jit) f6999c40 < (jit) 570f1db
- No kept log beside the dump (start the game once with the tool: it copies the session's log there).

## 2026-12-19_141118
- Crashed: 2026-12-19 14:11:46 UTC
- access violation raised on purpose by code (no address with it): an assertion or a fatal error, see the texts at KERNELBASE.dll+0xc56ca in the function at 0xc5640 = RaiseException
- The instruction: `nop dword ptr [rax + rax]`
- Registers: rax=dce6f244 rcx=724c3f0 rdx=7ff6befdf258 rbx=0 rsp=cfef30 rbp=0 rsi=0 rdi=c0000005 r8=dce1c88c r9=872 r10=10cf21aa0 r11=cfe260 r12=15a8b70d8 r13=15a894ed0 r14=cff860 r15=15a8b70d8
- The walk (27 frames, end):
  - KERNELBASE.dll+0xc56ca in the function at 0xc5640 = RaiseException
  - mono.dll+0x1158 in the function at 0x10c8, its texts: %s%s%s
  - mono.dll+0x117c in the function at 0x1164
  - mono.dll+0x37445 in the function at 0x373d0, its texts: GC_base (obj) == (char*)obj - offset | ..\mono\metadata\gc.c | * Assertion at %s:%d, condition `%s' not met
  - mono.dll+0x7a2e5 in the function at 0x7a288 = mono_object_new_alloc_specific
  - mono.dll+0x7b73e in the function at 0x7b64c = mono_object_new_specific, its texts: ActivationServices | System.Runtime.Remoting.Activation | CreateProxyForType | ..\mono\metadata\object.c
  - TheForest.exe+0x634351 scripting_object_new
  - TheForest.exe+0x7e10da AssetBundle_CUSTOM_LoadAssetAsync_Internal
  - (jit) f4c83371
  - (jit) f4c831ad
  - (jit) f4c82e91
  - (jit) f4c82349
  - (jit) 590f1db
  - mono.dll+0x125cdf in the function at 0x125738, its texts: Ignoring invocation of an instance method on a NULL instance. | info->vtable | ..\mono\mini\mini.c | * Assertion at %s:%d, condition `%s' not met
  - mono.dll+0x78499 in the function at 0x78428 = mono_runtime_invoke, its texts: Invoking method '%s' when running in no-exec mode.
  - TheForest.exe+0x634404 scripting_method_invoke
  - TheForest.exe+0x62f58a ScriptingInvocation::Invoke
  - TheForest.exe+0x838117 MonoBehaviour::CallMethodIfAvailable
  - TheForest.exe+0x83afc5 MonoBehaviour::CallUpdateMethod
  - TheForest.exe+0x2a8f2f ??$CommonUpdate@VBehaviourManager@@@BaseBehaviourManager@@IEAAXXZ
  - TheForest.exe+0x4c690b PlayerLoop
  - TheForest.exe+0x5b62b ScreenManagerWin::OnWindowRegainedFocus
  - TheForest.exe+0x5b81a TitleBarTimerUpdateCallback
  - TheForest.exe+0x6f4dd PlayerWinMain
  - TheForest.exe+0xa168bc wcsncmp
  - kernel32.dll+0x2dda7 in the function at 0x2dd90 = BaseThreadInitThunk
  - ntdll.dll+0xc9c6c in the function at 0xc9c40 = RtlUserThreadStart
- mono.dll's texts on the stack: "* Assertion at %s:%d, condition `%s' not met\n" | '..\\mono\\metadata\\gc.c' | 'GC_base (obj) == (char*)obj - offset'
- Other threads: 89 without mono.dll or JIT code; 30 with it:
  - 1 thread(s): ntdll.dll+0x166474 in the function at 0x166460 = ZwWaitForSingleObject < KERNELBASE.dll+0x1427f in the function at 0x141d0 = WaitForSingleObjectEx < mono.dll+0xffd6 in the function at 0xffb0 < mono.dll+0x382fe in the function at 0x3829c < mono.dll+0xa388f in the function at 0xa3774 < mono.dll+0x158955 in the function at 0x15892c < kernel32.dll+0x2dda7 in the function at 0x2dd90 = BaseThreadInitThunk < ntdll.dll+0xc9c6c in the function at 0xc9c40 = RtlUserThreadStart
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0x7130c in the function at 0x71234 < (jit) 6e28f9b < (jit) 6e28ae9 < (jit) 6e27c9f < (jit) 590f1db < mono.dll+0x125cdf in the function at 0x125738
  - 1 thread(s): ntdll.dll+0x166474 in the function at 0x166460 = ZwWaitForSingleObject < KERNELBASE.dll+0x1427f in the function at 0x141d0 = WaitForSingleObjectEx < mono.dll+0x9fbfb in the function at 0x9fa58 < mono.dll+0xa388f in the function at 0xa3774 < mono.dll+0x158955 in the function at 0x15892c < kernel32.dll+0x2dda7 in the function at 0x2dd90 = BaseThreadInitThunk < ntdll.dll+0xc9c6c in the function at 0xc9c40 = RtlUserThreadStart
  - 1 thread(s): ntdll.dll+0x166a74 in the function at 0x166a60 = ZwDelayExecution < ntdll.dll+0xd31a4 in the function at 0xd3170 = RtlDelayExecution < KERNELBASE.dll+0x8ccc1 in the function at 0x8cc30 = SleepEx < mono.dll+0xa4cba in the function at 0xa4c64 < (jit) dce28bb5 < (jit) dce28a95 < (jit) dce28506 < (jit) 590f1db < mono.dll+0x125cdf in the function at 0x125738
  - 15 thread(s): ntdll.dll+0x166474 in the function at 0x166460 = ZwWaitForSingleObject < KERNELBASE.dll+0x1427f in the function at 0x141d0 = WaitForSingleObjectEx < mono.dll+0x9fca7 in the function at 0x9fa58 < mono.dll+0xa388f in the function at 0xa3774 < mono.dll+0x158955 in the function at 0x15892c < kernel32.dll+0x2dda7 in the function at 0x2dd90 = BaseThreadInitThunk < ntdll.dll+0xc9c6c in the function at 0xc9c40 = RtlUserThreadStart
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa451e in the function at 0xa44d4 < (jit) dceadfe0 < (jit) dceaf935 < (jit) dceaf818 < (jit) dceae7ed < (jit) 590f1db
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa451e in the function at 0xa44d4 < (jit) dceadfe0 < (jit) dceadd23 < (jit) f4c2707e < (jit) f4c26d70 < (jit) 590f1db
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0x7130c in the function at 0x71234 < (jit) 6e28f9b < (jit) 6e28ae9 < (jit) dce5b267 < (jit) dce5b057 < (jit) 590f1db
  - 6 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa451e in the function at 0xa44d4 < (jit) dceadfe0 < (jit) dceadd23 < (jit) f7aeca09 < (jit) f7aeaf72 < (jit) f7aead9c
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa4486 in the function at 0xa43ec < (jit) f7aef011 < (jit) f7aeeca4 < (jit) f7aee52d < (jit) 590f1db < mono.dll+0x125cdf in the function at 0x125738
  - 1 thread(s): ntdll.dll+0x166f44 in the function at 0x166f30 = ZwWaitForMultipleObjects < KERNELBASE.dll+0x1ab53 in the function at 0x1aa30 = WaitForMultipleObjectsEx < mono.dll+0xa42ba in the function at 0xa4258 < mono.dll+0xa451e in the function at 0xa44d4 < (jit) dceadfe0 < (jit) dceadd23 < (jit) 11ab5dc5f < (jit) 590f1db < mono.dll+0x125cdf in the function at 0x125738
- The last lines of ForestOverlay-LogOutput.log:
  > [Info   :ParitySampler] ParitySampler: base-class probe - derived types without own .cctor: True; reflection read of a derived static (value 0): base .cctor ran before=False after=False (vtable bit False -> False); typed
  > [Message:   BepInEx] Chainloader startup complete
  > [Info   :   Console] Rewired: Searching for compatible XInput library...
  > [Info   :   Console] Rewired: Found Xinput1_4.dll.
  > [Warning:ForestOverlay] Unity: [Error] [Steamworks.NET] SteamAPI_Init() failed. Refer to Valve's documentation or the comment above this line for more information.
  > [Warning:ForestOverlay] Mods: other code is running beside the game - this session is flagged (ParitySampler).
  > [Info   :ForestOverlay] Player acquired via camRoot:FakeCave
  > [Info   :ForestOverlay] WorldEvents: caves, clothing, passengers, starts.
  > [Warning:ForestOverlay] FirstPersonCharacter not found yet - will keep retrying.
  > [Info   :ForestOverlay] TickOffSystem bound. type:True animal:True item:True ticked:True tickGo:True
  > [Info   :ForestOverlay] PassengerManifest bound: yes, Owns yes.
  > [Info   :ForestOverlay] Item catalogue: 231 items
  > [Info   :ForestOverlay] TitleLine: beside the game's build number, drawn by the game's menu (title visit 1)
  > [Info   :   Console] Rewired: [WARNING] The Action "Mouse ScrollWheel" does not exist. You can create Actions in the editor.
  > [Info   :ForestOverlay] Player acquired via camRoot:Loading
  > [Info   :ForestOverlay] Threads: removed 1 older FocusLostAudio copy and its worker thread (1 this session).
  > [Info   :ForestOverlay] Performance: terrain grass camera off (_TerrainEtc_/AFSGrassDisplacementCamera drew into a texture nothing reads; the grass reads the one of 'AFSGrassDisplacementCameraTest').
  > [Info   :ForestOverlay] Performance: skipped the endgame-animation asset clean-up at load (1 this session).
  > [Warning:ForestOverlay] Unity: [Error] GlobalDataSaver this._intData.Count missmatch (858/0)
  > [Info   :ForestOverlay] Player acquired via tag:Player
  > [Info   :ForestOverlay] FirstPersonCharacter bound. LockView:True(1 arg) UnLockView:True Locked:True MovementLocked:True fall:True
  > [Info   :ForestOverlay] SimpleMouseRotator x2 resetOriginalRotation:True camera:True angles:True fixCameraRotation:True
  > [Info   :ForestOverlay] PlayerInventory bound. items:True count:True db:True
  > [Info   :ForestOverlay] InventoryItem fields. _itemId:True _amount:True
  > [Info   :ForestOverlay] Performance: particle camera off, the main camera draws its layers (mask bits 2); mask -134218019 -> -134218017; sun shadows Sun=Soft, Moon=Soft -> Sun=Soft, Moon=Soft.
  - Lines with `(off the main thread)` or `Stall:`: 1
    > [Info   :ForestOverlay] Stall: watching the main thread (a line when it stops for 10 s)
- The last lines of ForestOverlay-unity.log:
  > 
  > 2026-12-19 14:09:59 --- session LogOutput-2026-12-19_14-09-59.log v0.24.480
  > 2026-12-19 14:10:02 Unity: [Error] [Steamworks.NET] SteamAPI_Init() failed. Refer to Valve's documentation or the comment above this line for more information.
  > 2026-12-19 14:10:18 Unity: [Error] GlobalDataSaver this._intData.Count missmatch (858/0)
  > 2026-12-19 14:10:25 Unity: [Error] Adding timmy photo failsafe
  > 2026-12-19 14:10:41 Unity: [Error] Failed to unload "event:/player/actions/crane_wheel" "ERR_STUDIO_NOT_LOADED" Instances[1]
  > 2026-12-19 14:10:41 Unity: [Error] Failed to unload "event:/player/actions/zipline_loop" "ERR_STUDIO_NOT_LOADED" Instances[1]
  > 2026-12-19 14:10:41 Unity: [Error] Failed to unload "event:/player/actions/glider_windrush" "ERR_STUDIO_NOT_LOADED" Instances[1]
  > 
  > 2026-12-19 14:11:25 --- session LogOutput-2026-12-19_14-11-25.log v0.24.480
  > 2026-12-19 14:11:28 Unity: [Error] [Steamworks.NET] SteamAPI_Init() failed. Refer to Valve's documentation or the comment above this line for more information.
  > 2026-12-19 14:11:44 Unity: [Error] GlobalDataSaver this._intData.Count missmatch (858/0)
  - Lines with `(off the main thread)` or `Stall:`: 0

