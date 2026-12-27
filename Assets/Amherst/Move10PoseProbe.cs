#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Amherst.WorldData;

// -moveProbe -movePose: the four airborne moves filmed from the side and three
// quarters for both travelers, with every main joint measured each frame.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        static readonly string[] move10Joints={"Bip01 L Thigh","Bip01 R Thigh","Bip01 L Calf","Bip01 R Calf",
            "Bip01 L UpperArm","Bip01 R UpperArm","Bip01 L Forearm","Bip01 R Forearm","Bip01 Spine1"};
        IEnumerator Move10PoseFilms(Vector2 lane,Vector2 way){
            yield return Move10FindSpots();
            int found=move10Spots.FindIndex(s=>s.kind==M10.Vault&&s.rise<=1.15f&&s.rise>.7f&&s.source!=Solid8Source.Car);
            var vault=move10Spots[found];
            var last=new Quaternion[move10Joints.Length];
            // The flattest stretch near the line for the leap: a landing a metre lower is a hard one.
            yield return Move10Visit(lane);      // the ground here has to be loaded to be measured
            var level=lane;var side=new Vector2(-way.y,way.x);float flattest=99;
            for(int across=-8;across<=8;across++)for(float d=0;d<34;d+=1){
                var p=lane+way*d+side*(across*2);
                if(town.Blocked(p,.3f)||Move10Run(p,way,18)<17)continue;
                float first=data.Height(p),off=0;
                for(int k=1;k<=17;k++)off=Mathf.Max(off,Mathf.Abs(data.Height(p+way*k)-first));
                if(off<flattest){flattest=off;level=p;}
            }
            Debug.Log(Move10F($"AMHERST move10 leap ground varies {flattest:F2} m over 17 m at ({level.x:F1},{level.y:F1})"));
            var still=new int[move10Joints.Length];
            for(int person=0;person<2;person++){
                ChooseTraveler(person);
                foreach(int view in new[]{0,2})foreach(var what in new[]{"jump","leap","vault","fall"}){
                    if(what=="vault"){yield return Move10Visit(move10Areas[vault.area]);}else yield return Move10Visit(lane);
                    FolkClear();
                    var dir=what=="vault"?vault.dir:way;
                    Move10Put(what=="vault"?vault.start:what=="leap"?level:lane,Heading(dir));
                    if(what=="leap"){m10InDir=way;m10InRun=true;yield return Move10Frames(34);}else yield return Move10Frames(15);
                    var rig=activePerson;
                    var bones=new Transform[move10Joints.Length];
                    for(int j=0;j<bones.Length;j++){bones[j]=rig.named[move10Joints[j]];last[j]=bones[j].localRotation;still[j]=0;}
                    float fastest=0,handover=0;int longest=0,air=0,tpose=0;string slow="",quick="";bool limp=false;
                    int frames=what=="fall"?46:what=="leap"?44:32;
                    Action<int> measure=n=>{
                        bool flying=m10State==M10.Air||m10State==M10.Vault;
                        if(flying)air++;
                        for(int j=0;j<bones.Length;j++){
                            float turned=Quaternion.Angle(last[j],bones[j].localRotation),speed=turned/Time.captureDeltaTime;
                            last[j]=bones[j].localRotation;
                            if(air==0)continue;          // from the take-off on; the sprint before it is not ours
                            if(Move10Limp){if(!limp){handover=Mathf.Max(handover,turned);if(speed>fastest){fastest=speed;quick=move10Joints[j]+" handover";}}continue;}
                            if(!limp&&speed>fastest){fastest=speed;quick=move10Joints[j]+" frame "+n+" "+m10State;}
                            still[j]=flying&&speed<15?still[j]+1:0;
                            if(still[j]>longest){longest=still[j];slow=move10Joints[j]+" frame "+n+" "+m10State;}
                        }
                        if(n>=2&&Move10Limp)limp=true;
                        if(flying&&Move10Arm(rig.left)&&Move10Arm(rig.right))tpose++;
                    };
                    string name="pose-"+what+"-"+(person==0?"m":"f");
                    yield return Move10Film(name,view,dir,frames/16f,n=>{
                        measure(n);
                        if(what=="jump"&&n==3)m10InJump=true;
                        if(what=="leap"){m10InDir=way;m10InRun=true;if(n==3)m10InJump=true;}
                        if(what=="vault"){if(n==2){m10InDir=vault.dir;m10InJump=true;}else if(n>2)m10InDir=default;}
                        if(what=="fall"&&n==2){m10State=M10.Air;m10Time=0;m10Vy=0;m10Y+=9;m10Peak=m10Y;m10ViewY=m10Y;}
                    });
                    if(view==0){
                        float held=longest*Time.captureDeltaTime;
                        Move10Line(air>5&&held<=.15f&&fastest<=1200&&tpose==0,
                            Move10F($"{name}: airborne frames {air}, longest still joint {held:F2} s ({slow}), fastest {fastest:F0} deg/s ({quick}), T-pose frames {tpose}, ragdoll handover {handover:F0} deg in its first frame"));
                    }
                    if(what=="fall")yield return Move10Frames(220);
                    ReleaseCamera();
                }
            }
            ChooseTraveler(0);
        }
        // Straight out to the side.
        bool Move10Arm(BodySide side){
            var upper=side.lower.position-side.upper.position;
            var lower=side.wrist.position-side.lower.position;
            return Vector3.Angle(upper,walker.right*side.sign)<25&&Vector3.Angle(upper,lower)<25;
        }
    }
}
#endif
