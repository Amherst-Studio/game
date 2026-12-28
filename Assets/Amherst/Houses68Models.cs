using UnityEngine;

namespace Amherst {
    sealed partial class FabricReader {
        // Paint indices in the base FAB1 palette. Lake pages append their colors.
        const int Linen68=17,Black68=5,Iron68=223,Zinc68=2341,Steel68=14118,Clay68=24;
        Page68 page68;
        Batch68 batch68;
        Vector3 anchor68,right68,normal68;
        int kind68;
        static readonly bool survey68=Valley.Probe("-houses68Probe");
        Lot68 current68;
        int start68=-1;
        float support68;
        void CheckPart68(){
            if(start68<0)return;
            var kind=(Part68)kind68;
            var points=batch68.close68.vertices68;
            var box=new Bounds(points[start68].position,Vector3.zero);
            float lo=float.MaxValue,hi=float.MinValue;
            bool onWall=kind==Part68.Leader||kind==Part68.Corner||kind==Part68.Meter||kind==Part68.AC||
                kind==Part68.Vent||kind==Part68.Lamp||kind==Part68.Number;
            for(int i=start68;i<points.Count;i++){
                var v=points[i].position;box.Encapsulate(v);
                float s=Vector3.Dot(v-anchor68,onWall?normal68:Vector3.up);
                lo=Mathf.Min(lo,s);hi=Mathf.Max(hi,s);
            }
            if(lo>support68+.03f||hi<support68-.03f)page68.loose68++;
            foreach(var opening in current68.openings68)if(opening.Intersects(box)){page68.cross68++;break;}
            start68=-1;
        }
        void Frame68(Vector3 p,Vector3 face){
            CheckPart68();
            anchor68=p;normal68=face;right68=Vector3.Cross(Vector3.up,face);
            batch68=page68.At68(p);
        }
        void Piece68(Part68 kind,float support=0){
            if(survey68){
                CheckPart68();
                start68=batch68.close68.vertices68.Count;support68=support;
            }
            kind68=(int)kind;
            page68.counts68[kind68]++;
        }
        Vector3 Point68(float x,float y,float z)=>anchor68+right68*x+Vector3.up*y+normal68*z;
        void Box68(float x,float y,float z,float w,float h,float d,int color,bool low=false){
            var p=Point68(x,y,z);var a=right68*(w*.5f);var b=Vector3.up*(h*.5f);var c=normal68*(d*.5f);
            var skin=low?batch68.low68:batch68.close68;
            void Side68(Vector3 u,Vector3 v,Vector3 n)=>skin.Face68(p+n-u-v,p+n+u-v,p+n+u+v,p+n-u+v,color);
            Side68(a,b,c);Side68(b,a,-c);Side68(b,c,a);Side68(c,b,-a);Side68(c,a,b);Side68(a,c,-b);
            if(!low)page68.tris68[kind68]+=12;
        }
        // Eight folded faces with a shallow bevel, or a round pipe at full bevel.
        void Fold68(float x,float y,float z,float w,float h,float d,float bevel,int color,bool horizontal=false){
            var p=Point68(x,y,z);
            var u=horizontal?normal68:right68;
            var v=horizontal?Vector3.up:normal68;
            var end=(horizontal?right68:Vector3.up)*((horizontal?w:h)*.5f);
            float a=(horizontal?d:w)*.5f,b=(horizontal?h:d)*.5f;
            float r=Mathf.Min(bevel,Mathf.Min(a,b)*.59f);
            Vector3 Corner68(int i){
                float s=i==0||i==3||i==4||i==7?a-r:a;
                float t=i==1||i==2||i==5||i==6?b-r:b;
                return u*(i>=4?-s:s)+v*(i>=2&&i<6?t:-t);
            }
            var skin=batch68.close68;
            for(int i=0;i<8;i++){
                var q=Corner68(i);var next=Corner68((i+1)&7);
                skin.Face68(p-end+q,p+end+q,p+end+next,p-end+next,color);
            }
            for(int i=1;i<7;i+=2){
                var q=Corner68(0);var j=Corner68(i);var k=Corner68(i+1);var l=Corner68(i+2);
                skin.Face68(p-end+q,p-end+j,p-end+k,p-end+l,color);
                skin.Face68(p+end+q,p+end+l,p+end+k,p+end+j,color);
            }
            page68.tris68[kind68]+=28;
        }
        bool Clear68(Lot68 lot,Vector3 p,float width,float height,float depth){
            var box=new Bounds(p,new Vector3(Mathf.Abs(right68.x)*width+Mathf.Abs(normal68.x)*depth,height,
                Mathf.Abs(right68.z)*width+Mathf.Abs(normal68.z)*depth));
            foreach(var other in lot.stops68)if(other.Intersects(box))return false;
            foreach(var wall in lot.walls68){
                var delta=p-wall.mid68;
                if(p.y+height*.5f<wall.mid68.y||p.y-height*.5f>wall.top68||Vector3.Dot(normal68,wall.out68)>.999f)continue;
                if(Mathf.Abs(Vector3.Dot(delta,wall.out68))<width*.5f&&
                   Mathf.Abs(Vector3.Dot(delta,Vector3.Cross(Vector3.up,wall.out68)))<wall.span68*.5f+(width+depth)*.5f)return false;
            }
            return true;
        }
        float Grade68(Vector3 p)=>data.Height(new Vector2(origin68.x+p.x,-origin68.z-p.z));
        void Eave68(Lot68 lot,Edge68 wall,float y,float depth,float left,float right,float roll){
            var p=wall.mid68;p.y=y;
            float mid=(left+right)*.5f,width=right-left;
            var outward=wall.out68;var along=Vector3.Cross(Vector3.up,outward);
            Vector3 Lip68(float x,float h,float z)=>p+along*x+Vector3.up*h+outward*z;
            // Keep the outer lip off neighboring facades and projecting wings.
            for(float x=left+.1f;x<right;x+=.5f){
                var sample=origin68+Lip68(x,0,depth+.09f);
                var map=new Vector2(sample.x,-sample.z);
                if(lot.source68.Holds(map,0))return;
                if(set.touch.TryGetValue(WorldData.Cell(map),out var neighbors))
                    foreach(int id in neighbors)if(set.buildings[id]!=lot.source68&&set.buildings[id].Holds(map,.09f))return;
            }
            var lip=new Bounds(Lip68(left,-.16f,0),Vector3.zero);
            lip.Encapsulate(Lip68(right,0,depth+.12f));
            lip.Encapsulate(Lip68(left,0,depth+.12f));
            lip.Encapsulate(Lip68(right,0,0));
            foreach(var opening in lot.openings68)if(lip.Intersects(opening))return;
            foreach(var stop in lot.stops68){
                if(!lip.Intersects(stop)||stop.size.y<.18f||stop.size.y>1.9f)continue;
                float projection=Vector3.Dot(stop.center-p,outward);
                if(projection>.08f&&projection<depth+.35f)return;
            }
            Frame68(p,wall.out68);
            int trim=roll<.22f?Zinc68:Linen68;
            Piece68(Part68.Gutter);
            Fold68(mid,-.054f,depth+.054f,width,.108f,.12f,.025f,trim,true);
            Box68(mid,.002f,depth+.054f,width-.018f,.006f,.075f,Iron68);
            Box68(mid,-.052f,depth+.05f,width,.11f,.12f,trim,true);
            Piece68(Part68.Fascia);
            Box68(mid,-.081f,depth-.014f,width,.155f,.032f,trim);
            Piece68(Part68.Soffit,-.15f);
            Box68(mid,-.147f,depth*.5f,width,.024f,depth,trim);
            bool drained=false;
            float sign=roll<.5f?1:-1;
            for(int j=0;j<2;j++,sign=-sign){
                float end=sign>0?right:left;
                if(Mathf.Abs(end)<wall.span68*.5f-.04f)continue;
                float baseY=wall.mid68.y-y;
                if(wall.sided68&&baseY<-.55f&&Clear68(lot,Point68(end-sign*.06f,baseY*.5f,.016f),.086f,-baseY-.36f,.038f)){
                    Piece68(Part68.Corner);
                    Box68(end-sign*.06f,(baseY-.15f)*.5f,.012f,.119f,-baseY-.15f,.026f,trim);
                }
                if(drained)continue;
                float x=end-sign*.29f;
                float ground=Grade68(Point68(x,0,.23f))-y;
                if(ground> -2.3f||ground<baseY-1.55f||Mathf.Abs(Grade68(Point68(x,0,.42f))-y-ground)>.045f)continue;
                if(!Clear68(lot,Point68(x,ground*.5f,.05f),.12f,-ground-.22f,.12f)||
                   !Clear68(lot,Point68(x,ground+.1f,.26f),.25f,.18f,.44f))continue;
                Piece68(Part68.Leader);
                Fold68(x,(ground-.05f)*.5f,.038f,.08f,-ground-.35f,.06f,.011f,trim);
                Box68(x,-.195f,(depth+.09f)*.5f,.08f,.08f,depth+.09f,trim);
                Box68(x,-.14f,depth+.05f,.08f,.1f,.06f,trim);
                Box68(x,ground+.15f,.128f,.08f,.08f,.24f,trim);
                Box68(x,ground+.15f,.249f,.064f,.06f,.004f,Black68);
                for(int k=0;k<2;k++)Box68(x,k==0?-.62f:ground+.55f,.037f,.096f,.034f,.076f,Zinc68);
                Piece68(Part68.Block,Grade68(Point68(x,0,.23f))-y);
                Box68(x,ground+.012f,.26f,.24f,.078f,.41f,Steel68);
                for(int k=-1;k<=1;k+=2)Box68(x+k*.105f,ground+.06f,.25f,.03f,.04f,.39f,Steel68);
                page68.tris68[kind68]+=2;
                int at=wearPosition.Count;
                for(int k=0;k<4;k++){
                    float u=k==1||k==2?1:0,v=k>=2?1:0;
                    wearPosition.Add(Point68(x+(u-.5f)*.15f,ground+.052f,.2f+v*.25f));
                    wearNormal.Add(Vector3.up);wearUv.Add(new Vector2(u*.37f,v));
                }
                wearIndex.Add(at);wearIndex.Add(at+2);wearIndex.Add(at+1);
                wearIndex.Add(at);wearIndex.Add(at+3);wearIndex.Add(at+2);
                drained=true;
            }
            if(!wall.sided68||wall.mid68.y>Grade68(p)+1.45f)return;
            bool foundation=false;
            foreach(var lower in lot.walls68){
                if(Mathf.Abs(lower.top68-wall.mid68.y)<.025f&&Vector3.Dot(lower.out68,normal68)>.999f&&
                   Mathf.Abs(Vector3.Dot(lower.mid68-p,normal68))<.022f&&
                   Mathf.Abs(Vector3.Dot(lower.mid68-p,right68))+wall.span68*.5f<=lower.span68*.5f+.03f){
                    foundation=true;break;
                }
            }
            for(float x=left+.98f;x<right-.9f;x+=.77f){
                float g=Grade68(Point68(x,0,.15f))-y;
                if(!lot.metered68&&roll<.82f&&g< -2.25f&&g+1.27f>=wall.mid68.y-y&&Clear68(lot,Point68(x,g+1,.07f),.36f,1.86f,.19f)){
                    lot.metered68=true;
                    Piece68(Part68.Meter);
                    Fold68(x,g+1.47f,.066f,.27f,.39f,.14f,.018f,Zinc68);
                    Box68(x,g+1.49f,.15f,.19f,.19f,.04f,Iron68);
                    Box68(x,g+1.49f,.174f,.14f,.14f,.012f,Linen68);
                    Piece68(Part68.Conduit,g);
                    Fold68(x,g+.632f,.026f,.044f,1.31f,.044f,.02f,Zinc68);
                }else if(!lot.cooled68&&roll>.54f&&g< -3.28f&&Clear68(lot,Point68(x,g+2.73f,.2f),1.01f,.87f,.46f)){
                    lot.cooled68=true;
                    Piece68(Part68.AC);
                    Fold68(x,g+2.76f,.21f,.84f,.54f,.34f,.026f,Linen68);
                    for(int k=-1;k<=1;k+=2)Box68(x+k*.29f,g+2.46f,.18f,.05f,.065f,.37f,Zinc68);
                    Box68(x,g+2.76f,.383f,.58f,.42f,.012f,Iron68);
                    for(int k=-3;k<=3;k++)Box68(x,g+2.76f+k*.057f,.395f,.57f,.016f,.018f,Steel68);
                }else if(foundation&&!lot.vented68&&roll>.21f&&g+.37f<wall.mid68.y-y&&Clear68(lot,Point68(x,g+.25f,.04f),.49f,.23f,.06f)){
                    lot.vented68=true;
                    Piece68(Part68.Vent);
                    Box68(x,g+.25f,.017f,.42f,.2f,.045f,Iron68);
                    for(int k=-1;k<=1;k++)Box68(x,g+.25f+k*.051f,.046f,.4f,.018f,.022f,Zinc68);
                }
                if((!foundation||roll<=.21f||lot.vented68)&&(roll>=.82f||lot.metered68)&&(roll<=.54f||lot.cooled68))break;
            }
        }
    }
}
