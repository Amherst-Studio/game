using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        struct Deform124Box {
            internal Vector3 size,center;
            internal Deform124Box(BoxCollider box){size=box.size;center=box.center;}
            internal bool Matches(BoxCollider box)=>size==box.size&&center==box.center;
            internal void Apply(BoxCollider box){box.size=size;box.center=center;}
            internal void Lower(float top){
                float drop=Mathf.Min(size.y*.65f,top*.82f);
                size.y-=drop;center.y-=drop*.5f;
            }
            internal float Crush(Deform124Solver.Result result){
                // Each measurement is a peak. Leave room for the unbent corners.
                float left=Mathf.Min(size.x*.07f,result.left*.48f);
                float right=Mathf.Min(size.x*.07f,result.right*.48f);
                float front=Mathf.Min(size.z*.16f,result.front*.63f);
                float rear=Mathf.Min(size.z*.16f,result.rear*.63f);
                center+=new Vector3(left-right,0,rear-front)*.5f;
                size-=new Vector3(left+right,0,front+rear);
                return front;
            }
        }
        long deform124ShellKey;
        int deform124ShellType;
        BoxCollider deform124Shell;
        Deform124Box deform124BaseBox,deform124BaseCabin,deform124FittedBox;
        Vector3 deform124BaseNose;
        float deform124NoseWidth;
        bool deform124Bent;
        readonly Deform124Box[] deform124LooseBase=new Deform124Box[Crash8Slots],deform124LooseFit=new Deform124Box[Crash8Slots];

        // Street13 remembers the previous shell for later. Store its undamaged dimensions.
        bool Deform124Fitted(BoxCollider box){
            if(!deform124Bent||box!=deform124Shell)return false;
            if(street13BoxKept&&deform124ShellKey==Wreck31Active&&deform124ShellType==DrivenShape56)return true;
            if(deform124FittedBox.Matches(box))deform124BaseBox.Apply(box);
            deform124ShellKey=0;deform124Bent=false;
            return false;
        }
        void Deform124Stock(BoxCollider shell){
            // A loan may share the same physical shell without selecting another model.
            if(deform124Bent&&shell==deform124Shell&&deform124FittedBox.Matches(shell)){
                deform124BaseBox.Apply(shell);
                crash8NoseShape.center=deform124BaseNose;
                crash8NoseShape.height=deform124NoseWidth;
            }
            deform124Bent=false;
            deform124Shell=shell;deform124ShellKey=Wreck31Active;deform124ShellType=Missions13Kind;
            deform124BaseBox=new Deform124Box(shell);
            deform124BaseCabin=new Deform124Box(crash8CabinBox);
            deform124BaseNose=crash8NoseShape.center;deform124NoseWidth=crash8NoseShape.height;
            if(wreck31.TryGetValue(deform124ShellKey,out var r)&&r.deform124!=null)
                Deform124Refit(deform124ShellKey,r.deform124.result);
        }
        void Deform124Refit(long key,Deform124Solver.Result value){
            if(key==0)return;
            if(key==deform124ShellKey&&key==Wreck31Active&&deform124Shell&&crash8CabinBox&&crash8NoseShape){
                var shell=deform124BaseBox;var cabin=deform124BaseCabin;
                float nose=shell.Crush(value);
                cabin.Lower(value.top);
                shell.Apply(deform124Shell);cabin.Apply(crash8CabinBox);
                crash8NoseShape.center=deform124BaseNose+new Vector3(shell.center.x-deform124BaseBox.center.x,0,-nose);
                crash8NoseShape.height=deform124NoseWidth-(deform124BaseBox.size.x-shell.size.x);
                deform124FittedBox=shell;deform124Bent=value.peak>0;
            }
            for(int i=0;i<crash8Cars.Length;i++){
                var s=crash8Cars[i];
                if(s==null||!s.active||!s.box||Wreck31LooseKey(s)!=key)continue;
                // Spawn resets the pooled box. Repeated hits always start from that measurement.
                if(!deform124LooseFit[i].Matches(s.box))deform124LooseBase[i]=new Deform124Box(s.box);
                var box=deform124LooseBase[i];
                box.Crush(value);box.Lower(value.top);box.Apply(s.box);
                deform124LooseFit[i]=box;
            }
        }
    }
}
