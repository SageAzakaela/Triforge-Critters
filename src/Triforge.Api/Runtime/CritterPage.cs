using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;
using Triforge.Presentation.Ui;
using static Triforge.Modding.FieldInk;

namespace Triforge.Modding;

internal static partial class CritterCare
{
    internal sealed class CritterPage:InventoryPage
    {
        public override string Title=>"Critters";
        public override bool IsShown=>_registered && Here;
        private int _pick,_vial,_pending;
        private bool _tonics;
        private ScriptEvent _to;
        private string _message;
        internal void Reset(){_pick=_recent;_tonics=false;_vial=0;Cancel();}
        internal void Cancel(){_pending=0;_to=null;_message=null;}
        private static int[] Owned()=>Enumerable.Range(1,Names.Length-1).Where(i=>Bag.Held[i]>0).ToArray();
        private int Focus(int[] items)
        {
            int at=Array.IndexOf(items,_pick);
            if(at<0)_pick=items.Length==0?0:items[at=0];
            return at;
        }
        public override void Update(Buttons pressed,Buttons held)
        {
            if(pressed==0)return;
            if((pressed&Buttons.B)!=0){Cancel();return;}
            if((pressed&(Buttons.Right|Buttons.Left))!=0){Cancel();_tonics=!_tonics;return;}
            var items=Owned();
            int index=Focus(items);
            if((pressed&(Buttons.Up|Buttons.Down))!=0)
            {
                int delta=(pressed&Buttons.Up)!=0?-1:1;
                Cancel();
                if(_tonics)_vial=(_vial+delta+Tonics.Length)%Tonics.Length;
                else if(items.Length!=0)_pick=items[(index+delta+items.Length)%items.Length];
                return;
            }
            if((pressed&(Buttons.A|Buttons.X|Buttons.Y))==0)return;
            if(DarkForms.Current!=DarkForms.Body.Human || Game.Memory.link_is_bunny!=0)
            {
                Cancel();_message="Return to human form first.";return;
            }
            if(_tonics)
            {
                if((pressed&Buttons.A)!=0)_message=Use(_vial);
                return;
            }
            if(_pending!=0)
            {
                if((pressed&Buttons.A)==0)return;
                int id=_pending;
                var to=_to;
                Cancel();
                if(id!=_pick || !Valid(id))return;
                _message=to==null?Make(id):Give(id,to);
                int[] left=Owned();
                if(Bag.Held[id]==0)_pick=left.Length==0?0:left[Math.Min(left.Length-1,index)];
                return;
            }
            if(index<0)return;
            if((pressed&Buttons.A)!=0){_message=Toggle(_pick);return;}
            if(Bag.Spare(_pick)==0){_message="Your pet is protected.";return;}
            if((pressed&Buttons.X)!=0)
            {
                _to=MapEventRunner.Instance.GiftRecipient();
                if(_to==null){_message="Stand facing a villager first.";return;}
            }
            else if(Bag.Brews[Formula(_pick)]>=99){_message="No room for another dose.";return;}
            _pending=_pick;_message=null;
        }
        private static void Icon(FieldInk g,int id,int x,int y)
        {
            var pixels=FieldCritters.Picture(Species(id),0,3,id>Kinds).GetPixels();
            for(int i=0;i<pixels.Length;i++)
                if((pixels[i]>>24)!=0)g.Pixels[(y+i/24)*g.Width+x+i%24]=pixels[i];
        }
        private static void Bottle(FieldInk g,int i,int x,int y)
        {
            uint color=i switch{0=>Mint,1=>0xff8576,2=>Gold,_=>0xc890fa};
            g.Rect(x+4,y,6,3,0x976344);g.Rect(x+3,y+2,8,2,Paper);
            g.Rect(x+4,y+4,6,4,Soft);g.Rect(x+2,y+6,10,10,Soft);g.Rect(x+1,y+8,12,6,Soft);
            g.Rect(x+2,y+9,10,5,color);g.Rect(x+3,y+14,8,1,color);
            g.Rect(x+3,y+8,2,4,Paper);g.Dot(x+5,y+7,Paper);g.Rect(x+9,y+12,2,2,Line);
        }
        internal FieldInk Picture()
        {
            var g=new FieldInk(240,196);
            g.Rect(0,0,240,196,Night);
            for(int i=0;i<2;i++)
            {
                bool on=(i==1)==_tonics;
                g.Rect(5+116*i,4,114,15,on?Gold:Panel);
                g.Text(i==0?"< Critters":"Tonics >",30+116*i,8,on?Deep:Soft);
            }
            var items=Owned();
            int at=_tonics?_vial:Focus(items);
            int count=_tonics?Tonics.Length:items.Length;
            g.Text(Bag.Pet==0?"No pet":"Pet - "+Names[Bag.Pet],8,24,Mint);
            g.Text(count==0?"":(at+1)+"/"+count,200,24,Soft);
            g.Rect(5,36,230,102,Panel);
            int start=Math.Clamp(at-2,0,Math.Max(0,count-5));
            for(int i=start;i<Math.Min(count,start+5);i++)
            {
                int y=37+(i-start)*20;
                bool on=i==at;
                if(on){g.Rect(6,y,228,20,Line);g.Rect(6,y,2,20,Gold);}
                int id=_tonics?0:items[i];
                if(_tonics)Bottle(g,i,15,y+2);
                else Icon(g,id,10,y);
                g.Text(_tonics?Tonics[i].Name:Names[id],38,y+7,on?Paper:Soft,127);
                if(!_tonics && Bag.Pet==id)g.Text("PET",177,y+7,Mint);
                g.Text("x"+(_tonics?Bag.Brews[i]:Bag.Held[id]),207,y+7,on?Gold:Soft);
            }
            string hint,note;
            if(_tonics)
            {
                hint=Tonics[_vial].Benefit;
                note=_vial switch{0=>"From butterflies and flying bugs.",1=>"From reptiles or beetles.",
                    2=>"From birds or mammals.",_=>"From any Dark World critter."};
            }
            else if(count==0)
            {
                Icon(g,1,77,45);Icon(g,9,108,45);Icon(g,15,139,45);
                g.Text("Equip a bug net in Items.",39,76,Paper);
                g.Text("Get close and swing with Y.",34,90,Paper);
                g.Text("Find wildlife in the fields.",35,113,Mint);
                hint="Take a pet, brew a tonic or give";
                note="a critter to a villager you face.";
            }
            else if(_pending>0 && _to!=null)
            {
                hint="Give "+Names[_pending]+" to "+_to.Villager.Name+"?";
                note="Past gifts - "+Bag.Gifts.GetValueOrDefault(Identity(_to));
            }
            else
            {
                var t=Tonics[Formula(_pick)];
                hint=_pending>0?"Use 1 "+Names[_pick]+" for "+t.Name+"?":t.Name+" - "+Bag.Spare(_pick)+" spare";
                note=_pending>0?t.Benefit:Bag.Pet==_pick?"One is reserved as your pet.": "Face a villager to offer a gift.";
            }
            g.Text(hint,8,143,Paper,224);
            g.Text(_message??note,8,156,_message==null?Mint:Gold,224);
            g.Rect(5,170,230,1,Line);
            void KeyAt(int x,string key,string label){g.Key(x,178,key);g.Text(label,x+15,180,Paper);}
            if(_pending>0){KeyAt(8,"A","Confirm");KeyAt(89,"B","Cancel");}
            else if(_tonics)KeyAt(8,"A","Use tonic");
            else if(count>0)
            {
                KeyAt(8,"A",_pick==Bag.Pet?"Stay":Bag.Pet==0?"Pet":"Swap");
                KeyAt(57,"Y","Brew");KeyAt(106,"X","Gift");
            }
            g.Text("L/R Page",183,180,Soft);
            return g;
        }
        public override void Draw(UiPainter p,Microsoft.Xna.Framework.Rectangle area)
        {
            var g=Picture();p.Pixels(g.Width,g.Height,g.Pixels,area);
        }
    }
}
