# Input: local Afterhours sizing dummies named Female_Adult_07.fbx and Male_Adult_07.fbx
# in Work. Keep the measurements and generated files there, outside Git.
param([Parameter(Mandatory)][string]$Work,
    [string]$Editor='C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Data')
$ErrorActionPreference='Stop'
$Work=(Resolve-Path $Work).Path
$source=Get-Content -Raw (Join-Path $PSScriptRoot '../../../Assets/Amherst/Props32Dress.cs')
$cut=$source.Substring($source.IndexOf('sealed class People32Cut'))
$cut=$cut.Substring(0,$cut.IndexOf('}', $cut.IndexOf('public IEnumerable<int> Pattern()'))+1)
$template=@'
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
class Preview{
CUT
        static void Main(string[] args){
            foreach(string name in args){
                var lines=File.ReadAllLines(("FDTWNE".Contains(name)?"F":"M")+".txt");
                int j=0;
                float[] Read()=>lines[j++].Split(' ').Select(float.Parse).ToArray();
                Vector3 Vec(float[] f)=>new Vector3(f[0],f[1],f[2]);
                var c=new People32Cut{rightKnee=12,feet=new[]{13,14},head=15,eye=16,hip=0,chest=1,neck=2,leftLeg=3,rightLeg=4,knee=5,shoulders=new[]{6,9},elbows=new[]{7,10},hands=new[]{8,11},
                  joint=Enumerable.Range(0,17).Select(i=>Vec(Read())).ToArray(),fabric=name=="W"?11:"FMBDRCSTKJGVNLAE".IndexOf(name)};
                int count=int.Parse(lines[j++]);
                c.p=new Vector3[count];c.n=new Vector3[count];c.weights=new BoneWeight[count];c.atlas=new Vector2[count];
                for(int i=0;i<count;i++){
                    var f=Read();c.p[i]=Vec(f);c.n[i]=new Vector3(f[3],f[4],f[5]);
                    c.weights[i]=new BoneWeight{boneIndex0=(int)f[6],weight0=1};c.atlas[i]=Vector2.one*.75f;
                }
                c.triangles=lines.Skip(j).SelectMany(x=>x.Split(' ').Select(int.Parse)).ToArray();
                for(int l=0;l<2;l++){
                    c.far=l==1;
                    if(l==0)foreach(var step in c.Prepare()){}
                    foreach(var step in c.Pattern()){}
                    if(c.faces.Count==0||c.faces.Count>15000||c.faces.Any(i=>i<0||i>=c.points.Count)||
                        c.points.Count!=c.skin.Count||c.points.Count!=c.uv.Count||
                        c.skin.Any(w=>Math.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1)>.00001f)||
                        c.points.Any(p=>!float.IsFinite(p.sqrMagnitude)))throw new Exception(name+" invalid pattern");
                    Console.WriteLine($"{name} LOD{l}: {c.faces.Count/3} tris");
                    using var output=new StreamWriter(name+l+".mesh");
                    for(int i=0;i<c.points.Count;i++){
                        var p=c.points[i];var t=c.uv[i];var w=c.skin[i];
                        output.WriteLine($"v {p.x} {-p.z} {p.y} {t.x} {t.y} {w.boneIndex0} {w.weight0} {w.boneIndex1} {w.weight1} {w.boneIndex2} {w.weight2}");
                    }
                    for(int i=0;i<c.faces.Count;i+=3)output.WriteLine($"f {c.faces[i]} {c.faces[i+1]} {c.faces[i+2]}");
                    c.points.Clear();c.faces.Clear();c.uv.Clear();c.skin.Clear();
                }
            }
        }
}
'@
Set-Content -Path "$Work/test.cs" -Value ($template.Replace('CUT',$cut)) -Encoding UTF8
$sdk="$Editor/DotNetSdk"
$refs=Get-ChildItem "$sdk/shared/Microsoft.NETCore.App/10.0.11/*.dll" | Where-Object {
    $_.Name -match '^(System\.(?!IO.Compression.Native)|netstandard|mscorlib)'
} | ForEach-Object {'-r:"'+$_.FullName+'"'}
Set-Content "$Work/refs.rsp" $refs -Encoding UTF8
Copy-Item "$Editor/Managed/UnityEngine/UnityEngine.CoreModule.dll" $Work
Set-Content "$Work/test.runtimeconfig.json" '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.11"}}}'
Push-Location $Work
try{
    & "$sdk/dotnet.exe" "$sdk/sdk/10.0.303/Roslyn/bincore/csc.dll" -nologo '@refs.rsp' -optimize+ '-r:UnityEngine.CoreModule.dll' '-out:test.dll' test.cs
    if($LASTEXITCODE){throw 'Could not compile garment preview'}
    & "$sdk/dotnet.exe" test.dll F M B D R C S T K J G V W N L E
    if($LASTEXITCODE){throw 'Sizing preview failed'}
}finally{Pop-Location}
