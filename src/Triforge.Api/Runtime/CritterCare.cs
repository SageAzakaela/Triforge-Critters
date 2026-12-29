using System;
using System.Collections.Generic;
using Triforge.Api;
using static Triforge.ZeldaGame.Ram;
using Kind=Triforge.Modding.FieldCritters.Kind;

namespace Triforge.Modding;

internal sealed partial class MapEventRunner
{
    // Use the same facing, distance, active page and bridge checks as talking.
    // A resident on a walk and their counterpart at home share one gift record.
    internal ScriptEvent GiftRecipient()
    {
        if(!Active || _map==null || Holding || ActionEvent() is not {Killed:false,Sprite.IsAlive:true} live ||
            live.Running is {Done:false})return null;
        var person=ResidentSource(live.Event);
        return person.Villager?.Name is {Length:>0}?person:null;
    }
}

internal static partial class CritterCare
{
    private const string Storage="Wildlife.1";
    private const int Kinds=(int)Kind.Tortoise;
    private static readonly string[] Names=["","Butterfly","Dragonfly","Firefly","Beetle","Wren","Owl",
        "Rabbit","Squirrel","Fox","Lizard","Tortoise","Moon moth","Veilwing","Lantern wisp","Crystal beetle",
        "Ash swift","Mask owl","Briar hare","Thorn squirrel","Spectral fox","Cinder skink","Mossback"];
    private sealed record Tonic(string Name,int Hearts,int Magic,string Benefit);
    private static readonly Tonic[] Tonics=[
        new("Dew cordial",0,64,"Restore half a magic meter"),
        new("Briar balm",3,0,"Restore 3 hearts"),
        new("Meadow tea",2,24,"Restore 2 hearts and 24 magic"),
        new("Dusk nectar",1,48,"Restore 1 heart and 48 magic")];
    private static int Formula(int id)=>id>Kinds?3:Species(id) switch
    {
        Kind.Butterfly or Kind.Dragonfly or Kind.Firefly=>0,
        Kind.Tortoise or Kind.Beetle or Kind.Lizard=>1,
        _=>2
    };
    private static Kind Species(int id)=>(Kind)(id>Kinds?id-Kinds:id);
    private static bool Valid(int id)=>id>0 && id<Names.Length;
    private sealed class Collection
    {
        // A pet is a reservation on one owned animal. Switching never changes the counts.
        public int[] Held {get;set;}=new int[Names.Length];
        public int[] Brews {get;set;}=new int[Tonics.Length];
        public int Pet {get;set;}
        public Dictionary<string,int> Gifts {get;set;}=new();
        internal int Spare(int id)=>Held[id]-(Pet==id?1:0);
    }
    private static Collection Read()
    {
        var data=ModLoader.EventsFileData.Get<Collection>(Storage)??new();
        static int[] Counts(int[] old,int size)
        {
            var a=new int[size];
            if(old!=null)for(int i=0;i<Math.Min(size,old.Length);i++)a[i]=Math.Clamp(old[i],0,99);
            return a;
        }
        data.Held=Counts(data.Held,Names.Length);data.Held[0]=0;
        data.Brews=Counts(data.Brews,Tonics.Length);
        if(!Valid(data.Pet) || data.Held[data.Pet]==0)data.Pet=0;
        data.Gifts??=new();
        return data;
    }
    private static Collection _bag;
    private static Collection Bag=>_bag??=Read();
    private static void Save()=>ModLoader.EventsFileData.Set(Storage,Bag);
    internal static readonly CritterPage Page=new();
    private static bool _registered;
    private static int _recent,_flash;
    private static ModImage _notice;
    internal static void Register()
    {
        if(_registered)return;
        Inventory.Instance.AddPage(Page);
        _registered=true;
    }
    internal static void Reset()
    {
        _bag=null;_flash=_recent=0;_notice=null;
        Page.Reset();FieldCritters.ResetPet();FieldTerrain.ResetCatches();
    }
    private static bool Here=>player_is_indoors!=0?RoomBook.IsMade(dungeon_room_index) || FormDens.Field(dungeon_room_index)>=0:
        WorldBook.MapOf(Game.World.ModWorlds.Current)>=0;
    internal static void Frame()
    {
        if(!_registered || main_module_index is not (7 or 9))return;
        if(submodule_index!=0 || !Here){FieldCritters.ResetPet();return;}
        bool free=flag_is_link_immobilized==0 && !MapEventRunner.Instance.Holding;
        if(_flash>0 && free)
        {
            Game.Graphics.DrawHud(_notice,0,(256-_notice.FrameWidth)/2,201);
            _flash--;
        }
        int id=Bag.Pet;
        if(id==0 || DarkForms.Current==DarkForms.Body.Crow || link_is_in_deep_water!=0 || Game.Link.Z>0)
        {
            FieldCritters.ResetPet();return;
        }
        FieldCritters.Follow(Species(id),id>Kinds,free);
    }
    internal static bool Catch(Kind kind,bool dark)
    {
        if(kind<=Kind.None || kind>Kind.Tortoise)return false;
        int id=(int)kind+(dark?Kinds:0);
        bool room=Bag.Held[id]<99;
        if(room)
        {
            _recent=id;
            Bag.Held[id]++;
            Save();
            Game.Sound.PlayEffect(SoundEffect.Blip);
        }
        var label=room?"Caught "+Names[id]+"  x"+Bag.Held[id]:Names[id]+"  Full";
        var panel=new FieldInk(label.Length*6+16,15);
        panel.Rect(0,0,panel.Width,15,FieldInk.Night);
        panel.Edge(0,0,panel.Width,15,room?FieldInk.Mint:FieldInk.Gold);
        panel.Text(label,8,4,FieldInk.Paper);
        _notice=new ModImage(panel.Width,15,panel.Pixels);_flash=96;
        return room;
    }
    private static string Toggle(int id)
    {
        if(!Valid(id) || Bag.Held[id]==0)return "Choose a caught critter.";
        Bag.Pet=Bag.Pet==id?0:id;
        FieldCritters.ResetPet();Save();
        Game.Sound.PlayEffect(SoundEffect.Blip);
        return Names[id]+(Bag.Pet!=0?" will follow you.":" is back in the bag.");
    }
    private static string Make(int id)
    {
        if(!Valid(id) || Bag.Spare(id)<1)return "Your pet is protected.";
        int vial=Formula(id);
        if(Bag.Brews[vial]>=99)return "No room for another dose.";
        Bag.Held[id]--;Bag.Brews[vial]++;
        Save();Game.Sound.PlayEffect(SoundEffect.Blip);
        return Tonics[vial].Name+" packed in Tonics.";
    }
    private static string Use(int vial)
    {
        if((uint)vial>=Tonics.Length || Bag.Brews[vial]<1)return "Brew this in Critters first.";
        var drink=Tonics[vial];
        if(Game.Link.Health<=0)return "Cannot use this now.";
        if((drink.Hearts==0 || Game.Link.Health>=Game.Link.MaxHealth) &&
           (drink.Magic==0 || Game.Link.Magic>=Game.Link.Limits.MaxMagic))return "Already full.";
        if(drink.Hearts!=0)Game.Link.Health+=drink.Hearts*8;
        if(drink.Magic!=0)Game.Link.Magic+=drink.Magic;
        Bag.Brews[vial]--;Save();Game.Sound.PlayEffect(SoundEffect.Blip);
        return drink.Name+" used.";
    }
    private static string Identity(ScriptEvent actor)=>actor.Map+"/"+actor.Id;
    private static string Give(int id,ScriptEvent to)
    {
        if(to==null || MapEventRunner.Instance.GiftRecipient()!=to)return "Stand facing a villager first.";
        if(!Valid(id) || Bag.Spare(id)<1)return "Your pet is protected.";
        string key=Identity(to);
        Bag.Gifts[key]=Math.Clamp(Bag.Gifts.GetValueOrDefault(key),0,9998)+1;
        Bag.Held[id]--;Save();Game.Sound.PlayEffect(SoundEffect.Secret);
        return id>Kinds?"It glows! I'll keep it safe.":Species(id) switch
        {
            Kind.Wren or Kind.Owl=>"I'll build a perch by the window!",
            Kind.Rabbit or Kind.Squirrel or Kind.Fox=>"A friend for my long walks!",
            Kind.Tortoise or Kind.Lizard=>"I know a sunny spot for you.",
            _=>"My garden could use a friend!"
        };
    }
}
