using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using PointShop;
using PointShop.ShopSystem;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.ModLoader.IO;

namespace PointRecycleShop;

// Please read https://github.com/tModLoader/tModLoader/wiki/Basic-tModLoader-Modding-Guide#mod-skeleton-contents for more information about the various files in a mod.
public class PointRecycleShop : Mod
{

}
public class PointRecycleSystem : ModSystem
{
    public static Asset<Texture2D> NoEnvironmentIcon { get; private set; }
    public static ModKeybind OpenRecycleShopKeyBine { get; set; }
    public override void Load()
    {
        OpenRecycleShopKeyBine = KeybindLoader.RegisterKeybind(Mod, "OpenRecycleShop", Keys.K);
        NoEnvironmentIcon = Mod.Assets.Request<Texture2D>("NoEnvironment");
        base.Load();
    }
}
public class PointRecyclePlayer : ModPlayer
{
    public Item ItemInRecycleBin { get; set; } = new();
    public override void LoadData(TagCompound tag)
    {
        if (tag.TryGet<TagCompound>("Item", out var value))
            ItemIO.Load(ItemInRecycleBin, value);
        base.LoadData(tag);
    }
    public override void SaveData(TagCompound tag)
    {
        if (ItemInRecycleBin != null)
            tag.Add("Item", ItemIO.Save(ItemInRecycleBin));
        base.SaveData(tag);
    }
    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (PointRecycleSystem.OpenRecycleShopKeyBine.JustPressed)
        {
            if (RecycleUI.Active)
                RecycleUI.Close();
            else
                RecycleUI.Open();
        }
        base.ProcessTriggers(triggersSet);
    }

    public override bool OnPickup(Item item)
    {
        if (PointRecycleConfig.Instance.AutoRecycleItems is { } list) 
        {
            foreach (var definition in list) 
            {
                if (definition.Type != item.type) continue;

                RecycleUI.CalculateSellInfo(item,out var environment,out var price);

                if (price <= 0) break;

                PointShopPlayer.Local.IncreasePoint(environment.Name, price);

                var plr = Main.LocalPlayer;
                // 拾取音效
                SoundEngine.PlaySound(SoundID.Grab);
                // 创建提示信息
                PointPopupHelper.Create(new Vector2(plr.position.X + plr.width / 2, plr.position.Y), environment, price, 90);

                return false;
            }
        }
        return base.OnPickup(item);
    }
}

public class PointRecycleConfig : ModConfig 
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    public List<ItemDefinition> AutoRecycleItems { get; set; } = [];

    public static PointRecycleConfig Instance { get; private set; }

    public override void OnLoaded()
    {
        Instance = this;
    }
}
