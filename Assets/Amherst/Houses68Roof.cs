using UnityEngine;

namespace Amherst {
    sealed partial class FabricReader {
        static readonly int[] digits68={63,6,91,79,102,109,125,7,127,111};
        void Door68(Lot68 lot,int id,FabricBuilt built,int building){
            foreach(var wall in lot.walls68){
                if(Vector3.Dot(wall.out68,lot.front68)<.999f)continue;
                var delta=lot.lamp68-wall.mid68;
                float reach=Vector3.Dot(delta,wall.out68);
                if(reach<.09f||reach>.26f||delta.y<.6f||lot.lamp68.y+.17f>wall.top68)continue;
                if(Mathf.Abs(Vector3.Dot(delta,Vector3.Cross(Vector3.up,wall.out68)))+.15f>wall.span68*.5f)continue;
                var p=lot.lamp68-wall.out68*reach;
                Frame68(p,wall.out68);
                if(!Clear68(lot,Point68(0,-.16f,.083f),.19f,.65f,.15f))continue;
                page68.door68=lot.lamp68+origin68;page68.face68=wall.out68;
                Piece68(Part68.Lamp);
                Box68(0,0,.022f,.105f,.23f,.05f,Black68);
                Box68(0,.064f,reach*.5f,.035f,.036f,reach,Iron68);
                Fold68(0,0,reach,.125f,.19f,.125f,.045f,12);
                Fold68(0,.108f,reach,.19f,.037f,.19f,.05f,Black68);
                Fold68(0,-.102f,reach,.146f,.023f,.146f,.05f,Black68);
                // Only a lamp that cleared the trim gets a light.
                Porch158Lamp(built,building,Point68(0,0,reach+.064f)+origin68,wall.out68);
                Piece68(Part68.Number);
                Fold68(0,-.347f,.012f,.185f,.117f,.028f,.008f,13);
                int number=10+(int)(Valley.Hash01(id,680)*89);
                for(int i=0;i<2;i++){
                    int bits=digits68[i==0?number/10:number%10];
                    float x=i==0?-.035f:.035f;
                    for(int k=0;k<7;k++){
                        if((bits&(1<<k))==0)continue;
                        bool bar=k%3==0;
                        float dx=bar?0:k<3?.021f:-.021f;
                        float dy=k==0?.038f:k==3?-.038f:k==6?0:k==1||k==5?.019f:-.019f;
                        var a=Point68(x+dx,-.347f+dy,.027f);
                        var u=right68*(bar?.021f:.004f);var v=Vector3.up*(bar?.004f:.018f);
                        batch68.close68.Face68(a-u-v,a+u-v,a+u+v,a-u+v,0);
                        page68.tris68[kind68]+=2;
                    }
                }
                return;
            }
        }
        void Chimney68(Vector3 mouth){
            Frame68(mouth,Vector3.forward);
            Piece68(Part68.Cap);
            for(int i=-1;i<=1;i+=2)Box68(.078f*i,.075f,0,.017f,.16f,.15f,Iron68);
            Fold68(0,.172f,0,.35f,.048f,.35f,.027f,Zinc68);
        }
        void Deck68(Lot68 lot,float roll){
            if(lot.decks68.Count==0)return;
            float best=0;Vector3 p=default;
            foreach(var deck in lot.decks68){
                if(deck.r<=best)continue;
                var test=new Bounds(deck.p+Vector3.up*.72f,new Vector3(3.86f,1.38f,3.02f));
                bool clear=true;
                foreach(var slope in lot.slopes68)if(slope.Intersects(test)){clear=false;break;}
                if(!clear)continue;
                foreach(var obstacle in lot.stops68)if(obstacle.Intersects(test)){clear=false;break;}
                if(!clear)continue;
                foreach(var wall in lot.walls68){
                    if(wall.top68<deck.p.y+.03f)continue;
                    var delta=deck.p-wall.mid68;
                    if(Mathf.Abs(Vector3.Dot(delta,wall.out68))<2.25f&&
                       Mathf.Abs(Vector3.Dot(delta,Vector3.Cross(Vector3.up,wall.out68)))<wall.span68*.5f+2.25f){clear=false;break;}
                }
                if(clear){best=deck.r;p=deck.p;}
            }
            if(best==0)return;
            foreach(var edge in lot.caps68){
                float above=edge.mid68.y-p.y;
                if(above<.14f||above>1.25f)continue;
                bool backed=false;
                foreach(var wall in lot.walls68){
                    if(Mathf.Abs(Vector3.Dot(wall.out68,edge.out68))<.999f)continue;
                    var d=edge.mid68-wall.mid68;
                    if(Mathf.Abs(Vector3.Dot(d,wall.out68))<.45f&&
                       Mathf.Abs(Vector3.Dot(d,Vector3.Cross(Vector3.up,wall.out68)))<wall.span68*.5f&&
                       Mathf.Abs(wall.top68-p.y)<1.4f){backed=true;break;}
                }
                if(!backed)continue;
                Frame68(edge.mid68,edge.out68);Piece68(Part68.Coping);
                Fold68(0,.029f,0,edge.span68,.062f,edge.top68+.045f,.012f,Zinc68,true);
            }
            page68.roof68=p+origin68;
            Frame68(p,roll>.5f?Vector3.forward:Vector3.back);
            Piece68(Part68.HVAC);
            Box68(-.65f,.097f,0,1.62f,.2f,1.04f,Iron68);
            Fold68(-.65f,.61f,0,1.76f,.86f,1.18f,.045f,Steel68);
            Box68(-.65f,1.054f,0,1.82f,.044f,1.22f,Zinc68);
            Box68(-.65f,.53f,0,1.76f,1.06f,1.18f,Steel68,true);
            Box68(-.93f,.6f,.593f,.96f,.55f,.018f,Iron68);
            for(int i=-3;i<=3;i++)Box68(-.93f,.61f+i*.074f,.615f,.96f,.022f,.045f,Zinc68);
            for(int k=0;k<2;k++){
                float x=-1.06f+.82f*k;
                Fold68(x,1.09f,0,.68f,.055f,.68f,.25f,Iron68);
                Fold68(x,1.126f,0,.14f,.04f,.14f,.06f,Steel68);
                for(int j=-2;j<=2;j++)Box68(x+j*.101f,1.128f,0,.018f,.018f,j==2||j==-2?.48f:.61f,Zinc68);
            }
            Piece68(Part68.Duct);
            Fold68(.86f,.45f,0,1.32f,.44f,.52f,.055f,Zinc68,true);
            Box68(1.32f,.191f,0,.4f,.39f,.52f,Zinc68);
            for(int i=0;i<3;i++)Box68(.39f+i*.43f,.45f,0,.036f,.47f,.55f,Steel68);
            Piece68(Part68.Hatch);
            Box68(.92f,.045f,1.01f,1.12f,.094f,.79f,Iron68);
            Fold68(.92f,.103f,1.01f,1.17f,.052f,.84f,.032f,Steel68);
            Box68(.92f,.137f,1.34f,.18f,.023f,.038f,Black68);
            Piece68(Part68.Exhaust);
            Fold68(-.92f,.24f,-1.09f,.31f,.49f,.31f,.12f,Zinc68);
            Fold68(-.92f,.54f,-1.09f,.47f,.15f,.47f,.18f,Iron68);
            Fold68(-.92f,.65f,-1.09f,.61f,.083f,.61f,.23f,Steel68);
            Piece68(Part68.Pipe);
            Fold68(.04f,.37f,-1.04f,.115f,.75f,.115f,.044f,Zinc68);
            Fold68(.04f,.052f,-1.04f,.28f,.11f,.28f,.11f,Black68);
            Piece68(Part68.Drain);
            Fold68(-1.17f,.024f,1.12f,.27f,.05f,.27f,.104f,Iron68);
            for(int i=-1;i<=1;i++)Box68(-1.17f+i*.066f,.055f,1.12f,.019f,.012f,.185f,Zinc68);
            Piece68(Part68.Conduit);
            Fold68(.66f,.03f,-1.04f,1.24f,.06f,.06f,.023f,Zinc68,true);
            Box68(1.27f,.031f,-.63f,.06f,.06f,.83f,Zinc68);
        }
    }
}
