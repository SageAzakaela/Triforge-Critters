using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;
using NativeSprite=Triforge.ZeldaGame.Sprite;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Modding;

// Ambient residents live with a field, not in the combat sprite table or
// the event book. All clocks, random choices and movement are local.
internal sealed partial class FieldCritters
{
    internal enum Kind { None, Butterfly, Dragonfly, Firefly, Beetle, Wren, Owl, Rabbit, Squirrel, Fox, Lizard, Tortoise }
    private const byte Pond=5;
    private readonly int _width,_height,_map;
    private readonly byte[] _floor;
    private readonly List<Resident> _residents=new();
    private long _last=-1;

    private FieldCritters(BookMap map)
    {
        _map=map.Id;_width=map.Width;_height=map.Height;
        _floor=new byte[_width*_height];
    }

    private byte Cell(int x,int y)=>(uint)x<_width && (uint)y<_height?_floor[y*_width+x]:(byte)0;

    internal static FieldCritters Plan(BookMap map,Dictionary<int,FieldTerrain.Mark> marks,
        Dictionary<int,FieldTerrain.Mark> foreground,int[] lower,int[] upper,List<int> solid,int[] types,EventBook events,
        List<FieldTerrain.Book.Pair> pairs=null)
    {
        if(map.Width<4 || map.Height<4 || marks.Count==0)return null;
        var field=new FieldCritters(map);
        var native=new Dictionary<int,bool>();
        bool Dry(int id)
        {
            if(id>=BookMap.OwnBase)
            {
                int n=id-BookMap.OwnBase;
                return types!=null && n<types.Length && types[n] is 0 or 4;
            }
            if(!native.TryGetValue(id,out bool ok))
                native[id]=ok=id>=0 && id<Game.World.Overworld.Map16Count &&
                    Game.World.Overworld.Map16Behaviors(id).All(t=>t is 0 or 4 or 0x48 or 0x4a);
            return ok;
        }
        foreach(var (key,m) in marks)
        {
            int x=key&65535,y=key>>16;
            if(m==null || x<1 || y<1 || x>=map.Width-1 || y>=map.Height-1)continue;
            int i=y*map.Width+x;
            if(m.Tile!=lower[i] || m.Stamp!=null || m.Crossing!=null || m.Cascade!=null ||
               m.Design!=null || foreground?.ContainsKey(key)==true ||
               upper[i]>=0 && (upper[i]!=m.Detail || solid?.Contains(upper[i])==true))continue;
            if(m.Terrain=="auto:lake" && m.Bank>=0 && m.Surface==0x8888)
                field._floor[i]=Pond;
            else if((m.Terrain is "wild:soil" or "auto:path" or "wild:plant") &&
                m.Plant is not (4 or 9 or 26 or 27) && m.Surface<=0 && m.Rise is >=0 and <=3 && Dry(m.Tile))
                field._floor[i]=(byte)(1+m.Rise);
        }
        // Keep the whole route to a door, portal, chest or puzzle available.
        void Exclude(int x,int y)
        {
            if((uint)x<map.Width && (uint)y<map.Height)field._floor[y*map.Width+x]=0;
        }
        void Margin(int x,int y,int radius)
        {
            for(int j=-radius;j<=radius;j++)
            for(int i=-radius;i<=radius;i++)Exclude(x+i,y+j);
        }
        string name=EventBook.FieldKey(map.Id);
        var pair=pairs?.FirstOrDefault(p=>p.Light==map.Id || p.Dark==map.Id);
        bool? dark=map.Campaign?.Dark;
        if(dark==null && pair!=null)dark=pair.Dark==map.Id;
        foreach(var e in events.Events)
        {
            if(e.Map!=name)continue;
            if(e.Discovery==3)dark??=true;
            // The portal artwork extends well past its touch trigger.
            if(e.Discovery!=0){Margin(e.X,e.Y,2);Exclude(e.X,e.Y+3);continue;}
            if(e.RoadGate!=null || e.DungeonGate!=null || e.Pages.Any(p=>p.Trigger==EventTrigger.Touch ||
                p.Sprite>=0 && p.Priority==EventPriority.Same))
                Margin(e.X,e.Y,1);
            else Exclude(e.X,e.Y);
        }
        if(map.FormDens!=null)foreach(var d in map.FormDens)Margin(d.X,d.Y,1);
        if(map.Look is >=64 and <128)dark??=true;
        field.Settle(marks,dark);
        if(field._residents.Count!=0)CritterCare.Register();
        return field._residents.Count==0?null:field;
    }

    private void Settle(Dictionary<int,FieldTerrain.Mark> marks,bool? dark)
    {
        int step=Math.Max(8,(int)Math.Ceiling(Math.Sqrt(_floor.Length/192d)));
        var random=new Random(unchecked(17371*_map+_width*317+_height*47));
        for(int j=0;j<_height;j+=step)
        for(int i=0;i<_width;i+=step)
        {
            // Reservoir sampling keeps a full clearing and a thin bend of
            // river in the running without allocating a list of candidates.
            int seen=0,x=0,y=0;
            for(int b=j;b<j+step && b<_height;b++)
            for(int a=i;a<i+step && a<_width;a++)
            {
                byte h=Cell(a,b);
                if(h==0 || h==Pond || marks[b<<16|a].Terrain=="auto:path")continue;
                if(Cell(a+1,b)!=h && Cell(a-1,b)!=h && Cell(a,b-1)!=h && Cell(a,b+1)!=h)continue;
                if(random.Next(++seen)==0){x=a;y=b;}
            }
            if(seen==0)continue;
            int px=x*16+8,py=y*16+9;
            if(_residents.Exists(r=>Math.Abs(r.HomeX-px)<56 && Math.Abs(r.HomeY-py)<48))continue;
            bool wet=false,tree=false,flower=false,crystal=false;
            for(int dy=-2;dy<=2;dy++)
            for(int dx=-2;dx<=2;dx++)
            {
                int a=x+dx,b=y+dy;
                if((uint)a>=_width || (uint)b>=_height)continue;
                wet|=Cell(a,b)==Pond;
                if(!marks.TryGetValue(b<<16|a,out var m) || m==null)continue;
                crystal|=(m.Terrain is "wild:tree" or "wild:plant") && m.Plant is 19 or 24 or 27;
                tree|=m.Terrain=="wild:tree";
                flower|=m.Terrain=="wild:plant" && m.Plant is 5 or 21 or 22;
            }
            int biome=marks[y<<16|x].Biome;
            // Use exactly the original two rolls, including on a mixed or paired map.
            int roll=random.Next(100),evening=random.Next(100);
            int region=ShadowRegion(dark,biome);
            var day=region==0?DayKind(biome,wet,tree,flower,roll):
                ShadowKind(region,wet,tree,flower,crystal,roll,false);
            var night=region==0?NightKind(biome,wet,tree,evening):
                ShadowKind(region,wet,tree,flower,crystal,evening,true);
            _residents.Add(new Resident(px,py,Cell(x,y),day,night,random.Next(),region));
        }
    }

    internal static Kind DayKind(int biome,bool wet,bool tree,bool flower,int roll)
    {
        if(flower && roll<52)return Kind.Butterfly;
        if(wet && roll<64)return roll<38?Kind.Dragonfly:Kind.Tortoise;
        if(tree && roll>=72)return roll<90?Kind.Squirrel:Kind.Wren;
        return biome switch
        {
            4 or 5 or 12 or 14=>roll<35?Kind.Dragonfly:roll<62?Kind.Tortoise:roll<80?Kind.Wren:Kind.Butterfly,
            6 or 7=>roll<48?Kind.Lizard:roll<69?Kind.Beetle:roll<87?Kind.Tortoise:Kind.Wren,
            2 or 3 or 11 or 15=>roll<37?Kind.Lizard:roll<57?Kind.Beetle:roll<79?Kind.Wren:Kind.Fox,
            8 or 10 or 13=>roll<31?Kind.Squirrel:roll<50?Kind.Fox:roll<73?Kind.Wren:Kind.Rabbit,
            _=>roll<31?Kind.Butterfly:roll<63?Kind.Rabbit:roll<87?Kind.Wren:Kind.Beetle
        };
    }
    private static Kind NightKind(int biome,bool wet,bool tree,int roll)
    {
        if(wet || biome is 4 or 5 or 12 or 14)return roll<65?Kind.Firefly:roll<84?Kind.Tortoise:Kind.Owl;
        if(biome is 2 or 3 or 6 or 7 or 11 or 15)return roll<45?Kind.Beetle:roll<76?Kind.Fox:Kind.Owl;
        return roll<(tree?45:22)?Kind.Owl:roll<66?Kind.Firefly:roll<86?Kind.Fox:Kind.Rabbit;
    }

    private sealed class Resident(int x,int y,byte level,Kind day,Kind night,int seed,int region=0)
    {
        internal readonly int HomeX=x,HomeY=y;
        internal readonly int Region=region;
        internal bool Shadow=>Region!=0;
        internal readonly byte Level=level;
        internal readonly Kind Day=day,Night=night;
        internal readonly Random Dice=new(seed);
        internal int X=x*16,Y=y*16,Direction=seed&7,Age=seed&255,Rest=seed%91,Run,Alert,Cool,Height;
        internal Kind Species,Next;
        internal int Delay,Ink;
        internal long ReturnAt;
        // Stagger arrivals at dawn and dusk. A daytime resident leaves,
        // then the night visitor appears after a short empty interval.
        internal void Visit(Kind wanted,bool tick)
        {
            if(!Seen)
            {
                Seen=true;Next=wanted;Delay=0;
                if(Species!=wanted)Arrive(wanted);
                Ink=16;
                return;
            }
            if(!tick)return;
            if(wanted!=Next){Next=wanted;Delay=Dice.Next(8,138);}
            if(Species==Next){if(Ink<16)Ink++;return;}
            if(Delay>0){Delay--;return;}
            if(Species==Kind.None){Arrive(Next);Ink=1;return;}
            if(--Ink==0){Species=Kind.None;Delay=Dice.Next(36,122);}
        }
        private void Arrive(Kind kind)
        {
            X=HomeX*16;Y=HomeY*16;Species=kind;
            Height=Alert=Cool=Run=0;Rest=Dice.Next(55);
        }
        internal bool Seen,Right=(seed&1)==0;
        internal bool Winged=>Species is Kind.Butterfly or Kind.Firefly or Kind.Dragonfly;
        internal bool Bird=>Species is Kind.Wren or Kind.Owl;
        internal bool Air=>Bird && (Alert>0 || Height>0);
        internal Kind Choose(bool atNight,VillageSky weather)
        {
            var kind=atNight?Night:Day;
            if(weather is VillageSky.Blizzard or VillageSky.Thunder)return Kind.None;
            if(weather is VillageSky.Snow && kind is not (Kind.Rabbit or Kind.Fox or Kind.Owl or Kind.Wren))return Kind.None;
            if(weather==VillageSky.Rain && kind is (Kind.Butterfly or Kind.Lizard or Kind.Firefly) &&
                !(Shadow && kind==Kind.Firefly))return Kind.None;
            return kind;
        }
    }

    // E, SE, S, SW, W, NW, N, NE. A fixed-point step retains the same
    // average speed on diagonals even for the slowest tortoise.
    private static readonly int[] Dx=[1,1,0,-1,-1,-1,0,1],Dy=[0,1,1,1,0,-1,-1,-1];
    private static int Toward(int x,int y)
    {
        if(Math.Abs(x)*2<Math.Abs(y))return y>0?2:6;
        if(Math.Abs(y)*2<Math.Abs(x))return x>0?0:4;
        return x>0?(y>0?1:7):(y>0?3:5);
    }
    private bool CanStand(Resident r,int x,int y)
    {
        bool Clear(int a,int b)
        {
            int h=Cell(a>>4,b>>4);
            return h==r.Level || h==Pond && r.Level==1 && r.Species is (Kind.Dragonfly or Kind.Firefly);
        }
        return Clear(x-3,y) && Clear(x+3,y) && Clear(x-3,y-3) && Clear(x+3,y-3);
    }
    private void Move(Resident r,int playerX,int playerY,bool wolf)
    {
        r.Age++;
        int x=r.X>>4,y=r.Y>>4,dx=x-playerX,dy=y-playerY;
        if(r.Cool>0)r.Cool--;
        if(r.Alert>0)r.Alert--;
        bool net=link_item_bug_net!=0 && hud_cur_item==(int)ItemId.BugNet && DarkForms.Current==DarkForms.Body.Human;
        int radius=net?13:(wolf?59:41)+(r.Bird?6:0);
        if(r.Cool==0 && dx*dx+dy*dy<radius*radius && r.Species!=Kind.Firefly)
        {
            r.Direction=Toward(dx,dy);
            r.Rest=0;
            r.Alert=r.Run=r.Species switch{Kind.Tortoise=>88, Kind.Lizard=>19, Kind.Wren or Kind.Owl=>39, _=>26};
            r.Cool=r.Alert+72;
        }
        if(r.Bird)r.Height=Math.Clamp(r.Height+(r.Alert>8?2:-2),0,16);
        if(r.Species==Kind.Tortoise && r.Alert>0){r.Run=0;return;}
        if(r.Rest>0){r.Rest--;return;}
        int hx=r.HomeX-x,hy=r.HomeY-y;
        if(r.Run<=0)
        {
            r.Direction=hx*hx+hy*hy>38*38?Toward(hx,hy):r.Dice.Next(8);
            r.Run=r.Species switch
            {
                Kind.Lizard=>r.Dice.Next(11,22), Kind.Wren or Kind.Rabbit=>r.Dice.Next(13,29),
                Kind.Tortoise or Kind.Firefly=>r.Dice.Next(72,128), _=>r.Dice.Next(25,64)
            };
        }
        int speed=r.Species switch
        {
            Kind.Tortoise=>3, Kind.Beetle=>5, Kind.Firefly=>4, Kind.Butterfly=>7,
            Kind.Dragonfly=>15, Kind.Lizard=>23, Kind.Fox or Kind.Squirrel=>13, _=>11
        };
        if(r.Alert>0)speed=Math.Min(34,2*speed+5);
        bool moved=false;
        for(int k=0;k<5;k++)
        {
            int d=(r.Direction+(k switch{1=>1,2=>-1,3=>2,4=>-2,_=>0}))&7;
            int step=(d&1)==0?speed:(speed*181+128)>>8;
            int a=r.X+Dx[d]*step,b=r.Y+Dy[d]*step;
            int ax=(a>>4)-r.HomeX,ay=(b>>4)-r.HomeY;
            if(ax*ax+ay*ay>68*68 || !CanStand(r,a>>4,b>>4))continue;
            r.Direction=d;r.X=a;r.Y=b;moved=true;
            if(Dx[d]!=0)r.Right=Dx[d]>0;
            break;
        }
        if(!moved || --r.Run<=0)
        {
            r.Run=0;
            r.Rest=r.Winged?r.Dice.Next(8,37):r.Dice.Next(28,r.Species==Kind.Lizard?225:119);
        }
    }

    internal void Draw(int offsetX,int offsetY)
    {
        var time=Game.Time;
        double hour=SceneryAudio.SceneHour,start=time.Sunrise,end=time.Sunset;
        if(!(start>=0 && end<24 && end>start+2)){start=6;end=18;}
        var sky=SceneryAudio.VillageForecast(_map,-1);
        bool night=hour<start || hour>=end;
        bool tick=main_module_index==9 && submodule_index==0 && _last!=ModHooks.Frame &&
            flag_is_link_immobilized==0 && !MapEventRunner.Instance.Holding;
        bool returned=_last<0 || ModHooks.Frame-_last>1 || ModHooks.Frame<_last;
        _last=ModHooks.Frame;
        int px=link_x_coord+8-offsetX,py=link_y_coord+16-offsetY;
        NativeSprite.SpriteHitBox box=default;
        bool net=tick && offsetX==0 && offsetY==0 && Swing(out box);
        foreach(var r in _residents)
        {
            if(r.ReturnAt>ModHooks.Frame)continue;
            int sx=(r.X>>4)+offsetX-BG2HOFS_copy2,sy=(r.Y>>4)+offsetY-BG2VOFS_copy2;
            if(sx is < -184 or > 440 || sy is < -25 or > 285){r.Seen=false;continue;}
            if(returned)r.Seen=false;
            r.Visit(r.Choose(night,sky),tick);
            if(r.Species==Kind.None)continue;
            if(net && Net(r,box))continue;
            if(tick)Move(r,px,py,DarkForms.Current==DarkForms.Body.Wolf);
            Paint(r,(r.X>>4)+offsetX,(r.Y>>4)+offsetY);
        }
    }
}
