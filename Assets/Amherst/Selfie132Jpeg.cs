namespace Amherst
{
    public sealed partial class Homecoming
    {
        const int Selfie132Width=192,Selfie132Height=256,Selfie132Max=8192;

        // Only accept one baseline, three-component scan at our exact resolution.
        // Reject nested images, arbitrary metadata, restarts and late size changes.
        static bool Selfie132Jpeg(byte[] b,int n){
            if(b==null||n<128||n>Selfie132Max||n>b.Length||b[0]!=255||b[1]!=216||
               b[n-2]!=255||b[n-1]!=217)return false;
            int i=2,tables=0,quant=0;
            bool frame=false;
            while(i+4<n-2){
                if(b[i++]!=255)return false;
                int tag=b[i++],length=b[i]*256+b[i+1],end=i+length;
                if(length<3||end>n-2)return false;
                i+=2;
                switch(tag){
                    case 224:
                        if(i!=6||length!=16||b[i]!=74||b[i+1]!=70||b[i+2]!=73||b[i+3]!=70||
                           b[i+4]!=0||b[end-2]!=0||b[end-1]!=0)return false;
                        break;
                    case 219:
                        while(i<end){
                            if(end-i<65||b[i]>1)return false;
                            int bit=1<<b[i++];
                            if((quant&bit)!=0)return false;
                            quant|=bit;
                            for(int k=0;k<64;k++)if(b[i++]==0)return false;
                        }
                        break;
                    case 192:
                        if(frame||length!=17||b[i]!=8||b[i+1]*256+b[i+2]!=Selfie132Height||
                           b[i+3]*256+b[i+4]!=Selfie132Width||b[i+5]!=3||b[i+6]!=1||
                           b[i+7] is not (17 or 33 or 34)||b[i+8]!=0||
                           b[i+9]!=2||b[i+10]!=17||b[i+11]!=1||
                           b[i+12]!=3||b[i+13]!=17||b[i+14]!=1)return false;
                        frame=true;
                        break;
                    case 196:
                        while(i<end){
                            if(end-i<17)return false;
                            int type=b[i++];
                            if((type&~17)!=0)return false;
                            int bit=1<<((type>>3)|(type&1));
                            if((tables&bit)!=0)return false;
                            tables|=bit;
                            int free=1,count=0;
                            for(int k=0;k<16;k++){
                                int codes=b[i++];
                                free=free*2-codes;
                                if(free<1)return false;
                                count+=codes;
                            }
                            if(count==0||count>(type<16?12:162)||i+count>end)return false;
                            while(count-->0){
                                int symbol=b[i++];
                                if(type<16?symbol>11:(symbol&15)>10||
                                   (symbol&15)==0&&symbol!=0&&symbol!=240)return false;
                            }
                        }
                        break;
                    case 218:
                        if(!frame||quant!=3||tables!=15||length!=12||b[i]!=3||
                           b[i+1]!=1||b[i+2]!=0||b[i+3]!=2||b[i+4]!=17||b[i+5]!=3||b[i+6]!=17||
                           b[i+7]!=0||b[i+8]!=63||b[i+9]!=0||end+64>=n-2)return false;
                        for(i=end;i<n-2;i++)if(b[i]==255&&b[++i]!=0)return false;
                        return true;
                    default:return false;
                }
                i=end;
            }
            return false;
        }
    }
}
