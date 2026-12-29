using System;
using System.Collections.Generic;
using Triforge.Api;
using static Triforge.ZeldaGame.Ram;
using NativeSprite=Triforge.ZeldaGame.Sprite;

namespace Triforge.Modding;

internal sealed partial class FieldTerrain
{
    internal static void ResetCatches()
    {
        foreach(var field in Fields.Values)field._critters?.NewVisit();
    }
}

internal sealed partial class FieldCritters
{
    private bool _caught;
    internal void NewVisit()
    {
        _caught=false;_last=-1;
        foreach(var r in _residents){r.ReturnAt=0;r.Seen=false;}
    }
    // Follow the active net's native, moving action box. An equipped item, a
    // held button, time in menus and adjacent-map previews cannot catch anything.
    private bool Swing(out NativeSprite.SpriteHitBox box)
    {
        box=default;
        if((link_position_mode&0x10)==0){_caught=false;return false;}
        if(_caught || link_item_bug_net==0 || DarkForms.Current!=DarkForms.Body.Human ||
            link_is_bunny!=0 || player_oam_y_offset==0x80 || Game.Link.ItemInUse!=ItemId.BugNet)return false;
        NativeSprite.Player_SetupActionHitBox(ref box);
        return true;
    }
    private bool Net(Resident r,NativeSprite.SpriteHitBox box)
    {
        if(_caught || r.Ink<12)return false;
        int x=r.X>>4,y=r.Y>>4,cy=y-6-(r.Winged?9:r.Height);
        int ax=box.r0_xlo|(box.r8_xhi<<8),ay=box.r1_ylo|(box.r9_yhi<<8);
        int dx=(short)(x-ax),dy=(short)(cy-ay);
        if(dx< -7 || dy< -7 || dx>=box.r2+7 || dy>=box.r3+7)return false;
        int px=link_x_coord+8,py=link_y_coord+15,level=Cell(px>>4,py>>4);
        if(level>0 && level!=Pond && level!=r.Level)return false;
        int distance=Math.Max(Math.Abs(x-px),Math.Abs(y-py));
        if(distance>40)return false;
        for(int i=4;i<distance-2;i+=4)
        {
            int a=px+(x-px)*i/distance,b=py+(y-py)*i/distance;
            if(Game.World.Tiles.BehaviorAt(a,b) is null or TileBehavior.Solid or TileBehavior.Pit ||
                FieldTerrain.PlantAt(ModWorldRegistry.Instance.Current,a>>4,b>>4))return false;
        }
        _caught=true;
        if(!CritterCare.Catch(r.Species,r.Shadow))return false;
        r.ReturnAt=ModHooks.Frame+3600;
        r.Ink=0;r.Species=Kind.None;r.Seen=false;
        return true;
    }

    // One cosmetic companion walks the player's actual route, including bends.
    // No NPC or enemy slot, hit box, switch pressure, or interaction trigger.
    private static Resident _friend;
    private static readonly Queue<(int X,int Y)> Trail=new(36);
    private static int _lastX,_lastY,_room;
    private static ModWorld _world;
    internal static void ResetPet()
    {
        _friend=null;_world=null;Trail.Clear();
    }
    private static bool Open(int x,int y)
    {
        if(x<3 || y<4)return false;
        if(player_is_indoors==0)
            return !FieldTerrain.BlocksFeet(x-8,y-15);
        return (x>>9)==((link_x_coord+8)>>9) && (y>>9)==((link_y_coord+15)>>9) &&
            (Game.World.Tiles.BehaviorAt(x-3,y) is (TileBehavior)0 or (TileBehavior)4) &&
            (Game.World.Tiles.BehaviorAt(x+3,y) is (TileBehavior)0 or (TileBehavior)4);
    }
    internal static void Follow(Kind kind,bool dark,bool tick)
    {
        int px=link_x_coord+8,py=link_y_coord+15;
        int room=player_is_indoors!=0?dungeon_room_index:-1;
        var world=room<0?ModWorldRegistry.Instance.Current:null;
        int distance=Math.Max(Math.Abs(px-_lastX),Math.Abs(py-_lastY));
        if(_friend==null || _friend.Species!=kind || _friend.Shadow!=dark ||
           _world!=world || _room!=room || distance>12)
        {
            ResetPet();_world=world;_room=room;
            // On a fresh map, find a clear landing immediately behind the player.
            int start=link_direction_facing switch{0=>2,2=>6,4=>0,_=>4};
            int best=0,dir=start;
            foreach(int turn in new[]{0,2,6,4})
            {
                int d=(start+turn)&7,n=0;
                while(n<22 && Open(px+Dx[d]*(n+1),py+Dy[d]*(n+1)))n++;
                if(n>best){best=n;dir=d;}
                if(n==22)break;
            }
            for(int i=best;i>=0;i--)Trail.Enqueue((px+Dx[dir]*i,py+Dy[dir]*i));
            var first=Trail.Peek();
            _friend=new Resident(first.X,first.Y,1,kind,kind,91+(int)kind,dark?10:0)
                {Species=kind,Ink=16,Right=first.X<px};
        }
        else if(tick)
        {
            for(int i=1;i<=distance;i++)
                Trail.Enqueue((_lastX+(px-_lastX)*i/distance,_lastY+(py-_lastY)*i/distance));
            while(Trail.Count>23)Trail.Dequeue();
            var (x,y)=Trail.Peek();
            var f=_friend;
            f.Run=x!=(f.X>>4) || y!=(f.Y>>4)?1:0;
            if(x!=(f.X>>4))f.Right=x>(f.X>>4);
            f.X=x*16;f.Y=y*16;f.Age++;
            if(f.Bird)f.Height=Math.Clamp(f.Height+(f.Run>0?2:-1),0,9);
        }
        _lastX=px;_lastY=py;
        Paint(_friend,_friend.X>>4,_friend.Y>>4);
    }
}
