# bash dump.sh <ILScan.exe> <out dir>; needs FOREST_MANAGED_PATH
IL=$1; D=$2
r(){ "$IL" "$2" "$3" --max 5000 > $D/$1.txt 2>&1; echo "$1 $(tail -1 $D/$1.txt) $(wc -l <$D/$1.txt)"; }
r playerEnterCaveAction-type type playerEnterCaveAction
r playerEnterCaveAction-body body playerEnterCaveAction
r callers-refs refs playerEnterCaveAction
r activateCave-type type activateCave
r activateCave-Update body activateCave::Update
r playerAnimatorControl-exitClimbMode body playerAnimatorControl::exitClimbMode
for f in enteringACave useRootMotion lockGravity; do r writers-$f writes $f; done
r exitClimb-type type exitClimb; r exitClimb-body body exitClimb
r CaveTriggers-type type CaveTriggers; r CaveTriggers-body body CaveTriggers
r CaveDoor-OnTriggerExit body CaveDoor::OnTriggerExit
r FirstPersonCharacter-LockView body FirstPersonCharacter::LockView
r FirstPersonCharacter-UnLockView body FirstPersonCharacter::UnLockView
r CaveMapDrawer-type type CaveMapDrawer; r CaveMapDrawer-body body CaveMapDrawer
