using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amherst
{
    public sealed partial class Homecoming
    {
        // Pick a point on the approach street for routing. Look toward
        // the mapped facade independently of the driving direction.
        const string BooksName="Amherst Books";
        const string BranchName="North Amherst Library";
        const string JonesName="Jones Library";
        sealed class Front {
            public string name,street,alias,note;
            public Vector2 lane,door,direction;
            public Front(string title,string area,string alt,float x,float z,float u,float v,string hint){
                name=title;street=area;alias=alt;note=hint;
                lane=new Vector2(x,z);door=new Vector2(u,v);
                direction=(area=="Main Street"?Vector2.left:area=="North Pleasant Street"?Vector2.down:Vector2.up)*10;
            }
        }
        static readonly Front[] libraries={
            new Front(BranchName,"Montague Road","8 Montague Road",-1308.7f,-2292,-1320.9f,-2309.1f,
                "Walk up the brick steps beneath the old arch. Follow the side path to the cedar addition and its garden bench.")
                {direction=new Vector2(-4.19f,9.08f)},
            new Front(JonesName,"Amity Street","43 Amity Street",-483.5f,1575.55f,-484.35f,1550.35f,
                "Follow the granite walk between the sun porches. Look for the carved pineapple above the door.")
                {direction=new Vector2(-10,.18f)}
        };
        static readonly Front[] fronts={
            new Front(BooksName,"Main Street","bookstore",-361.99f,1593.16f,-374.7f,1580.4f,
                "Look under the striped awning on the corner block. Walk downhill toward Town Hall."),
            new Front("Cook’s Block","Main Street","Phoenix Row",-372.98f,1593.51f,-385.3f,1581.1f,
                "Look up at the brackets and peak over the corner shops. Pleasant Street is just ahead."),
            new Front("Marsh Block","Main Street","Pasta e Basta",-345.97f,1592.34f,-352.33f,1578.4f,
                "Look for the dark middle bays between the stone piers, just downhill from the bookstore."),
            new Front("Antonio’s Pizza","North Pleasant Street","Antonios",-401.32f,1532.1f,-387.2f,1532.3f,
                "Find the narrow red shop between two taller buildings. Main Street is to the south."),
            new Front("The Works","North Pleasant Street","The Works Café",-402.33f,1500.03f,-418.3f,1506.1f,
                "Look for the three adjoining store entrances. Central Fire Station is just up the street."),
            new Front("Central Fire Station","North Pleasant Street","Amherst Fire Department",-402.82f,1475.02f,-426.2f,1473.4f,
                "Look for the three engine bays. The station extends back behind the brick front."),
            new Front("Unitarian Meetinghouse","North Pleasant Street","Unitarian Universalist",-405.08f,1396.97f,-379.8f,1396.2f,
                "Find the square tower and steep gable behind the trees."),
            new Front("The Toy Box","North Pleasant Street","toy store",-406.51f,1300,-390.6f,1301.76f,
                "Look for the low row of shops across the street from Share Coffee."),
            new Front("A. J. Hastings","South Pleasant Street","AJ Hastings",-397.97f,1663.99f,-413.37f,1664.1f,
                "A shop from an earlier Amherst. Look for cream brick, copper lamps and green stripes."),
            new Front("Hunt Block","South Pleasant Street","Collective Copies",-398.01f,1690.01f,-414.98f,1696.6f,
                "Look for a four-story building with a triangular peak. The Common is to the north."),
            new Front("Williams Block","South Pleasant Street","Fresh Side",-398.08f,1639.99f,-413.12f,1645.3f,
                "Find the arched upper windows on the west side of the street, facing the Common."),
            new Front("Jeffery Amherst Bookshop","South Pleasant Street","old bookshop",-397.92f,1673.99f,-413.34f,1676.5f,
                "An earlier South Pleasant Street. Look for the small timber shop between two taller brick blocks.")
        };
        static readonly Front[] grounds={
            new Front("Old running track","Regional High School Drive","ARHS track",-64,1107.45f,-55,1089,
                "Cross the path behind the bleachers. The red six-lane oval follows the old layout before the 2025 rebuild."){direction=Vector2.left*10},
            new Front("Middle school tennis courts","Middle school drive","tennis",234.4f,554.4f,205,503,
                "Take the path toward Wildwood. There are three gates along the fence, one for each pair of courts."){direction=Vector2.down*10},
            new Front("Stan Ziomek Field","Triangle Street","baseball",38.3f,1311.53f,77,1290,
                "Walk past the seats on the third-base side. The diamond faces back toward the high school."){direction=Vector2.right*10},
            new Front("Community Field softball","Regional High School Drive","softball",78,1118.18f,68,1163,
                "Walk toward the short backstop by the drive. The outfield leads toward Stan Ziomek Field."){direction=Vector2.right*10},
            new Front("Middle school diamond","Middle school drive","ARMS baseball",287.8f,554.1f,253,505,
                "Look west of the school for the backstop. Beyond left field the path leads to Wildwood."){direction=Vector2.left*10}
        };
        const string BeachNorth="Puffer’s Pond North Beach";
        static readonly Front[] waterside={
            new Front(BeachNorth,"Mill Street lot","Jackson Trail",-431.72f,-2988.83f,-403,-3008,
                "Walk through the timber gate and cross the field. The narrow trail on the left follows the northern shore."){direction=new Vector2(-5,-7)},
            new Front("South Beach lookout","State Street","fishing deck",-175.5f,-2838.34f,-169,-2859,
                "Follow the path down from State Street and keep right at the sand for the wooden lookout."){direction=Vector2.right*10}
        };
        static Front FrontByName(string name){
            foreach(var f in libraries)if(f.name==name)return f;
            foreach(var f in waterside)if(f.name==name)return f;
            foreach(var f in grounds)if(f.name==name)return f;
            foreach(var f in fronts)if(f.name==name)return f;
            return null;
        }
        static string PlainName(string name)=>name.Replace("'","").Replace("’","").Replace(".","");
        void FindFronts(string term,Dictionary<string,StreetResult> best){
            term=PlainName(term);
            if(term.Length<3)return;
            FindIn(fronts);FindIn(grounds);FindIn(waterside);FindIn(libraries);
            void FindIn(Front[] sites){
                foreach(var f in sites){
                    int rank=Rank(PlainName(f.name),term),alt=Rank(PlainName(f.alias),term);
                    if(alt>=0&&(rank<0||alt<rank))rank=alt;
                    if(rank<0)continue;
                    best[f.name]=new StreetResult{name=f.name,point=f.lane,approach=f.direction,rank=rank,
                        meters=Vector2.Distance(player,f.lane)};
                }
            }
        }
        bool FaceFront(string name){
            Front f=FrontByName(name);
            if(f==null)return false;
            gaze=Angle(heading,WorldData.Heading(f.door-player));
            pitch=Array.IndexOf(grounds,f)>=0?.24f:-1.62f;
            return true;
        }
    }
}
