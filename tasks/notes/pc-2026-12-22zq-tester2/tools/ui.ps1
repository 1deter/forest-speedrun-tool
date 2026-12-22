# ui.ps1 list | click <name|id|#n> [win] | type <name|id|#n> <text> -- ModAPI's own windows by UI Automation, no mouse
param($do,$what,$text,$proc='ModAPI')
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
$AE=[Windows.Automation.AutomationElement]
$p=@(Get-Process $proc -ErrorAction SilentlyContinue | Where-Object { $_.Path -like 'C:\ForestCopies\*' })
if(!$p){"no process";exit 1}
$wins=$AE::RootElement.FindAll('Children',(New-Object Windows.Automation.PropertyCondition($AE::ProcessIdProperty,$p[0].Id)))
$i=0
foreach($w in $wins){ "WINDOW '$($w.Current.Name)' $($w.Current.BoundingRectangle)"
 foreach($e in $w.FindAll('Descendants',[Windows.Automation.Condition]::TrueCondition)){
  $c=$e.Current; $n=$c.Name -replace '\s+',' '; if($n.Length -gt 110){$n=$n.Substring(0,110)}
  if($do -eq 'list'){ if($n -or $c.AutomationId){"#$i $($c.ControlType.ProgrammaticName -replace 'ControlType.','') id=$($c.AutomationId) '$n' en=$($c.IsEnabled) $($c.BoundingRectangle)"} }
  elseif(!$c.IsOffscreen -and ("#$i" -eq $what -or $n -eq $what -or $c.AutomationId -eq $what)){
   $o=$null
   if($do -eq 'type'){ if($e.TryGetCurrentPattern([Windows.Automation.ValuePattern]::Pattern,[ref]$o)){$o.SetValue($text);"typed #$i";exit} }
   else { foreach($pt in 'InvokePattern','TogglePattern','SelectionItemPattern','ExpandCollapsePattern'){ $t=[type]"Windows.Automation.$pt"
     if($e.TryGetCurrentPattern($t::Pattern,[ref]$o)){ switch($pt){'InvokePattern'{$o.Invoke()}'TogglePattern'{$o.Toggle()}'SelectionItemPattern'{$o.Select()}'ExpandCollapsePattern'{$o.Expand()}}; "$pt #$i '$n'"; exit } } } }
  $i++ } }
if($do -ne 'list'){"not found: $what"}
