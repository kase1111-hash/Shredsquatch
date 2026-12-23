using UnityEngine;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The snow bike's pages. The shop's comes up in place of the pause page when the rider has come to
    /// the shop at the lodge (GameManager.VisitBikeShop): the bike for sale, then what to ride, now or on
    /// a later visit. RIDE, off the title, picks the ride and the bike's colours; its rows are worked with
    /// the gear pages' (GameFlowUI.Gear).
    /// </summary>
    public partial class GameFlowUI
    {
        private enum ShopTalk
        {
            Offer,
            Bought,
            Swap
        }

        // The shop has something to say and its page has not been put up yet
        private bool _shopToOpen;
        private ShopTalk _shopTalk;

        private void HandleBikeShop(BikeSale has)
        {
            _shopToOpen = has == BikeSale.CanBuy || has == BikeSale.Owned;
            _shopTalk = has == BikeSale.Owned ? ShopTalk.Swap : ShopTalk.Offer;
        }

        private static bool OwnsBike()
        {
            GameManager gm = GameManager.Instance;
            return gm != null && gm.Progress.SnowBikeUnlocked;
        }

        private static bool OnBike() => RideSwitcher.Local != null && RideSwitcher.Local.Ride == RideKind.SnowBike;

        #region The shop

        private void RefreshShop()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null) return;

            string title, line, yes, no;
            switch (_shopTalk)
            {
                case ShopTalk.Offer:
                    title = BikeShopText.OfferTitle;
                    line = BikeShopText.OfferLine(BikeShopRules.Saved(gm.Progress.Purse, gm.CurrentRun.CoinsHeld));
                    yes = BikeShopText.Buy;
                    no = BikeShopText.NotNow;
                    break;
                case ShopTalk.Bought:
                    title = BikeShopText.BoughtTitle;
                    line = BikeShopText.BoughtLine;
                    yes = BikeShopText.RideNow;
                    no = BikeShopText.KeepBoard;
                    break;
                default:
                    title = BikeShopText.SwapTitle;
                    line = BikeShopText.SwapLine;
                    yes = OnBike() ? BikeShopText.SwapToBoard : BikeShopText.SwapToBike;
                    no = BikeShopText.RideOn;
                    break;
            }

            UiView view = _views[Page.Shop];
            view.SetText(MenuLayout.ShopTitle, title);
            view.SetText(MenuLayout.ShopLine, line);
            view.SetText(MenuLayout.ShopYes, yes);
            view.SetText(MenuLayout.ShopNo, no);
            view.SetText(MenuLayout.ShopHint, ShopShowsBike() ? BikeShopText.BikeHint : BikeShopText.BoardHint);
            view.SetText(MenuLayout.ShopCaption, ShopShowsBike() ? BikeShopText.Bike : BikeShopText.Board);
            AimPreview();
        }

        /// <summary>The page shows what its first button is about.</summary>
        private bool ShopShowsBike() => _shopTalk != ShopTalk.Swap || !OnBike();

        /// <summary>One of the shop's two buttons. False for a row that is not the shop's.</summary>
        private bool ActivateShop(GameManager gm, string id)
        {
            switch (id)
            {
                case MenuLayout.ShopYes:
                    if (_shopTalk == ShopTalk.Offer) Buy(gm);
                    else LeaveShop(gm, _shopTalk == ShopTalk.Bought || !OnBike() ? RideKind.SnowBike : RideKind.Snowboard);
                    return true;
                case MenuLayout.ShopNo:
                    LeaveShop(gm);
                    return true;
                default:
                    return false;
            }
        }

        private void Buy(GameManager gm)
        {
            if (!gm.BuySnowBike())
            {
                LeaveShop(gm);
                return;
            }
            PlayUi(SoundId.TillRing);
            PlayUi(SoundId.BikeBell);
            _shopTalk = ShopTalk.Bought;
            _selected = 0;
            RefreshShop();
            RefreshSelection();
            // The press that bought it must not also answer what to ride
            _inputLockedUntil = Time.unscaledTime + ReceiptInputDelay;
        }

        /// <summary>NOT NOW, KEEP THE BOARD, RIDE ON, Esc or (B): ride on, on what is ridden now.</summary>
        private void LeaveShop(GameManager gm)
        {
            LeaveShop(gm, OnBike() ? RideKind.SnowBike : RideKind.Snowboard);
        }

        private void LeaveShop(GameManager gm, RideKind ride)
        {
            // What is ridden from here is what the next run starts on too
            if (GearSettings.Ride != ride)
            {
                GearSettings.Ride = ride;
                GearSettings.Save();
            }
            if (RideSwitcher.Local != null)
            {
                if (RideSwitcher.Local.Ride != ride && ride == RideKind.SnowBike) PlayUi(SoundId.BikeBell);
                RideSwitcher.Local.Swap();
            }
            PlayUi(SoundId.UiPause);
            gm.ResumeGame();
        }

        #endregion

        #region RIDE

        private static bool IsBike(GearSlot slot) => slot == GearSlot.BikeFrame || slot == GearSlot.BikeSkis || slot == GearSlot.BikeSeat;

        private void RefreshTitleRide()
        {
            _views[Page.Title].SetText(MenuLayout.TitleRide, BikeShopText.TitleButton(Gear.ResolveRide(GearSettings.Ride, OwnsBike())));
        }

        private void RefreshRide()
        {
            UiView view = _views[Page.Ride];
            bool owned = OwnsBike();
            string what = MenuLayout.RideWhat + MenuLayout.ValueSuffix;
            view.SetText(what, SettingsText.Choice(BikeShopText.Name(GearSettings.Ride), true));
            view.SetTextColor(what, UiFactory.ToColor(owned || GearSettings.Ride != RideKind.SnowBike ? UiColors.White : UiColors.Warning));

            Color ink = UiFactory.ToColor(owned ? UiColors.White : UiColors.Dim);
            view.SetTextColor(MenuLayout.RideFrame, ink);
            view.SetTextColor(MenuLayout.RideSkis, ink);
            view.SetTextColor(MenuLayout.RideSeat, ink);
            RefreshChips(view);
            RefreshGearHint();
        }

        private void RefreshRideHint(string id)
        {
            GameManager gm = GameManager.Instance;
            bool owned = OwnsBike(), colours = IsRideColour(id);
            string line = string.Empty;
            if (id == MenuLayout.RideWhat) line = BikeShopText.RideHint(GearSettings.Ride, owned, gm != null ? gm.Progress.Purse : 0);
            else if (colours) line = owned ? GearText.ColourHint(SlotOfRide(id), true) : BikeShopText.ColoursWaitHint;
            SetGearLine(Page.Ride, MenuLayout.RideHint, line);

            bool bike = colours || GearSettings.Ride == RideKind.SnowBike;
            UiView view = _views[Page.Ride];
            view.SetText(MenuLayout.RideCaption, BikeShopText.Caption(bike, owned));
            view.SetTextColor(MenuLayout.RideCaption, UiFactory.ToColor(bike && !owned ? UiColors.Warning : UiColors.White));
        }

        private static bool IsRideColour(string id)
        {
            return id == MenuLayout.RideFrame || id == MenuLayout.RideSkis || id == MenuLayout.RideSeat;
        }

        private static GearSlot SlotOfRide(string id)
        {
            return id == MenuLayout.RideFrame ? GearSlot.BikeFrame : id == MenuLayout.RideSkis ? GearSlot.BikeSkis : GearSlot.BikeSeat;
        }

        /// <summary>The other ride. A bike not bought yet may be looked at (LeaveRide puts the board back).</summary>
        private void StepRide()
        {
            GearSettings.Ride = GearSettings.Ride == RideKind.SnowBike ? RideKind.Snowboard : RideKind.SnowBike;
            AfterSettingChanged();
            if (GearSettings.Ride == RideKind.SnowBike && OwnsBike()) PlayUi(SoundId.BikeBell);
        }

        private void LeaveRide()
        {
            if (!OwnsBike()) GearSettings.Ride = RideKind.Snowboard;
            Show(Page.Title, MenuLayout.TitleRide);
        }

        /// <summary>The colours are for a bike that has been bought: until then the line says so.</summary>
        private bool NoBikeYet()
        {
            if (OwnsBike()) return false;
            PlayUi(SoundId.UiBack);
            Note(BikeShopText.ColoursWaitHint, true);
            return true;
        }

        #endregion
    }
}
