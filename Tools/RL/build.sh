#!/bin/sh
# Builds the simulator with the .NET SDK that comes with Unity.
here="$(cd "$(dirname "$0")" && pwd)"
sdk="$(ls -d "/c/Program Files/Unity/Hub/Editor/"*/Editor/Data/DotNetSdk/dotnet.exe | tail -1)"
"$sdk" build "$here/Sim/rlsim.csproj" -c Release -o "$here/work/${1:-bin}" -v q -nologo
