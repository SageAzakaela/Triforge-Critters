using System;
using Triforge.Api;

namespace Triforge.Modding;

internal sealed partial class FieldCritters
{
    // All poses share the same ground anchor. The picture rises during a
    // bound or a wing beat, while the shadow and the depth key stay put.
    private static readonly ModImage[,,] Pictures=new ModImage[2*((int)Kind.Tortoise+1),6,4];
    private static readonly ModImage SmallShadow=Shadow(7),LongShadow=Shadow(10);
    private static ModImage Shadow(int width)
    {
        var ink=new FieldInk(width,3);
        ink.Rect(2,0,width-4,3,0x25252b);
        ink.Rect(0,1,width,1,0x25252b);
        return new ModImage(width,3,ink.Pixels);
    }
    private static void Paint(Resident r,int x,int y)
    {
        bool walking=r.Run>0;
        int t=r.Age;
        int frame=walking?2+(t/6&1):(t%102<14?1:0),z=0;
        if(r.Winged)
        {
            int speed=r.Species switch{Kind.Dragonfly=>3,Kind.Butterfly=>5,_=>12};
            frame=(t/speed)&3;
            z=6+Math.Abs((t/4)%12-6);
        }
        else if(r.Air){frame=4+(t/4&1);z=r.Height;}
        else if(r.Species==Kind.Tortoise && r.Alert>0)frame=4;
        else if(walking && (r.Bird || r.Species is Kind.Rabbit or Kind.Squirrel))
        {
            int phase=t%14;
            z=(phase*(14-phase)+7)/14;
            frame=z>1?3:2;
        }
        if(r.Shadow)ShadowMotion(r,x,y,ref frame,ref z);
        if(r.Species>=Kind.Wren && r.Ink>=11)
        {
            var shadow=r.Species is Kind.Wren or Kind.Lizard or Kind.Squirrel || r.Air?SmallShadow:LongShadow;
            Game.Graphics.DrawGameShadow(shadow,x-shadow.Width/2,y-1,2);
        }
        var picture=Picture(r.Species,frame,(r.Ink-1)/4,r.Shadow);
        Game.Graphics.DrawWorldStanding(picture,0,x-12,y-17-z,y,flipX:r.Right);
    }

    internal static ModImage Picture(Kind kind,int pose,int density=3,bool shadow=false)
    {
        int index=(int)kind+(shadow?(int)Kind.Tortoise+1:0);
        if(Pictures[index,pose,density] is {} cached)return cached;
        if(density<3)
        {
            // The game has no fractional sprite alpha. Fade in four
            // pixel steps while keeping the same silhouette and anchor.
            var pixels=Picture(kind,pose,3,shadow).GetPixels();
            for(int i=0;i<pixels.Length;i++)
            {
                int row=(i/24)&1;
                if((((i&1)^row)*2+row)>density)pixels[i]=0;
            }
            return Pictures[index,pose,density]=new ModImage(24,20,pixels);
        }
        if(shadow)return Pictures[index,pose,density]=ShadowPicture(kind,pose);
        var ink=new FieldInk(24,20);
        // Ink, shadow, body, highlights, markings, accent, eye light.
        uint[] p=kind switch
        {
            Kind.Butterfly=>[0x301e32,0x8a3a48,0xda6335,0xffab3b,0xffed91,0xd35458,0xfff7ce],
            Kind.Dragonfly=>[0x172739,0x324674,0x29768a,0x40cbb5,0xb7eadd,0x7998c2,0xfff9ca],
            Kind.Firefly=>[0x343b33,0x737234,0xc7a741,0xffdc4a,0xfffc99,0xe3da66,0xffffdc],
            Kind.Beetle=>[0x231932,0x48335a,0x774187,0xcb5993,0xffac78,0x493756,0xffefcc],
            Kind.Wren=>[0x211e32,0x37345a,0x4260a1,0x74add6,0xffdea0,0xe9843d,0xfff7dd],
            Kind.Owl=>[0x291b2e,0x4b3346,0x7b4a45,0xb27244,0xf2c688,0xffae32,0xffefbe],
            Kind.Rabbit=>[0x322338,0x745462,0xb28c83,0xe2c2a1,0xffe8c2,0xe27f7d,0xfff9dc],
            Kind.Squirrel=>[0x311c2b,0x683537,0xa95330,0xe5873c,0xffcc78,0xba5532,0xffefc0],
            Kind.Fox=>[0x271b2a,0x5c2e36,0xb94a27,0xf67f33,0xffd896,0xd6592a,0xfff1c1],
            Kind.Lizard=>[0x1b2524,0x324633,0x569344,0x9bbb46,0xf9d960,0xf68263,0xffefaf],
            _=>[0x27222a,0x564232,0x966339,0xd59b4d,0xf6d473,0x7da645,0xe3e79c]
        };
        void Part(int x,int y,params string[] rows)
        {
            for(int j=0;j<rows.Length;j++)
            for(int i=0;i<rows[j].Length;i++)
            {
                int c=rows[j][i]-'0';
                if((uint)c<p.Length)ink.Dot(x+i,y+j,p[c]);
            }
        }
        bool blink=pose==1,stride=pose==3;
        switch(kind)
        {
            case Kind.Butterfly:
                if(pose is 0 or 2)
                    Part(6,8,".00......00.","0440.00.0440","032200002230","012233332210",".0112002110.","..03300330..","..04200240..","...00..00...");
                else if(pose==1)
                    Part(8,7,".0....0.","040..040","03200230","01200210",".020020.",".030030.","..0000..","..0000..");
                else Part(9,7,"..00..",".0440.",".0320.",".0120.","..00..",".0240.",".010..","..0...");
                break;
            case Kind.Dragonfly:
                if((pose&1)==0)
                    Part(8,6,".00...00","04400540",".054440.","..0550..","...00...","..0540..",".044450.","05400540",".00...00");
                else Part(7,9,".00000000.","0444554440",".00000000.");
                Part(5,10,".000..........","0633000000000.","02223313131310",".000000000000.");
                break;
            case Kind.Firefly:
                if(pose==2)
                {
                    ink.Gem(12,13,2,p[2]);ink.Dot(12,10,p[4]);ink.Dot(12,16,p[4]);
                    ink.Dot(9,13,p[3]);ink.Dot(15,13,p[3]);
                }
                if(pose!=0){ink.Gem(12,13,1,p[3]);ink.Dot(12,13,p[6]);}
                else Part(11,13,"10","03");
                break;
            case Kind.Beetle:
                Part(8,11,stride?".0...0..":"..0..0..","..0000..",".036230.","00322100","0110210.",".00000..");
                if(stride)Part(9,16,"0...0");else Part(10,16,".0...0");
                break;
            case Kind.Wren:
                Part(6,9,"..0000.....","..03320....",".06032200..","05042222200",".0444133210","..05441220.","...011100..");
                if(pose==4)Part(10,4,"..00000.","..033320","..03210.","..03220.",".03220..","032220..","022210..",".0110...");
                else if(pose==5)Part(10,11,".000..","03220.","022210",".02210","..0210","...010","....0.");
                else
                {
                    Part(11,12,".0000.","032210",".0110.");
                    Part(9,16,stride?"0..0.":".0.0.");
                    if(blink)Part(7,11,"000");
                }
                break;
            case Kind.Owl:
                if(pose>=4)
                {
                    for(int side=0;side<2;side++)
                    for(int i=0;i<8;i++)
                    {
                        int a=side==0?7-i:16+i,b=pose==4?9-i/2:9+i/2;
                        ink.Rect(a,b,1,7-i/2,p[0]);ink.Rect(a,b+1,1,4-i/2,p[i%2==0?2:3]);
                        ink.Dot(a,b+1,p[4]);
                    }
                }
                Part(7,9,"..000000..",".02344320.","0124434210","0123433210","0124444210",".01433410.","..011110..","..05..50..");
                Part(6,3,".0........0.",".0300000030.",".0233333320.","023444444320","024664466420","024004400420",".0244554420.","..01144110..","....0000....");
                if(blink)Part(9,7,"44..44","00..00");
                break;
            case Kind.Rabbit:
                if(stride)Part(4,14,".000....00000","0430...023330",".00.....0000.");
                else Part(7,14,".000.0000.","0433034430",".00000000.");
                Part(11,9,".0000....","033330.00","0343330440","0343320340","023332010.","01233210..",".011110...");
                if(stride || blink)Part(6,5,".....0000","..0003450",".0345520.","..03300..");
                else Part(6,2,".00..00..","03400340.","04503450.","0450450..","0350350..",".03030...",".0330....");
                Part(4,8,"..000000.",".03444330","034443330","046033320","050444320",".04444410.","..01110..");
                if(blink)Part(6,11,"00");
                break;
            case Kind.Squirrel:
                Part(13,blink?4:3,"...00000.","..0344430.",".034323320","0342101220","0321020320","0321002210",".02330110.","..022300..","...022230.","...012330.","...011210.","....0000..");
                Part(7,10,"...0000...", "..0333200.",".043333220",".043222210",".04421110.","..011100..");
                Part(4,blink?7:6,"..00.00..","..03030..",".0333330.","04363220.","00302220.",".0444410.","..01410..");
                Part(stride?5:7,14,stride?"000...00000":"000.00000",stride?"040...03330":"040.03330",stride?"00.....000.":"00...000.");
                break;
            case Kind.Fox:
                Part(13,blink?9:8,"........00.","......00460","....0034460","..00333340.","003332220..","02222100...","011100.....");
                Part(stride?5:7,13,stride?".00.....0000":"00....000",stride?"010....01210":"10....010",stride?"010....0110.":"10....010",stride?"00......00..":"00....00.");
                Part(6,9,"..00000000.",".0333333320","04333322220","04422222210",".044411110.","..000000...");
                Part(2,4,"..0....0..","..00..030.","..0100350.",".03233320.",".033332220",".063332210","0430234410","004444410.",".0004410..","....000...");
                if(blink)Part(4,10,"00");
                break;
            case Kind.Lizard:
                if(stride)Part(7,10,"00.....00",".00...00.");else Part(8,10,".00.00.","..000..");
                Part(9,12,".000000.......","033343300000..","02222223333300","01000000000000");
                Part(4,10,"..0000.",".046330","0330230","0333220","044410.",".0000..");
                Part(stride?7:9,15,".00..00.","00....00");
                if(blink)Part(1,14,"55.5","..5.");
                break;
            case Kind.Tortoise:
                if(pose!=4)
                {
                    Part(4,11,".0000.","056550","050550","065510",".0010.");
                    Part(stride?7:8,15,".00....00.","050....050");
                    if(blink)Part(5,13,"00");
                }
                int shell=pose==4?9:8;
                Part(8,shell,"...00000...","..0344430..",".032113230.","03213331230","02213431220","01221112210","04433333440",".000000000.");
                break;
        }
        return Pictures[index,pose,density]=new ModImage(24,20,ink.Pixels);
    }
}
