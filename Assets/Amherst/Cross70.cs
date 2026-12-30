using UnityEngine;
using UnityEngine.UIElements;
using ArcAngle70=UnityEngine.UIElements.Angle;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        float crossMove70,crossLow70;
        int crossVerdict70;

        // Read the pose so a low stance also works with a different character.
        void CrossMove70(float dt){
            if(!Guns27Out){crossLow70=crossMove70=0;crossMode70=0;return;}
            if(dt<=0)return;
            bool low=activePerson!=null&&activePerson.head&&
                activePerson.head.position.y-walker.position.y<1.32f*PlayerSize;
            crossLow70=Mathf.MoveTowards(crossLow70,low?1:0,dt*6);
            crossMove70=Mathf.MoveTowards(crossMove70,Mathf.Clamp01(guns27Speed/4),dt*4);
        }
        float CrossSpread70(){
            ref readonly var gun=ref Arms29.Rows[arms29Held];
            float baseAngle=guns27Aiming?gun.spread:gun.hip;
            // The extra kick falls away with the weapon, bloom settles more slowly.
            return (baseAngle+crossMove70*(guns27Aiming?1.1f:2))*(1-.25f*crossLow70)
                +arms29Bloom+arms29Kick*gun.kick*.1f;
        }
        void CrossRay70(Vector3 muzzle,out Vector3 from,out Vector3 dir,out float least){
            from=muzzle;dir=walker.forward;least=0;
            if(!guns27Aiming)return;
            from=lens.transform.position;dir=lens.transform.forward;
            least=Mathf.Max(0,Vector3.Dot(walker.position+Vector3.up*(1.4f*PlayerSize)-from,dir));
        }
        // The barrel can already be on the far side of a thin wall.
        Guns27Hit CrossBarrel70(Vector3 muzzle){
            var start=Breech70;
            var shoulder=walker.position+(Vector3.up*1.38f+walker.right*.12f)*PlayerSize;
            var reach=start-shoulder;
            var cover=Guns27Walls(shoulder,reach.normalized,0,reach.magnitude);
            if(cover.kind!=0)return cover;
            var line=muzzle-start;
            return Guns27Block(start,line.normalized,line.magnitude,true);
        }
        Guns27Hit CrossPath70(Vector3 muzzle,Vector3 from,Vector3 dir,float least,float range,
                              Guns27Hit obstruction,out bool blocked){
            blocked=true;
            if(obstruction.kind!=0)return obstruction;
            var hit=Guns27Trace(from,dir,least,range);
            if(guns27Aiming){
                // Check the muzzle even when the camera sees clear sky.
                var line=(hit.kind==0?from+dir*range:hit.point)-muzzle;
                var near=Guns27Block(muzzle,line.normalized,Mathf.Max(0,line.magnitude-.05f),true);
                if(near.kind!=0)return near;
            }
            blocked=false;
            return hit;
        }
        void CrossConfirm70(int verdict){
            if((verdict&1)==0)return;
            crossVerdict70=verdict;
            coop29SignUntil=Coop16Now+.18;
        }

        Guns27Hit crossHit70;
        bool crossBlocked70,crossTarget70;
        double crossNext70;
        int crossMode70;

        Vector2 CrossProject70(Vector3 point){
            var p=lens.WorldToViewportPoint(point);
            return new Vector2(Mathf.Clamp(p.x*W,8,W-8),Mathf.Clamp((1-p.y)*H,8,H-8));
        }
        void CrossSight70(bool scope){
            int verdict=Coop16Now<coop29SignUntil?crossVerdict70:0;
            if(scope&&verdict==0)return;
            ref readonly var gun=ref Arms29.Rows[arms29Held];
            var center=new Vector2(W*.5f,H*.5f);
            var stop=Vector2.zero;
            int mode=scope?0:gun.pellets>1?3:gun.kind==2?1:2;
            float radius=0;
            if(!scope){
                var muzzle=Guns27Muzzle;
                CrossRay70(muzzle,out var from,out var dir,out float least);
                int view=guns27Aiming?arms29Held:-arms29Held;
                // Limit the town and crowd queries. Projection still tracks the camera every frame.
                if(view!=crossMode70||Coop16Now>=crossNext70){
                    crossNext70=Coop16Now+1.0/30;crossMode70=view;
                    crossHit70=CrossPath70(muzzle,from,dir,least,gun.range,CrossBarrel70(muzzle),out crossBlocked70);
                    var hit=crossHit70;
                    crossTarget70=(hit.kind==Net124QuestHit||hit.kind==7||hit.kind==2||hit.kind==5||hit.kind==6||hit.kind==1&&
                        (Factions28Member(folks[hit.index])||!Guns27Spared(hit.index,folks[hit.index])))
                        &&(hit.point-muzzle).sqrMagnitude<=gun.range*gun.range;
                }
                if(!guns27Aiming)center=CrossProject70(crossTarget70?crossHit70.point:from+dir*gun.range);
                if(crossBlocked70)stop=CrossProject70(crossHit70.point);
                radius=H*.5f*Mathf.Tan(CrossSpread70()*Mathf.Deg2Rad)/Mathf.Tan(lens.fieldOfView*.5f*Mathf.Deg2Rad);
                radius=Mathf.Round(radius*scale)/scale;
            }
            i4Layer.Element<CrossInk70>(0,0,W,H).Set70(mode,radius,center,stop,crossTarget70,verdict);
        }

        sealed class CrossInk70:VisualElement
        {
            static readonly Color red70=new Color(1,.18f,.12f);
            Vector2 center70,stop70;
            float radius70;
            int mode70,verdict70;
            bool target70;
            public CrossInk70(){generateVisualContent+=Paint70;}
            internal void Set70(int mode,float radius,Vector2 center,Vector2 stop,bool target,int verdict){
                if(mode70==mode&&radius70==radius&&center70==center&&stop70==stop&&target70==target&&verdict70==verdict)return;
                mode70=mode;radius70=radius;center70=center;stop70=stop;target70=target;verdict70=verdict;
                MarkDirtyRepaint();
            }
            static void Strokes70(Painter2D p,Vector2 center,float start,float end,bool diagonal){
                var d=diagonal?new Vector2(.707107f,.707107f):Vector2.right;
                p.BeginPath();
                for(int i=0;i<4;i++){
                    p.MoveTo(center+d*start);p.LineTo(center+d*end);
                    d=new Vector2(-d.y,d.x);
                }
                p.Stroke();
            }
            void Paint70(MeshGenerationContext context){
                var p=context.painter2D;
                for(int pass=0;pass<2;pass++){
                    bool edge=pass==0;
                    p.lineWidth=edge?4:2;
                    p.strokeColor=edge?Ink:target70?red70:Color.white;
                    if(mode70==3){
                        for(int i=0;i<4;i++){
                            p.BeginPath();
                            p.Arc(center70,radius70,ArcAngle70.Degrees(i*90+9),ArcAngle70.Degrees(i*90+81));
                            p.Stroke();
                        }
                    }else if(mode70!=0){
                        bool small=mode70==1;
                        float gap=Mathf.Max(small?5:8,radius70);
                        Strokes70(p,center70,gap-(edge?1:0),gap+(small?5:9)+(edge?1:0),false);
                        if(small){
                            p.fillColor=p.strokeColor;
                            p.BeginPath();p.Arc(center70,edge?2.5f:1.5f,ArcAngle70.Degrees(0),ArcAngle70.Degrees(360));p.Fill();
                        }
                    }
                    if(stop70!=Vector2.zero){
                        p.strokeColor=edge?Ink:Color.white;
                        Strokes70(p,stop70,0,edge?6:5,true);
                    }
                    if(verdict70!=0){
                        p.strokeColor=edge?Ink:(verdict70&8)!=0?red70:Color.white;
                        Strokes70(p,center70,edge?5:6,((verdict70&2)!=0?19:13)+(edge?1:0),true);
                    }
                }
            }
        }
    }
}
