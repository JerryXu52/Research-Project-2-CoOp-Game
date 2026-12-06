@echo off
cd /d "F:\unitysaved\Research-Project-2-CoOp-Game"
"F:\steam\steamapps\common\Blender\blender.exe" -b --factory-startup -P "Blender\make_kit.py" > "Blender\make_kit.log" 2>&1
echo exit %errorlevel% >> "Blender\make_kit.log"
