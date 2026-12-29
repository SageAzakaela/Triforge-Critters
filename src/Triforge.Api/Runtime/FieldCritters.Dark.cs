using System;
using Triforge.Api;

namespace Triforge.Modding;

internal sealed partial class FieldCritters
{
    // Explicit campaign/pair membership wins over the tileset. On a standalone
    // painting the local dark soils also work without generating a second map.
    internal static int ShadowRegion(bool? dark,int soil)
    {
        if(dark==false)return 0;
        if(soil is >=10 and <=15)return soil;
        if(dark!=true)return 0;
        return soil switch { 2 or 3=>11,4 or 5=>12,6 or 7=>13,_=>10 };
    }

    internal static Kind ShadowKind(int region,bool wet,bool tree,bool flower,bool crystal,int roll,bool night)
    {
        // Leave space for the local fauna even when a biome is densely planted.
        if(crystal && roll<40)return Kind.Beetle;
        if(flower && roll>=78)return Kind.Butterfly;
        if(wet && roll is >=40 and <61)return night?Kind.Firefly:Kind.Dragonfly;
        if(tree && region is 10 or 13 && roll is >=61 and <75)return night?Kind.Owl:Kind.Squirrel;
        return (region,night) switch
        {
            (10,false)=>roll<30?Kind.Rabbit:roll<58?Kind.Squirrel:roll<82?Kind.Butterfly:Kind.Fox,
            (10,true)=>roll<33?Kind.Butterfly:roll<58?Kind.Owl:roll<89?Kind.Fox:Kind.Firefly,
            (11,false)=>roll<42?Kind.Wren:roll<70?Kind.Beetle:roll<87?Kind.Lizard:Kind.Rabbit,
            (11,true)=>roll<34?Kind.Owl:roll<60?Kind.Beetle:roll<80?Kind.Fox:Kind.Wren,
            (12,false)=>roll<38?Kind.Dragonfly:roll<74?Kind.Tortoise:roll<91?Kind.Butterfly:Kind.Rabbit,
            (12,true)=>roll<37?Kind.Firefly:roll<63?Kind.Dragonfly:roll<82?Kind.Tortoise:Kind.Butterfly,
            (13,false)=>roll<39?Kind.Fox:roll<63?Kind.Rabbit:roll<80?Kind.Wren:Kind.Beetle,
            (13,true)=>roll<37?Kind.Fox:roll<72?Kind.Owl:roll<89?Kind.Firefly:Kind.Butterfly,
            (14,false)=>roll<48?Kind.Beetle:roll<73?Kind.Butterfly:roll<90?Kind.Dragonfly:Kind.Fox,
            (14,true)=>roll<27?Kind.Beetle:roll<56?Kind.Butterfly:roll<78?Kind.Firefly:Kind.Fox,
            (15,false)=>roll<54?Kind.Lizard:roll<82?Kind.Wren:Kind.Beetle,
            (15,true)=>roll<38?Kind.Lizard:roll<64?Kind.Wren:roll<82?Kind.Beetle:Kind.Firefly,
            _=>Kind.None
        };
    }

    private static readonly LightColor Mint=new(.42f,1.09f,.97f),Violet=new(.88f,.47f,1.15f),
        Ice=new(.38f,.93f,1.18f),Ember=new(1.12f,.54f,.23f),Rose=new(1.18f,.45f,.81f);

    private static void ShadowMotion(Resident r,int x,int y,ref int frame,ref int z)
    {
        int t=r.Age,side=r.Right?-1:1;
        float pulse=1-Math.Abs(t%96-48)/48f;
        float ink=r.Ink/16f;
        switch(r.Species)
        {
            case Kind.Butterfly:
                frame=(t/7)&3;
                z=7+Math.Abs(t/5%12-6);
                Sunlight.CritterGlow(x,y-z-6,18,ink*(.58f+.37f*pulse),Mint);
                break;
            case Kind.Dragonfly:
                Sunlight.CritterGlow(x+side*4,y-z-5,12,ink*(.51f+.33f*pulse),Rose);
                break;
            case Kind.Firefly:
                frame=(t/10)&3;
                Sunlight.CritterGlow(x,y-z-5,17,ink*(.32f+.65f*pulse),Violet);
                break;
            case Kind.Beetle:
                // A glint travels across the shell only once every few seconds.
                int glint=t%173;
                if(glint<10)frame=glint<4?4:5;
                Sunlight.CritterGlow(x,y-6,13,ink*(glint<10?.96f:.36f),Violet);
                break;
            case Kind.Fox:
                // Float the split tails at rest, and bound when startled.
                if(r.Run==0)frame=t/22&1;
                z=r.Alert>0?1+Math.Abs(t%8-4)/2:t/24&1;
                Sunlight.CritterGlow(x+side*6,y-z-7,20,ink*(.44f+.37f*pulse),Ice);
                break;
            case Kind.Lizard:
                Sunlight.CritterGlow(x+side*8,y-4,11,ink*(r.Alert>0?.95f:.28f+.2f*pulse),Ember);
                break;
            case Kind.Tortoise:
                Sunlight.CritterGlow(x+side*2,y-9,11,ink*(.32f+.3f*pulse),Mint);
                break;
        }
    }
}

// Use the same per-picture pool as window light. It is cleared by Begin,
// moves with the view, and uses no combat sprites or persistent light slots.
internal static partial class Sunlight
{
    internal static void CritterGlow(int x,int y,int radius,float intensity,LightColor color)
    {
        if(!Active || _now.Night<=.01f || intensity<=0)return;
        Lamps.Add(new(x,y,radius,intensity*_now.Night,color));
    }
}
