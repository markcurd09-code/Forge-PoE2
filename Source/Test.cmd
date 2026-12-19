@echo off
cd /d "%~dp0"
set "fw=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "md=%WINDIR%\System32\WinMetadata"
"%fw%\csc.exe" /nologo /define:VERIFY /r:"%fw%\System.Runtime.dll" /r:"%fw%\System.Runtime.InteropServices.WindowsRuntime.dll" /r:System.Web.Extensions.dll  /r:"%md%\Windows.Media.winmd" /r:"%md%\Windows.Foundation.winmd" /r:"%md%\Windows.Graphics.winmd" /r:"%md%\Windows.Storage.winmd" /r:"%md%\Windows.Globalization.winmd" /out:Verify.exe Forge.cs Feedback.cs Interface.cs Rationale.cs Inventory.cs Gems.cs /resource:Data\gemcuts.tsv,gemcuts.tsv Scenario.cs AutoInputs.cs NodeFormulas.cs ScenarioTests.cs EquipmentEffects.cs Mechanics.cs /resource:Data\mechanics.tsv,mechanics.tsv Abilities.cs Supports.cs GemRules.cs /resource:Data\gemrules.tsv,gemrules.tsv /resource:Data\supports.tsv,supports.tsv /resource:Data\abilities.tsv,abilities.tsv Guide.cs Scan.cs Stats.cs Catalogue.cs Combo.cs Plan.cs Forecast.cs AttributePlan.cs Priorities.cs Advice.cs PlanTests.cs /resource:Data\passives.tsv,passives.tsv Tree.cs Graph.cs Effects.cs /resource:Data\nodes.tsv,nodes.tsv /resource:Data\modifiers.tsv,modifiers.tsv /optimize+
if errorlevel 1 exit /b 1




