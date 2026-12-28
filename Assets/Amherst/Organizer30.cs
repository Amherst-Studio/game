using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;
#if AMHERST_TESTS
using System.Collections;
#endif

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Opposite the six bays, clear of the drivers and their path to the grid.
        internal static readonly Vector2 Organizer30At=Circuit23.Paddock+WorldData.Direction(Circuit23.BayBearing)*4.4f;
        internal static readonly Color Organizer30Gold=new Color(1,.83f,.16f);
        internal bool Organizer30Open=>live23!=null&&live23.Organizer&&live23.Now==Live23.State.Card;

        void Organizer30Map(in Valley.MapView view,Vector2 arch){
            var p=view.Project(Organizer30At);
            bool circuit=view.Inside(arch,-6),desk=view.Inside(p,-6);
            bool together=circuit&&desk&&(p-arch).sqrMagnitude<140*140;
            if(circuit)I5aDot(arch,8,Live23.Blue,together?"Bay Road circuit / Marge":live23.MapTitle30());
            if(desk)I5aDot(p,together?5:7,Organizer30Gold,together?null:"Marge - race organizer");
        }

        void Organizer30Space(ref Vector2 at){
            if(live23==null||!live23.Built)return;
            Vector2 d=at-Organizer30At;
            if(d.sqrMagnitude<4)at=Organizer30At+(d.sqrMagnitude<.001f?Vector2.up:d.normalized)*2;
        }

        sealed partial class Live23
        {
            public bool Organizer;
            public int StagePick=-1;
            bool arrivedWalking;
            int mapPeriod=-1;
            string mapTitle;
            public string MapTitle30(){
                int period=Mathf.FloorToInt(Valley.Hour*30);
                if(period!=mapPeriod){mapPeriod=period;mapTitle="Circuit: "+Status();}
                return mapTitle;
            }
            Light deskLight;
            Material bulb;
            public bool Offer30=>Built&&Now==State.Idle&&act==0&&fade<=0&&Near30();
            bool Near30()=> (g.player-Organizer30At).sqrMagnitude<(g.walking?12.25f:36f)
                &&(g.walking||Mathf.Abs(g.speed)<2)&&!g.up14&&!g.inspecting&&!g.typing
                &&g.page==0&&!g.Move10Limp&&g.street13Outcome==0&&!g.Bike29Riding;

            bool Organizer30Allowed(){
                string reason=g.Busy21();
                if(reason==null)return true;
                g.Tell(reason,3);
                return false;
            }

            bool Organizer30Look(){
                if(!Offer30)return false;
                if(g.I1Phone(Cmd.Interact)&&Organizer30Allowed()){
                    Organizer=true;arrivedWalking=g.walking;
                    Choice=!g.walking&&Rally21.Is(g.Body21)?0:Rally21.Vetta-Rally21.Pippin+1;
                    Timed=false;StagePick=-1;SaidLeft=0;Now=State.Card;CardStamp++;
                    Entry();
                }
                return true;
            }

            void Organizer30Card(){
                if(!Near30()||arrivedWalking!=g.walking||!Organizer30Allowed()||g.I1Phone(Cmd.LeaveRace)){
                    Now=State.Idle;return;
                }
                if(g.I1Phone(Cmd.SignalRight)){
                    if(StagePick>=0)StagePick=-1;
                    else if(Timed){Timed=false;StagePick=0;}
                    else Timed=true;
                    CardStamp++;
                }
                if(g.I1Phone(Cmd.SignalLeft)){
                    if(StagePick>=0)StagePick=(StagePick+1)%Rally21.Stages.Length;
                    else {Choice=(Choice+1)%4;if(Choice==0&&g.walking)Choice=1;}
                    CardStamp++;
                }
                if(!g.I1Phone(Cmd.Interact))return;
                if(StagePick<0){Act(1);return;}
                var stage=Rally21.Stages[StagePick];
                g.previewPin=g.pin=g.data.Pin(stage.Point(stage.start),stage.name);
                g.Navigate(PinId);
                Now=State.Idle;
                if(g.target==PinId)g.Tell("Route to "+stage.name,4);
            }

            void Organizer30Desk(){
                var m=new Shape();
                m.Box(new Vector3(0,.78f,0),new Vector3(1.32f,.065f,.68f),Ink.Wood);
                for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
                    m.Box(new Vector3(.56f*i,.37f,.26f*j),new Vector3(.045f,.78f,.045f),Ink.Grey);
                m.Box(new Vector3(0,.59f,-.32f),new Vector3(1.28f,.31f,.045f),Ink.Blue);
                m.Box(new Vector3(.15f,.83f,0),new Vector3(.25f,.025f,.32f),Ink.White);
                m.Box(new Vector3(.26f,.85f,0),new Vector3(.015f,.015f,.18f),Ink.Red);
                var baseAt=new Vector3(-.46f,.84f,0);
                m.Box(baseAt,new Vector3(.22f,.055f,.22f),Ink.Black);
                m.Box(baseAt+Vector3.up*.29f,new Vector3(.035f,.58f,.035f),Ink.Black);
                m.Ball(baseAt+Vector3.up*.6f,new Vector3(.18f,.09f,.18f),Ink.Yellow);
                var desk=Stand("Race entries",Keep(m.Mesh("Entry table")),Organizer30At+
                    WorldData.Direction(Circuit23.ArchBearing)*1.08f,Circuit23.BayBearing);
                Organizer30Sign(desk.transform);
                var glass=new Shape();
                glass.Ball(Vector3.zero,new Vector3(.095f,.09f,.095f),Ink.White);
                var lamp=new GameObject("Desk lamp");
                lamp.transform.SetParent(desk.transform,false);
                lamp.transform.localPosition=baseAt+Vector3.up*.50f;
                lamp.AddComponent<MeshFilter>().sharedMesh=Keep(glass.Mesh("Desk bulb"));
                bulb=Glow(new Color(1,.84f,.55f),12);
                lamp.AddComponent<MeshRenderer>().sharedMaterial=bulb;
                deskLight=lamp.AddComponent<Light>();
                deskLight.type=LightType.Point;deskLight.range=6;
                deskLight.shadows=LightShadows.None;deskLight.color=new Color(1,.83f,.62f);
            }


            // The vest is cut from her own clothes: the triangles of the torso, a finger's breadth further out, on the same
            // bones. It bends as the coat does and stops at the shoulders and the arms.
            Material vestCloth;
            Texture2D vestStripes;
            void Organizer30Vest(Person p){
                var person=p.rig.person;
                if(!person||Valley.Headless)return;
                if(!vestCloth){
                    vestStripes=new Texture2D(1,100,TextureFormat.RGBA32,false){name="Vest",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                    for(int y=0;y<100;y++)vestStripes.SetPixel(0,y,y>=24&&y<34||y>=46&&y<56?new Color32(214,218,214,255):new Color32(238,190,26,255));
                    vestStripes.Apply(false,true);
                    vestCloth=Valley.NewMaterial("Lit");
                    if(vestCloth){vestCloth.SetTexture("_BaseMap",vestStripes);vestCloth.SetColor("_BaseColor",Color.white);vestCloth.SetFloat("_Smoothness",.25f);}
                }
                var lods=p.rig.body.GetComponentInChildren<LODGroup>(true);
                var levels=lods?lods.GetLODs():null;
                foreach(var coat in new[]{person.skin,person.mid}){
                    var vest=Organizer30Cut(coat);
                    if(!vest||levels==null)continue;
                    for(int i=0;i<levels.Length;i++)if(System.Array.IndexOf(levels[i].renderers,(Renderer)coat)>=0){
                        var all=new List<Renderer>(levels[i].renderers){vest};
                        levels[i].renderers=all.ToArray();
                    }
                }
                if(levels!=null)lods.SetLODs(levels);
            }
            SkinnedMeshRenderer Organizer30Cut(SkinnedMeshRenderer coat){
                var from=coat?coat.sharedMesh:null;
                if(!from||!from.isReadable)return null;
                var bones=coat.bones;var binds=from.bindposes;
                Vector3? Bone(string name){
                    for(int i=0;i<bones.Length&&i<binds.Length;i++)if(bones[i]&&bones[i].name==name)return (Vector3)binds[i].inverse.GetColumn(3);
                    return null;
                }
                if(!(Bone("pelvis") is Vector3 hips&&Bone("neck_01") is Vector3 neck&&Bone("upperarm_l") is Vector3 left&&Bone("upperarm_r") is Vector3 right))return null;
                var torso=new bool[bones.Length];
                for(int i=0;i<bones.Length;i++){
                    string n=bones[i]?bones[i].name:"";
                    torso[i]=n=="pelvis"||n.StartsWith("spine",System.StringComparison.Ordinal)||n.StartsWith("clavicle",System.StringComparison.Ordinal);
                }
                Vector3 up=neck-hips,across=(right-left).normalized;
                float tall=up.magnitude,wide=(right-left).magnitude*.5f;
                var points=from.vertices;var normals=from.normals;var weights=from.boneWeights;
                if(weights.Length!=points.Length||normals.Length!=points.Length)return null;
                // How far up the torso and how far to the side each point is; the hem and the arm holes are cut straight there.
                var at=new Vector2[points.Length];var fits=new bool[points.Length];
                for(int i=0;i<points.Length;i++){
                    var w=weights[i];
                    float own=(torso[w.boneIndex0]?w.weight0:0)+(torso[w.boneIndex1]?w.weight1:0)+(torso[w.boneIndex2]?w.weight2:0)+(torso[w.boneIndex3]?w.weight3:0);
                    at[i]=new Vector2(Vector3.Dot(points[i]-(hips+neck)*.5f,across)/wide,Vector3.Dot(points[i]-hips,up)/(tall*tall));
                    fits[i]=own>.35f;
                }
                var v=new List<Vector3>();var n3=new List<Vector3>();var uv=new List<Vector2>();var bw=new List<BoneWeight>();var tris=new List<int>();
                var cut=new List<(Vector3 p,Vector3 n,Vector2 at,BoneWeight w)>(8);var next=new List<(Vector3 p,Vector3 n,Vector2 at,BoneWeight w)>(8);
                void Clip(Vector2 way,float limit){
                    next.Clear();
                    for(int i=0;i<cut.Count;i++){
                        var a=cut[i];var b=cut[(i+1)%cut.Count];
                        float da=limit-Vector2.Dot(a.at,way),db=limit-Vector2.Dot(b.at,way);
                        if(da>=0)next.Add(a);
                        if(da>=0!=db>=0){
                            float k=da/(da-db);
                            next.Add((Vector3.Lerp(a.p,b.p,k),Vector3.Lerp(a.n,b.n,k),Vector2.Lerp(a.at,b.at,k),k<.5f?a.w:b.w));
                        }
                    }
                    (cut,next)=(next,cut);
                }
                for(int s=0;s<from.subMeshCount;s++){
                    var index=from.GetTriangles(s);
                    for(int k=0;k+2<index.Length;k+=3){
                        if(!fits[index[k]]||!fits[index[k+1]]||!fits[index[k+2]])continue;
                        cut.Clear();
                        for(int j=0;j<3;j++){int i=index[k+j];cut.Add((points[i],normals[i],at[i],weights[i]));}
                        Clip(Vector2.up,.95f);Clip(Vector2.down,-.1f);Clip(Vector2.right,.8f);Clip(Vector2.left,.8f);
                        for(int j=0;j<cut.Count;j++){
                            var c=cut[j];
                            v.Add(c.p+c.n.normalized*(tall*.022f));n3.Add(c.n);uv.Add(new Vector2(.5f,c.at.y));bw.Add(c.w);
                        }
                        for(int j=2;j<cut.Count;j++){tris.Add(v.Count-cut.Count);tris.Add(v.Count-cut.Count+j-1);tris.Add(v.Count-cut.Count+j);}
                    }
                }
                if(tris.Count==0)return null;
                var mesh=new Mesh{name="Marshal vest",indexFormat=v.Count>65000?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
                mesh.SetVertices(v);mesh.SetNormals(n3);mesh.SetUVs(0,uv);mesh.boneWeights=bw.ToArray();mesh.bindposes=binds;
                mesh.SetTriangles(tris,0);mesh.RecalculateTangents();mesh.RecalculateBounds();
                var go=new GameObject("High visibility vest"){layer=coat.gameObject.layer};
                go.transform.SetParent(coat.transform.parent,false);
                go.transform.SetLocalPositionAndRotation(coat.transform.localPosition,coat.transform.localRotation);
                go.transform.localScale=coat.transform.localScale;
                var vest=go.AddComponent<SkinnedMeshRenderer>();
                vest.sharedMesh=Keep(mesh);vest.bones=bones;vest.rootBone=coat.rootBone;vest.localBounds=coat.localBounds;
                vest.sharedMaterial=vestCloth;
                return vest;
            }

            // The sign in the game's own font, drawn once into a texture for the front of the desk.
            Material signFace;
            Texture2D signPaint;
            void Organizer30Sign(Transform desk){
                var font=Resources.Load<Font>("barlow800");
                if(Valley.Headless||!font)return;
                const string words="SIGN IN";
                const int wide=1024,tall=232,size=170;
                font.RequestCharactersInTexture(words,size,FontStyle.Normal);
                float length=0;
                foreach(char c in words)if(font.GetCharacterInfo(c,out var info,size))length+=info.advance;
                // The font's glyphs sit in a texture only the graphics card reads: copied back, then laid out letter by letter.
                var atlas=font.material.mainTexture;
                var target=RenderTexture.GetTemporary(atlas.width,atlas.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                var before=RenderTexture.active;
                Graphics.Blit(atlas,target);
                RenderTexture.active=target;
                var glyphs=new Texture2D(atlas.width,atlas.height,TextureFormat.RGBA32,false);
                glyphs.ReadPixels(new Rect(0,0,atlas.width,atlas.height),0,0);
                glyphs.Apply(false,false);
                RenderTexture.active=before;
                RenderTexture.ReleaseTemporary(target);
                var paint=new Color32[wide*tall];
                Color32 blue=new Color32(28,66,128,255),white=new Color32(230,230,220,255);
                for(int i=0;i<paint.Length;i++)paint[i]=blue;
                float x=(wide-length)*.5f,line=tall*.5f-size*.35f;
                foreach(char c in words){
                    if(!font.GetCharacterInfo(c,out var q,size))continue;
                    for(int py=q.minY;py<q.maxY;py++)for(int px=q.minX;px<q.maxX;px++){
                        int ax=(int)x+px,ay=(int)line+py;
                        if(ax<0||ax>=wide||ay<0||ay>=tall)continue;
                        float u=(px-q.minX+.5f)/(q.maxX-q.minX),v=(py-q.minY+.5f)/(q.maxY-q.minY);
                        var at=q.uvBottomLeft+(q.uvBottomRight-q.uvBottomLeft)*u+(q.uvTopLeft-q.uvBottomLeft)*v;
                        paint[ay*wide+ax]=Color32.Lerp(blue,white,glyphs.GetPixelBilinear(at.x,at.y).a);
                    }
                    x+=q.advance;
                }
                Object.Destroy(glyphs);
                signPaint=new Texture2D(wide,tall,TextureFormat.RGBA32,true){name="Sign in",anisoLevel=8,wrapMode=TextureWrapMode.Clamp};
                signPaint.SetPixels32(paint);
                signPaint.Apply(true,true);
                signFace=Valley.NewMaterial("Lit");
                if(!signFace)return;
                signFace.SetTexture("_BaseMap",signPaint);signFace.SetColor("_BaseColor",Color.white);signFace.SetFloat("_Smoothness",.12f);
                var mesh=new Mesh{name="Sign in"};
                mesh.vertices=new[]{new Vector3(-.6f,.454f,-.345f),new Vector3(-.6f,.726f,-.345f),new Vector3(.6f,.726f,-.345f),new Vector3(.6f,.454f,-.345f)};
                mesh.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};
                mesh.triangles=new[]{0,1,2,0,2,3};
                mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
                var face=new GameObject("Sign");face.transform.SetParent(desk,false);
                face.AddComponent<MeshFilter>().sharedMesh=Keep(mesh);
                face.AddComponent<MeshRenderer>().sharedMaterial=signFace;
            }

            void Organizer30Drop(){
                if(bulb)Object.Destroy(bulb);
                foreach(var o in new Object[]{vestCloth,vestStripes,signFace,signPaint})if(o)Object.Destroy(o);
                deskLight=null;bulb=null;vestCloth=null;vestStripes=null;signFace=null;signPaint=null;
            }

            void Organizer30Pose(float dt){
                float level=Mathf.Max(NightRig.Lamps,NightRig.Ramp(.65f,.9f,Valley.Dusk));
                deskLight.enabled=level>.01f;
                if(deskLight.enabled)deskLight.intensity=LampLight(2200)*level;
                var p=people[Marge30];
                if(p.body==null||(p.at-g.player).sqrMagnitude>10000)return;
                p.talked=g.Organizer30Open?1:0;
                float face=Offer30||g.Organizer30Open?WorldData.Heading(g.player-p.at):p.face;
                p.yaw=Mathf.MoveTowardsAngle(p.yaw*Mathf.Rad2Deg,face*Mathf.Rad2Deg,dt*160)*Mathf.Deg2Rad;
                Put(p,dt);
            }
        }

        sealed partial class Live23Hud
        {
            int hint30=-1;
            void Organizer30Hint(){
                int key=Actions.Revision*4+(Pad16.UsingPad?2:0)+(g.walking?1:0);
                if(subStamp==-2&&hint30==key)return;
                subStamp=-2;hint30=key;
                who.text="MARGE";
                string talk=Pad16.UsingPad?(g.walking?Actions.Label(Cmd.Talk,"D-pad right"):Actions.Label(Cmd.Horn,"L-stick click")):Actions.Label(Cmd.Interact,"E");
                said.text=talk+"   Talk to the race organizer";
            }
            string Organizer30Keys(){
                string option=e.StagePick>=0?"stage":"car",accept=e.StagePick>=0?"guide":"start";
                if(Pad16.UsingPad){
                    string mode=g.walking?Actions.Label(Cmd.Jump,"L-stick click"):Actions.Label(Cmd.IndicateRight,"D-pad right");
                    string use=g.walking?Actions.Label(Cmd.Talk,"D-pad right"):Actions.Label(Cmd.Horn,"L-stick click");
                    return Actions.Label(Cmd.IndicateLeft,"D-pad left")+" "+option+"   "+mode+" mode   "+use+" "+accept+
                        "   "+Actions.Label(g.walking?Cmd.Cancel:Cmd.View,"B")+" close";
                }
                return Actions.Label(Cmd.SignalLeft,",")+" "+option+"     "+Actions.Label(Cmd.SignalRight,".")+
                    " mode     "+Actions.Label(Cmd.Interact,"E")+" "+accept+"     "+Actions.Label(Cmd.LeaveRace,"9")+" close";
            }
        }

#if AMHERST_TESTS
        sealed partial class Live23
        {
            public bool Organizer30Visible=>people[Marge30]?.body!=null&&people[Marge30].root.gameObject.activeInHierarchy;
            public bool Organizer30Light=>deskLight&&deskLight.enabled&&deskLight.intensity>0;
        }

        IEnumerator Organizer30Probe(Live23 e){
            int failures=0;
            void Check(bool ok,string label){
                if(!ok)failures++;
                Debug.Log((ok?"PROBE PASS ":"PROBE FAIL ")+"organizer30 "+label+" at "+Valley.Hour.ToString("0.00")+" "+e.Now);
            }
            float deadline=Time.realtimeSinceStartup+90;
            while((Pad16.Host==null||town==null||town.Tile(player)==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            var pad=Pad16.Host;
            if(pad==null||town==null){Check(false,"setup");Application.Quit();yield break;}
            pad.Probe21();
            yield return new WaitForSeconds(3);
            Pad16Board();
            dayRate=0;
            Vector2 toward=WorldData.Direction(Circuit23.BayBearing);
            Vector2 across=WorldData.Direction(Circuit23.ArchBearing);
            IEnumerator Press(Cmd cmd,bool controller){
                if(controller){
                    bool stick=walking?cmd==Cmd.SignalRight:cmd==Cmd.Interact;
                    pad.Drive21(0,0,stick,false,stick?0:cmd==Cmd.SignalLeft?-1:1);
                }else castTaps.Add(Actions.Legacy(cmd));
                yield return null;
                castTaps.Clear();
                pad.Drive21(0,0,false,false,0);
                yield return null;yield return null;
            }
            IEnumerator Visit(float hour,bool foot){
                Valley.RequestHour(hour,true);
                SetPlace21(Organizer30At-toward*4.8f,Circuit23.BayBearing);
                if(foot)OnFoot23(Organizer30At-toward*2.6f,Circuit23.BayBearing);
                yield return new WaitForSeconds(2);
                Check(e.Built&&e.Organizer30Visible&&e.Offer30&&walking==foot&&Mathf.Abs(Valley.Hour-hour)<.2f,"ready "+(foot?"walking":"driving"));
            }
            IEnumerator StartRun(bool timed,bool controller){
                var previous=e.race;
                yield return Press(Cmd.Interact,controller);
                Check(e.Hud.CardOnScreen&&Organizer30Open,"card");
                if(timed)yield return Press(Cmd.SignalRight,controller);
                if(walking)yield return Press(Cmd.SignalLeft,controller);
                else for(int i=0;i<4&&e.Choice!=0;i++)yield return Press(Cmd.SignalLeft,controller);
                bool loan=walking;
                Check(e.Timed==timed&&(loan?e.Choice>0:e.Choice==0),"mode and car");
                yield return Press(Cmd.Interact,controller);
                float until=Time.realtimeSinceStartup+20;
                while(e.Now!=Live23.State.Run&&Time.realtimeSinceStartup<until&&e.Now!=Live23.State.Idle)yield return null;
                yield return new WaitForSeconds(.45f);
                Check(!walking&&e.Now==Live23.State.Run&&e.Clock>0&&!Rally21.Held&&
                    (loan?Lent21>=0:Lent21<0)&&(timed?e.race==null:e.race!=null&&e.race!=previous&&e.race.Time>0),
                    timed?"timed laps running":"new race running");
                if(loan){
                    int lit=0;
                    foreach(var c in e.cars)if(c.lamps.enabled)lit++;
                    Check(lampHeadOn&&e.Organizer30Light&&lit>=5,"night lights");
                }
                if(!timed){Shot23("organizer30-start");yield return null;yield return null;}
                yield return Press(Cmd.LeaveRace,false);
                Check(e.Now==Live23.State.Idle&&!Rally21.Held&&Lent21<0&&e.Ended=="Race left","leave");
            }

            yield return Visit(8,false);
            Check(Icons21==4&&Live23Mark,"markers");
            yield return Close23(e,pad,GroundPoint(Organizer30At-toward*3.1f+across*.55f,1.48f),
                GroundPoint(Organizer30At+across*.5f,1),43,"organizer30-day");
            street13Stars=1;street13Heat=1;street13Spawn=1e9f;street13Alert=30;
            yield return Press(Cmd.Interact,false);
            Check(e.Now==Live23.State.Idle&&street13Stars>0&&toast=="Lose the police first","wanted refusal");
            street13Stars=0;street13Heat=0;street13Alert=0;street13Searching=false;
            yield return Press(Cmd.Interact,false);
            yield return Press(Cmd.SignalRight,false);
            yield return Press(Cmd.SignalRight,false);
            yield return Press(Cmd.SignalLeft,false);
            Check(e.StagePick==1,"stage selector");
            yield return Press(Cmd.Interact,false);
            Check(e.Now==Live23.State.Idle&&target==PinId&&pin.name==Rally21.Stages[1].name&&route.Count>0,"stage guidance");
            yield return StartRun(true,true);

            Valley.RequestHour(9.25f,true);
            SetPlace21(e.StartSpot,WorldData.Heading(e.Way(e.L-34)));
            yield return new WaitForSeconds(1);
            Check(e.Hud.CardOnScreen&&!Organizer30Open,"scheduled grid entry");
            SetPlace21(Organizer30At-toward*4.8f,Circuit23.BayBearing);
            yield return null;yield return null;
            yield return Visit(10,false);
            Check(e.phase==Meet23.Phase.Race&&e.race!=null&&!e.race.Over&&e.race.Time>0,"watched race in progress");
            yield return StartRun(false,false);

            yield return Visit(23,true);
            yield return Close23(e,pad,GroundPoint(Organizer30At-toward*3+across*1.9f,1.55f),
                GroundPoint(Organizer30At+across*.45f,1),43,"organizer30-night");
            yield return Press(Cmd.Interact,true);
            yield return Press(Cmd.SignalRight,true);
            Check(e.Timed&&Organizer30Open,"walking pad mode");
            yield return Press(Cmd.LeaveRace,false);
            yield return StartRun(false,true);
            Debug.Log("PROBE organizer30 done failures="+failures);
            Application.Quit();
        }
#endif
    }
}
