using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// The ten walk-in rooms. A host of its own (as Shops15Host) loads a room when the player comes within 40 m of its door,
// drops it beyond 60 m, offers "Go in" at the door and takes care of what being inside means. The player's own walking
// and camera inside are in Rooms19Walk.cs.
// Probe: -rooms19Probe.
namespace Amherst
{
    [DefaultExecutionOrder(20)]          // after Shops15Host, whose preview camera is brought inside the walls
    sealed partial class Rooms19Host : MonoBehaviour
    {
        public static Rooms19Host Live;
        const float LoadAt=40,DropAt=60;
        Homecoming game;
        Rooms19Book book;
        Rooms19Live[] live;
        Vector2[][] doors;              // the street doors of every room, on the map
        float[][] doorHeadings;
        Rooms19Live inside;
        int insideAt=-1,entryUsed,entering=-1;
        Vector2 enteredFrom;
        float closing=-1;               // seconds left once closing time has been said
        float look,ambience=-1;
        Rooms19Cut cut;                 // the outer building's walls, folded away while inside
        public Rooms19Cut Cut=>cut;
        bool failed;
        // The fade between street and room.
        float fade,fadeSpeed,black;
        Action atBlack;
        int blackFrames;
        string blackWord="";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){
            if(Live!=null)return;
            var go=new GameObject("Rooms19");
            DontDestroyOnLoad(go);
            Live=go.AddComponent<Rooms19Host>();
        }

        public int Count=>book!=null?book.rooms.Length:0;
        public Rooms19Room Room(int i)=>book.rooms[i];
        public Rooms19Live Loaded(int i)=>live[i];
        public Rooms19Live Inside=>inside;
        public int InsideIndex=>insideAt;
        public bool Fading=>atBlack!=null||black>0;
        public Vector2[] Doors(int i)=>doors[i];
        public float DoorHeading(int i,int door)=>doorHeadings[i][door];

        void Start(){
            Hud.Paint+=Paint;
            try{
                var text=File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"Rooms19","rooms.json"));
                book=JsonUtility.FromJson<Rooms19Book>(text);
                live=new Rooms19Live[book.rooms.Length];
                doors=new Vector2[book.rooms.Length][];
                doorHeadings=new float[book.rooms.Length][];
                for(int i=0;i<book.rooms.Length;i++){
                    var r=book.rooms[i];
                    bool many=r.entries!=null&&r.entries.Length>0;      // the tower: two doors on the ground, the room 60 m up
                    int n=many?r.entries.Length:1;
                    doors[i]=new Vector2[n];doorHeadings[i]=new float[n];
                    for(int d=0;d<n;d++){
                        doors[i][d]=many?new Vector2(r.entries[d].x,r.entries[d].y):new Vector2(r.x,r.y);
                        doorHeadings[i][d]=many?r.entries[d].heading:r.heading;
                    }
                }
            }catch(Exception e){Fail(e);}
        }

        void Fail(Exception e){
            if(failed)return;
            failed=true;
            Debug.LogWarning("AMHERST rooms19 disabled: "+e.Message);
            Debug.LogException(e);
            try{if(inside!=null)Out(true);}catch(Exception again){Debug.LogException(again);}
            atBlack=null;black=0;
            Valley.Disable("rooms19",e.Message);
        }

        void Update(){
            if(failed||book==null)return;
            try{Tick();}
            catch(Exception e){Fail(e);}
        }

        void Tick(){
            if(game==null){
                var g=Homecoming.Game;
                if(g==null||!g.Rooms19Ready)return;
                game=g;
                Debug.Log("AMHERST rooms19 ready: "+book.rooms.Length+" rooms");
                Restore();
#if AMHERST_TESTS
                if(Valley.Has("-rooms128Probe"))StartCoroutine(Rooms128Probe());
                if(Valley.Has("-doorwayProbe"))StartCoroutine(DoorwayProbe());
                else if(Valley.Has("-rooms19Probe"))StartCoroutine(Probe());
                if(Valley.Has("-store30Probe"))StartCoroutine(Store30Probe());
#endif
            }
            float dt=Time.unscaledDeltaTime;
            // Moved away, in a car, or the room dropped while the screen was going black: not going in after all.
            if(atBlack!=null&&inside==null&&entering>=0&&(live[entering]==null||!game.Rooms19Walking||(game.Rooms19Player-enteredFrom).sqrMagnitude>5*5)){
                atBlack=null;entering=-1;Uncut();
            }
            if(!Valley.Paused)Fade(dt);
            // The walls are sorted out under the black of the fade, and written once the player is in.
            if(cut==null&&atBlack!=null&&inside==null&&entering>=0&&live[entering]!=null&&live[entering].ready)cut=new Rooms19Cut(game,live[entering]);
            cut?.Tick(dt,inside!=null);
            // Which rooms are wanted: looked at twice a second, so that rooms far away cost nothing.
            look-=dt;
            if(look<=0){look=.5f;Stream();}
            for(int i=0;i<live.Length;i++){
                var room=live[i];
                if(room==null||room.failed||room.ready&&room.seats.Count==0)continue;
                try{
                    long start=Load13.Begin();
                    int part=room.ready?Load13.RoomSeat:Load13.RoomPart;
                    if(!room.ready)Rooms19Look.Step(room);
                    else Seat(room);
                    Load13.End(part,start);
                }catch(Exception e){
                    // One room that cannot be put up stays shut; the others open.
                    room.failed=true;
                    Debug.LogWarning("AMHERST rooms19 room "+room.room.name+" disabled: "+e.Message);
                    Debug.LogException(e);
                }
                break;                  // one room's piece of work in a frame
            }
            if(inside!=null){
                if(!game.Rooms19StillIn(inside))Out(false);             // teleported, called away, in a car
                else{
                    Rooms19Look.Tend(inside);
                    Pose(inside,dt);
                    if(!Valley.Paused)Closing(dt);
                }
            }
            PreparePassages();
            Store30Tick();
            Use();
        }

        // 16: said once, then ten seconds, and never while a shop window or somebody's words are up.
        void Closing(float dt){
            if(inside==null||inside.room.Open(Valley.Hour)){closing=-1;return;}
            if(Fading||Shops15Host.Pad16MenuUp||game.Rooms19Talking)return;
            if(closing<0){closing=10;game.Rooms19Tell("Closing time");return;}
            closing-=dt;
            if(closing<=0&&!Continuous(inside.room))Leave();
        }

        void Stream(){
            var at=game.Rooms19Player;
            for(int i=0;i<book.rooms.Length;i++){
                float near=float.MaxValue;
                foreach(var d in doors[i])near=Mathf.Min(near,(d-at).sqrMagnitude);
                if(live[i]==null){
                    if(near<LoadAt*LoadAt&&game.Rooms19Resident(doors[i][0]))Load(i);
                }else if(near>DropAt*DropAt&&live[i]!=inside&&!HasVisitor(live[i])){
                    Drop(i);
                }
            }
        }
        public void Load(int i){
            if(live[i]!=null)return;
            var r=book.rooms[i];
#if AMHERST_TESTS
            Hitch36.Current?.Room(r.name);
#endif
            long start=Load13.Begin();
            live[i]=Rooms19Look.Start(r,game.Rooms19FloorY(r),transform);
            Plan(live[i]);
            Load13.End(Load13.RoomStart,start);
            Debug.Log("AMHERST rooms19 load "+r.name+" floor "+live[i].floorY.ToString("F2")+" ground "+game.Rooms19Ground(doors[i][0]).ToString("F2"));
        }
        void Drop(int i){
            if(live[i]==null)return;
            RetirePassage(live[i]);
            Release(live[i]);
            Rooms19Look.Drop(live[i]);
            planned.Remove(live[i]);
            live[i]=null;
        }

        // ---------------------------------------------------------------- in and out
        public void Enter(int i,int door){
            if(atBlack!=null)return;
            Load(i);
            entryUsed=door;entering=i;enteredFrom=game.Rooms19Player;
            if(planned[live[i]]!=Stamp(book.rooms[i]))Plan(live[i]);      // the hour has moved on since it was loaded
            Uncut();
            Through(book.rooms[i].lift?"Going up":"",book.rooms[i].lift?1.4f:0,
                ()=>live[i]!=null&&(live[i].ready&&live[i].seats.Count==0&&cut!=null&&cut.Ready||live[i].failed),()=>In(i));
        }
        public void Leave(){
            if(inside==null||atBlack!=null)return;
            Through(inside.room.lift?"Going down":"",inside.room.lift?1.4f:0,null,()=>Out(true));
        }
        Func<bool> waitFor;
        float hold;
        void Through(string word,float time,Func<bool> ready,Action change){
            blackWord=word;hold=time;waitFor=ready;atBlack=change;fade=1;fadeSpeed=5;blackFrames=0;
        }
        void Fade(float dt){
            if(atBlack!=null){
                black=Mathf.MoveTowards(black,1,dt*fadeSpeed);
                if(black<1)return;
                blackFrames++;hold-=dt;
                if(hold>0||blackFrames<2||waitFor!=null&&!waitFor())return;
                var change=atBlack;atBlack=null;
                change();
            }else if(black>0)black=Mathf.MoveTowards(black,0,Mathf.Min(dt,.05f)*3);
        }

        void In(int i){
            var room=live[i];
            if(room==null||room.failed||!game.Rooms19Walking||Valley.Has("-rooms19Break")){entering=-1;Uncut();game?.Rooms19Tell("The door sticks");return;}
            inside=room;insideAt=i;entering=-1;closing=-1;
            room.root.gameObject.SetActive(true);
            game.Rooms19In(room);
            Dull(true);
            Remember(i);
            Debug.Log("AMHERST rooms19 in "+room.room.name);
        }
        // toStreet: through the door. Otherwise something else has already moved the player.
        void Out(bool toStreet){
            var room=inside;
            if(room==null)return;
            Rooms128Leave(room);
            inside=null;insideAt=-1;
            Uncut();
            CloseCard();
            Shops15Host.Rooms19Close();
            if(toStreet){
                int d=Mathf.Clamp(entryUsed,0,doors[IndexOf(room)].Length-1);
                game.Rooms19Out(doors[IndexOf(room)][d],doorHeadings[IndexOf(room)][d]);
            }else game.Rooms19Gone();
            if(room.root&&!Continuous(room.room))room.root.gameObject.SetActive(false);
            Dull(false);
            Remember(-1);
            Debug.Log("AMHERST rooms19 out "+room.room.name+(toStreet?"":" (moved)"));
        }
        int IndexOf(Rooms19Live room){
            for(int i=0;i<live.Length;i++)if(live[i]==room)return i;
            return insideAt;
        }
        // From a door straight out to where the town lets a person walk again. Measured once the ground there is loaded;
        // 0 where nothing is in the way.
        float[][] aprons;
        public float ApronLength(int i,int d){
            aprons??=new float[book.rooms.Length][];
            aprons[i]??=new float[doors[i].Length];
            float a=doorHeadings[i][d]*Mathf.Deg2Rad;
            var outward=-new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
            if(aprons[i][d]==0){
                float far=.5f;
                while(far<30&&game.Rooms19Solid(doors[i][d]+outward*far))far+=.25f;
                if(far>=30||!game.Rooms19Resident(doors[i][d]))return 0;
                aprons[i][d]=far+.5f;
            }
            return aprons[i][d];
        }
        public bool Apron(Vector2 p)=>Apron(p,out _,out _);
        // For the town camera: from an apron it may come back as far as the door, as at any wall.
        public bool Lens(Vector2 pivot,Vector2 back,ref float range){
            if(!Apron(pivot,out float along,out Vector2 inward))return false;
            float toward=Vector2.Dot(back,inward);
            if(toward>.05f)range=Mathf.Min(range,Mathf.Max(.2f,(along-.2f)/toward));
            return true;
        }
        bool Apron(Vector2 p,out float along,out Vector2 inward){
            along=0;inward=default;
            if(failed||game==null)return false;
            for(int i=0;i<doors.Length;i++){
                for(int d=0;d<doors[i].Length;d++){
                    var from=p-doors[i][d];
                    if(from.sqrMagnitude>32*32)continue;
                    float a=doorHeadings[i][d]*Mathf.Deg2Rad;
                    inward=new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
                    along=-Vector2.Dot(from,inward);
                    float side=from.x*Mathf.Cos(a)+from.y*Mathf.Sin(a);
                    if(book.rooms[i].name=="townhall"&&along>=.87f&&along<2.2f&&
                       Mathf.Abs(side)<book.rooms[i].doorWidth*.5f-.24f)
                        return Mathf.Abs(side)>=.31f;
                    if(Mathf.Abs(side)<1.3f&&along>-.2f&&along<ApronLength(i,d))return true;
                }
            }
            return false;
        }
        void Uncut(){cut?.Restore();cut=null;}
        // Outside sounds reach a room dulled: the ambience bus carries wind, rain, traffic and voices.
        void Dull(bool on){
            if(on&&ambience<0){ambience=MixBus.AmbienceVolume;MixBus.AmbienceVolume=ambience*.3f;}
            else if(!on&&ambience>=0){MixBus.AmbienceVolume=ambience;ambience=-1;}
        }

        // A game left while inside loads at the door outside.
        const string Saved="amherst.rooms19.v1";
        void Remember(int i){
            if(Valley.Testing&&!Valley.Has("-rooms19Probe"))return;
            string value=i<0?"":book.rooms[i].name+" "+entryUsed;
            if(Valley.Testing){Remembered=value;return;}
            Homecoming.U4Save.Set(Saved,value.Length==0?null:value);
            Homecoming.U4Save.Flush();
        }
        public string Remembered="";
        public void Restore(){
            string value=Valley.Testing?Remembered:Homecoming.U4Save.Get(Saved)??"";
            if(value.Length==0)return;
            var part=value.Split(' ');
            for(int i=0;i<book.rooms.Length;i++){
                if(book.rooms[i].name!=part[0])continue;
                int d=part.Length>1&&int.TryParse(part[1],out var n)?Mathf.Clamp(n,0,doors[i].Length-1):0;
                game.Rooms19Stream(doors[i][d]);       // the ground at the door must be there to stand on
                game.Rooms19AtDoor(doors[i][d],doorHeadings[i][d]);
            }
            Remember(-1);
        }

        void OnDestroy(){
            Hud.Paint-=Paint;
            Uncut();
            Dull(false);
            if(live!=null)for(int i=0;i<live.Length;i++)if(live[i]!=null){RetirePassage(live[i]);Release(live[i]);Rooms19Look.Drop(live[i]);}
            Rooms19Look.Release();
            if(Live==this)Live=null;
        }
    }
}
