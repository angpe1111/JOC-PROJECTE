# hazlo.sh [nombres... | --grupos]: compila directo (sin MSBuild) y genera en salida/
cd "$(dirname "$0")"; SDK="C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Data/DotNetSdk"; mkdir -p bin/rapido
if [ ! -f bin/rapido/musica.dll ] || [ -n "$(find . -maxdepth 1 -name '*.cs' -newer bin/rapido/musica.dll)" ]; then
  [ -f bin/rapido/refs.rsp ] || python -c "import glob,sys; print('\n'.join('/r:\"%s\"'%f.replace(chr(92),'/') for f in glob.glob(sys.argv[1]+'/packs/Microsoft.NETCore.App.Ref/*/ref/net10.0/*.dll')))" "$SDK" > bin/rapido/refs.rsp
  export DOTNET_EnableWriteXorExecute=0
  "$SDK/dotnet.exe" exec "$SDK/sdk/10.0.303/Roslyn/bincore/csc.dll" -nologo -noconfig -nostdlib+ -target:exe -optimize+ -langversion:latest -out:bin/rapido/musica.dll @bin/rapido/refs.rsp *.cs || exit 1
  echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"},"configProperties":{"System.GC.Server":false,"System.Globalization.Invariant":true}}}' > bin/rapido/musica.runtimeconfig.json
fi
export DOTNET_EnableWriteXorExecute=0 DOTNET_TieredCompilation=0 DOTNET_gcConcurrent=0
"$SDK/dotnet.exe" bin/rapido/musica.dll salida "$@"
