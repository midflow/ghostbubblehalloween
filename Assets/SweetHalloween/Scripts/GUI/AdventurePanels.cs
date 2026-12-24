using System;
using GhostBubble;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class VillageScreen
{
    void Gallery(string title, Action back)
    {
        HideBanner();
        ResetPanel(ref dialog);
        page.gameObject.SetActive(false);
        dialog=Node(root,"Gallery",0,0,800,1280);
        dialog.localScale=Vector3.one*Mathf.Min(1,root.rect.height/1280f);
        backAction=back;
        var dim=Node(dialog,"Shade",0,0,4096,4096).gameObject.AddComponent<Image>();
        dim.color=new Color(.035f,.025f,.12f,.48f);
        IconAction(dialog,"icon_back",-318,542,94,back);
        Label(dialog,"GHOST BUBBLE ADVENTURE",0,583,17,457,Cream);
        Label(dialog,title,0,522,46,502);
    }

    RectTransform GalleryCard(string name,float x,float y,float w,float h,Action action=null,string slot="ui_card_normal")
    {
        var image=Picture(dialog,slot,x,y,w);
        image.name=name;
        image.rectTransform.sizeDelta=new Vector2(w,h);
        Style(image,slot);
        if(action!=null)
        {
            image.raycastTarget=true;
            var button=image.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic=image;
            button.onClick.AddListener(()=>{
                if(loading) return;
                if(SoundBase.Instance) AdventureFx.Cue(SoundBase.Instance.click);
                action();
            });
        }
        return image.rectTransform;
    }

    void AlbumCards(int mask)
    {
        Gallery(L("Collection","Bộ sưu tập"),Build);
        var profile=Progress.Current;
        int count=0;
        for(int i=0;i<6;i++) if((mask&(1<<i))!=0) count++;
        Label(dialog,L("Meet your magical companions","Khám phá những người bạn đồng hành"),0,454,25,650);
        GalleryCard("Album balance",0,360,674,86);
        Picture(dialog,"icon_collection",-286,360,53);
        Label(dialog,count+"/6   •   "+profile.tokens+L(" tokens"," thẻ")+"   •   "+profile.coins+L(" coins"," xu"),20,360,28,546);
        for(int i=0;i<6;i++)
        {
            int index=i;
            bool owned=(mask&(1<<index))!=0;
            bool active=owned && Progress.Companion==index;
            var card=GalleryCard(Companions[i],i%2==0?-179:179,187-247*(i/2),349,236,()=>Detail(index),
                active?"ui_card_selected":owned?"ui_card_normal":"ui_card_locked");
            var icon=SpellPicture(card,index==0?Boo:VillageArt.Special(Profile.Spell(index)),0,39,119);
            if(!owned)
            {
                icon.color=new Color(.66f,.66f,.78f,.8f);
                Picture(card,"icon_lock",102,56,46);
            }
            if(active) Picture(card,"icon_check",105,61,44);
            Label(card,Companions[i],0,-39,29,296);
            Label(card,active?L("Selected","Đã chọn"):owned?L("Owned","Đã có"):L("Locked","Chưa mở"),0,-78,22,285,active?Mint:Cream);
        }
        Label(dialog,mask==0?L("No companions yet","Chưa có bạn đồng hành"):UnlockCost(),0,-463,24,657,Gold);
        ActionButton(dialog,L("Profile • ","Hồ sơ • ")+profile.AchievementCount+"/36",-159,-548,306,ProfilePanel,h:95);
        ActionButton(dialog,L("Shop","Cửa hàng"),159,-548,306,()=>OpenShop(false),h:95);
    }

    void AlbumDetail(int id)
    {
        Gallery(Companions[id],Collection);
        var card=GalleryCard("Companion",0,12,682,735);
        SpellPicture(card,id==0?Boo:VillageArt.Special(Profile.Spell(id)),0,191,238);
        Label(card,Ability(id),0,12,33,578,Gold,112).textWrappingMode=TextWrappingModes.Normal;
        bool owned=Progress.Owns(id);
        bool active=owned && Progress.Companion==id;
        var profile=Progress.Current;
        bool enough=profile.tokens>=Progress.UnlockTokens && profile.coins>=Progress.UnlockCoins;
        Label(card,owned?L("Magic energy • ","Năng lượng • ")+Progress.MagicCost:UnlockCost(),0,-85,28,577);
        var status=Label(card,owned||enough?"":L("Earn more tokens and coins","Cần thêm thẻ hoặc xu"),0,-148,24,582,Mint);
        ActionButton(card,active?L("Selected","Đã chọn"):owned?L("Select","Chọn"):L("Confirm unlock","Xác nhận mở khóa"),0,-251,513,()=>{
            if(!Progress.Owns(id) && !Progress.Unlock(id)) {status.text=L("Unlock failed","Chưa mở được");return;}
            if(Progress.Select(id)) Collection();
            else status.text=L("Not saved","Chưa lưu được");
        },true,106,enabled:!active && (owned||enough));
        ActionButton(dialog,L("Back","Quay lại"),0,-462,429,Collection);
    }

#if !GB_PRODUCTION_COMMERCE && !GB_PLAYER_PREVIEW && !GB_PRODUCTION_FREE
    void ShopCards()
    {
        Gallery(L("Shop","Cửa hàng"),shopFromHome?Build:Collection);
        var profile=Progress.Current;
        Label(dialog,L("Local balance • Play packs use a separate wallet","Số dư máy • Gói Play dùng ví riêng"),0,451,24,705);
        for(int i=0;i<2;i++)
        {
            int x=i==0?-177:177;
            Face("Capsule",dialog,x,354,340,83);
            Picture(dialog,i==0?"coin_gold":"icon_ticket",x-108,354,55);
            Label(dialog,i==0?profile.coins.ToString("N0"):profile.tickets+L(" tickets"," vé"),x+28,354,31,196);
        }
        Action<TMP_Text> login=null;
        Func<string,string> lookup=null;
        string state="";
        PlayOptions(ref login,ref lookup,ref state);
        string[] sku={StoreLedger.Coins,StoreLedger.CoinsLarge,StoreLedger.Ticket,StoreLedger.Tickets};
        string[] amounts={L("100 coins","100 xu"),L("500 coins","500 xu"),L("1 ticket","1 vé"),L("5 tickets","5 vé")};
        for(int i=0;i<4;i++)
        {
            var card=GalleryCard(sku[i],i%2==0?-179:179,132-313*(i/2),349,301);
            Picture(card,i<2?(i==0?"coin_gold":"icon_coin"):"icon_ticket",0,82,i%2==0?101:115);
            Label(card,amounts[i],0,0,33,306);
            Label(card,i<2?L("Coin pack","Gói xu"):L("Continue ticket","Vé tiếp tục"),0,-41,22,290);
            // Navigation only. The bound wallet must independently refresh and confirm its quote.
            ActionButton(card,lookup?.Invoke(sku[i])??(lookup==null?L("Unavailable","Chưa có giá"):L("Play prices","Giá Play")),
                0,-100,307,()=>Prices(lookup),h:75,enabled:lookup!=null);
        }
        ActionButton(dialog,L("Exchange coins for tickets","Đổi xu lấy vé"),0,-413,553,TicketExchange,h:95);
        Action<TMP_Text,Action> video=null;
        Action banner=null;
        DemoAds(ref video,ref banner);
        if(video!=null)
        {
            var note=Label(dialog,L("Optional rewards","Quà tùy chọn"),0,-584,23,670);
            ActionButton(dialog,L("Video rewards","Quà video"),-161,-512,310,()=>video(note,Shop),h:87);
            if(banner!=null) ActionButton(dialog,L("Test ads","QC thử"),161,-512,310,banner,h:87);
        }
        else ActionButton(dialog,L("Ticket guide","Cách dùng vé"),0,-522,458,TicketGuide,h:90);
    }

    void TicketExchange()
    {
        Gallery(L("Tickets","Đổi vé"),Shop);
        var card=GalleryCard("Exchange",0,4,683,692);
        var profile=Progress.Current;
        int price=Progress.ContinueCost;
        Picture(card,"icon_ticket",0,222,158);
        Label(card,profile.coins+L(" coins • "," xu • ")+profile.tickets+L(" tickets"," vé"),0,99,30,581,Gold);
        Label(card,L("One ticket can add shots, add time or refill Flame, depending on the mode. Assisted runs are unranked.",
            "Tùy chế độ, một vé thêm lượt, thêm giờ hoặc hồi lửa. Ván trợ giúp không xếp hạng."),0,-11,26,545,Cream,144).textWrappingMode=TextWrappingModes.Normal;
        var note=Label(card,profile.coins<price?L("Earn coins by playing","Chơi để kiếm thêm xu"):"",0,-132,24,550,Mint);
        ActionButton(card,price+L(" coins → 1 ticket"," xu → 1 vé"),0,-235,521,()=>{
            if(price!=Progress.ContinueCost || !Progress.BuyTicket()) {note.text=L("Exchange unavailable","Chưa đổi được vé");return;}
            Shop();
        },true,105,enabled:profile.coins>=price);
        ActionButton(dialog,L("Ticket guide","Cách dùng vé"),0,-419,470,TicketGuide);
    }
#endif
}
