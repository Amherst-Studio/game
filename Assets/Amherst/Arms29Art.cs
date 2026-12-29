using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial void Arms29ArtStart(){}
        partial void Arms29ArtDispose()=>Wheels32Clear();

        // Store30 places its rack once at entry, while the camera is still across the room.
        partial void Arms29ArtPut(Street20Props into,int row,Matrix4x4 at,float work,bool far)=>
            Wheels32Put(into,row,at,work,far?2:0);

        void Wheels32Put(Street20Props into,int row,Matrix4x4 at,float work,int level,float kick81=0){
            bool far=level==2;
            if(Valley.Headless)return;
            if(row==1){if(knife20Mesh)into.Put(knife20Mesh,knife20Brass,at,knife20Steel,cast:!far);return;}
            if(row==7){into.Put(guns27Mesh,guns27Steel,at,guns27Grip,cast:!far);return;}
            if(row<=0||row>=Arms29.Count)return;
            if(row==Arms29.SpecialTown84){RifleTown84(into,at,work);return;}
            var levels=Wheels32Load(Arms29.Rows[row].art);
            if(levels==null)return;
            float open=Mathf.Clamp01((Mathf.Min(work,1-work)-.1f)*10);
            foreach(var p in levels[level]){
                float motion81=open;
                if(row==Arms29.Carbine81){
                    if(p.part=="Trigger")motion81=kick81;
                    if(p.part=="Bolt")motion81=Mathf.Max(open,kick81);
                }
                var pose=motion81>0&&p.part!="Body"?at*Arms29Moved(row,p.part,motion81)*p.local:at*p.local;
                into.Put(p.mesh,wheels32Found,pose,cast:level!=2&&p.mesh.bounds.size.sqrMagnitude>=.0225f);
            }
        }

        static Matrix4x4 Arms29Moved(int row,string part,float work){
            Vector3 hinge=row switch{
                8=>new Vector3(0,.044f,.068f),
                9=>new Vector3(0,.005f,.190f),
                10=>new Vector3(0,.074f,.120f),
                Arms29.Carbine81=>new Vector3(0,.038f,.051f),
                _=>Vector3.zero
            };
            Matrix4x4 About(Quaternion turn)=>Matrix4x4.Translate(hinge)*Matrix4x4.Rotate(turn)*Matrix4x4.Translate(-hinge);
            switch(part){
                case "Trigger" when row==Arms29.Carbine81:return About(Quaternion.Euler(16*work,0,0));
                case "Barrels":return About(Quaternion.Euler(35*work,0,0));
                case "Cylinder":return Matrix4x4.Translate(Vector3.left*(.042f*work))*About(Quaternion.Euler(0,0,80*work));
                case "Magazine":return Matrix4x4.Translate(new Vector3(0,-.2f*work,0));
                case "Bolt":
                    return row==10?Matrix4x4.Translate(new Vector3(0,0,-.08f*Mathf.Clamp01(work*2-1)))*About(Quaternion.Euler(0,0,60*Mathf.Clamp01(work*2)))
                        :Matrix4x4.Translate(new Vector3(0,0,-.045f*work));
                default:return Matrix4x4.identity;
            }
        }
    }
}

#if AMHERST_TESTS
namespace Amherst
{
    public sealed partial class Homecoming
    {
        partial void Wheels32HandViews(string name,ref System.Collections.IEnumerator views){
            for(int row=2;row<Arms29.Count;row++)
                if(Arms29.Rows[row].art==name)views=Wheels32Display(row,name);
        }
        System.Collections.IEnumerator Wheels32Display(int row,string name){
            Arms29Give(row,Arms29.Rows[row].most);
            if(arms29Held!=row)Arms29Draw(row);
            yield return Guns27Wait(.8f);
            Wheels32Check(arms29Held==row&&activePerson!=null&&arms29Pose!=Matrix4x4.identity,name+" drawn");
            Vector3 grip=arms29Pose.GetColumn(3);
            HoldCamera(grip+arms29Pose.rotation*Vector3.right,grip,65);
            yield return Guns27Wait(.25f);
            yield return Wheels32Picture(name+"-hand");
            ReleaseCamera();
            onFootView=true;
            yield return Guns27Wait(.6f);
            yield return Wheels32Picture(name+"-eyes");
            onFootView=false;
            Arms29Draw(0);
        }
    }
}
#endif
