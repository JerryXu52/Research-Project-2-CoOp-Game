@echo off
cd /d "F:\unitysaved\Research-Project-2-CoOp-Game"
"F:\steam\steamapps\common\Blender\blender.exe" -b --factory-startup -P "Blender\make_props.py" > "Blender\make_props.log" 2>&1
echo exit %errorlevel% >> "Blender\make_props.log"
