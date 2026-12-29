$ErrorActionPreference = 'Stop'
# Compile the production table and clock up to the first Unity-dependent method.
$source = Get-Content -Raw (Join-Path $PSScriptRoot '../Assets/Amherst/Police30.cs')
$rules = $source.Substring(0, $source.IndexOf('internal static float Range')).Replace('using UnityEngine;', '')
Add-Type -TypeDefinition ($rules + @'
        public static void Verify(){
            int[] seconds={0,25,40,60,90,130};
            if(AirRange!=180 || AirCar!=105 || AirSearch!=10 || Near!=25 || Day!=90 || Dark!=60)
                throw new System.Exception("Sight distances or air search changed");
            for(int stars=1;stars<=5;stars++){
                if(Draw(stars,false,false)!=(stars>=4)||Draw(stars,false,true)!=(stars>=2)||!Draw(stars,true,false))
                    throw new System.Exception("Officer draw at "+stars);
                for(int mode=0;mode<8;mode++){
                    bool foot=(mode&1)!=0,changed=(mode&2)!=0,initial=(mode&4)!=0;
                    var chase=new Chase();
                    chase.Begin();
                    if(initial)for(int i=0;i<120*8;i++){
                        if(chase.Step(.125f,stars,true,true,foot,false,false)!=Turn.Sighted||chase.Earned!=0)
                            throw new System.Exception("Lost in plain sight");
                    }
                    int ticks=seconds[stars]*(changed?4:8);
                    for(int i=1;i<=ticks;i++){
                        var result=chase.Step(.125f,stars,false,false,foot,changed,false);
                        if((result==Turn.Free)!=(i==ticks)||(result==Turn.Searching)!=(i==(foot?16:24)))
                            throw new System.Exception("Clock at "+stars+" stars, tick "+i);
                    }
                }
                System.Console.WriteLine("PASS {0} stars  {1}s  search radius {2}m",stars,seconds[stars],Area[stars]);
            }
            var again=new Chase{Earned=20,Searching=true};
            for(int i=0;i<4;i++)again.Step(.125f,3,true,false,true,false,false);
            if(!again.Seen||again.Earned!=10)throw new System.Exception("Reacquisition");
        }
    }
    public static class Chase86Test { public static void Run(){ Police30.Verify(); } }
}
'@)
[Amherst.Chase86Test]::Run()
