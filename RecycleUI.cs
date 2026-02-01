using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PointShop;
using PointShop.Items;
using PointShop.ShopSystem;
using ReLogic.Content;
using SilkyUIFramework;
using SilkyUIFramework.Layout;
using SilkyUIFramework.Animation;
using SilkyUIFramework.Attributes;
using SilkyUIFramework.Elements;
using SilkyUIFramework.Extensions;
using SilkyUIFramework.Graphics2D;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.UI;
using YamlDotNet.Core.Tokens;

namespace PointRecycleShop;

[RegisterUI("Vanilla: Radial Hotbars", $"{nameof(PointRecycleShop)}: {nameof(RecycleUI)}")]
public partial class RecycleUI : BaseBody
{
    static string GetLocalizedTextValue(string key) => Language.GetTextValue("Mods.PointRecycleShop.RecycleUI." + key);
    public static RecycleUI Instance { get; private set; }
    public static bool Active { get; set; }
    public override bool Enabled { get => Active || !SwitchTimer.IsReverseCompleted; set => Active = value; }
    public AnimationTimer SwitchTimer { get; init; } = new(3);
    static Asset<Texture2D> NoEnvironment => PointRecycleSystem.NoEnvironmentIcon;
    protected override void OnInitialize()
    {
        this.RemoveAllChildren();
        _contentLoaded = false;
        InitializeComponent();
        Instance = this;
        BackgroundColor = SUIColor.Background * .75f;
        BorderColor = SUIColor.Border;

        #region Title
        TitlePanel.ControlTarget = this;
        TitlePanel.BackgroundColor = Color.Black * .25f;

        TitleText.Text = GetLocalizedTextValue("Title");
        TitleText.UseDeathText();

        CloseButton.CrossBorderColor = SUIColor.Border * 0.75f;
        CloseButton.CrossBackgroundColor = SUIColor.Warn * 0.75f;
        CloseButton.CrossBorderHoverColor = SUIColor.Highlight;
        CloseButton.CrossBackgroundHoverColor = SUIColor.Warn;
        CloseButton.LeftMouseDown += delegate { Close(); };
        #endregion
        #region MainBody
        MainPanel.BackgroundColor = Color.Black * .1f;
        
        ItemSlot.BackgroundColor = Color.Black * .5f;
        ItemSlot.BorderColor = SUIColor.Border;
        ItemSlot.Item = Main.LocalPlayer.GetModPlayer<PointRecyclePlayer>().ItemInRecycleBin;
        ItemSlot.ItemChanged += ItemSlot_ItemChanged;

        RecalculateSellInfo(ItemSlot.Item);
        SellButton.BorderColor = SUIColor.Border;
        SellButton.OnUpdateStatus += (gameTime) =>
        {
            SellButton.BackgroundColor = SellButton.HoverTimer.Lerp(SUIColor.Highlight * 0.05f, Color.White * 0.1f);
            if (TargetEnvironment is null)
                SellButton.BackgroundColor = Color.Gray * .5f;
        };
        SellButton.LeftMouseClick += delegate
        {
            if (TargetEnvironment is null || PendingSellPrice < 1) return;
            PointShopPlayer.Local.IncreasePoint(TargetEnvironment.Name, PendingSellPrice);

            var plr = Main.LocalPlayer;
            // 拾取音效
            SoundEngine.PlaySound(SoundID.Grab);
            // 创建提示信息
            PointPopupHelper.Create(new Vector2(plr.position.X + plr.width / 2, plr.position.Y), TargetEnvironment, PendingSellPrice, 90);

            ItemSlot.Item.TurnToAir();
            Main.LocalPlayer.GetModPlayer<PointRecyclePlayer>().ItemInRecycleBin.TurnToAir();
            TargetEnvironment = null;
            PendingSellPrice = -1;
            EnvironmentIcon.Texture2D = NoEnvironment;
            PricesText.Text = GetLocalizedTextValue("CantSell");
        };
        SellText.Text = GetLocalizedTextValue("Sell");

        EnvironmentIcon.Texture2D = TargetEnvironment?.Icon ?? NoEnvironment;

        // 价格左边的积分币 ItemSlot
        CoinSlot.Item = new Item(ModContent.ItemType<PointCoin>());
        CoinSlot.BackgroundColor = Color.Transparent;
        CoinSlot.BorderColor = Color.Transparent;

        // 价格
        PricesText.TextColor = Color.White;
        PricesText.Text = PendingSellPrice < 1 ? GetLocalizedTextValue("CantSell") : $"{PendingSellPrice:#,##0}";
        #endregion

        base.OnInitialize();
    }

    private void ItemSlot_ItemChanged(object sender, ValueChangedEventArgs<Item> e)
    {
        var mplr = Main.LocalPlayer.GetModPlayer<PointRecyclePlayer>();
        mplr.ItemInRecycleBin = e.NewValue;
        RecalculateSellInfo(e.NewValue);

        EnvironmentIcon.Texture2D = TargetEnvironment?.Icon ?? NoEnvironment;
        PricesText.Text = PendingSellPrice < 1 ? GetLocalizedTextValue("CantSell") : $"{PendingSellPrice:#,##0}";
    }

    public static void Open()
    {
        Active = true;
        SoundEngine.PlaySound(SoundID.MenuOpen);
        Instance.OnInitialize();
    }

    public static void Close()
    {
        SoundEngine.PlaySound(SoundID.MenuClose);
        Active = false;
    }
    protected override void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        if (BlurMakeSystem.BlurAvailable)
        {
            if (BlurMakeSystem.SingleBlur)
            {
                var batch = Main.spriteBatch;
                batch.End();
                BlurMakeSystem.KawaseBlur();
                batch.Begin();
            }

            SDFRectangle.SampleVersion(BlurMakeSystem.BlurRenderTarget,
                Bounds.Position * Main.UIScale, Bounds.Size * Main.UIScale, BorderRadius * Main.UIScale, Matrix.Identity);
        }

        base.Draw(gameTime, spriteBatch);
    }
    protected override void UpdateStatus(GameTime gameTime)
    {
        if (Active) SwitchTimer.StartUpdate();
        else SwitchTimer.StartReverseUpdate();

        SwitchTimer.Update(gameTime);

        UseRenderTarget = SwitchTimer.IsUpdating;
        Opacity = SwitchTimer.Lerp(0f, 1f);

        var center = Bounds.Center * Main.UIScale;
        RenderTargetMatrix =
            Matrix.CreateTranslation(-center.X, -center.Y, 0) *
            Matrix.CreateScale(SwitchTimer.Lerp(0.95f, 1f), SwitchTimer.Lerp(0.95f, 1f), 1) *
            Matrix.CreateTranslation(center.X, center.Y, 0);
        base.UpdateStatus(gameTime);
    }

    public static int PendingSellPrice { get; set; }
    public static GameEnvironment TargetEnvironment { get; set; }

    static void RecalculateSellInfo(Item item)
    {
        CalculateSellInfo(item, out var environment, out var price);
        TargetEnvironment = environment;
        PendingSellPrice = price;
    }

    public static void CalculateSellInfo(Item item, out GameEnvironment targetEnvironment, out int price)
    {
        GameEnvironment environment = null;
        price = -1;
        foreach (var env in PointShopSystem.Environments)
        {
            foreach (var shopItem in env.ShopItemList)
            {
                if (shopItem is not SimpleShopItem simpleShopItem) continue;
                if (simpleShopItem.Item.type == item.type)
                {
                    price = (int)(simpleShopItem.Prices * item.stack / simpleShopItem.Item.stack * .1f);
                    if (price < 1)
                        price = -1;
                    else
                        environment = env;
                    break;
                }
            }
            if (environment != null)
                break;
        }
        targetEnvironment = environment;
    }
}
