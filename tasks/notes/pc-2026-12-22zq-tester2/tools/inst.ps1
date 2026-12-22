"PS " + $PSVersionTable.PSVersion
$env:FOREST_DIR = "C:\ForestCopies\2"
irm https://raw.githubusercontent.com/1deter/forest-speedrun-tool/e50b0dbf67dff6001caecde918fe82a432cceb72/site/ForestSite/wwwroot/install.ps1 | iex
