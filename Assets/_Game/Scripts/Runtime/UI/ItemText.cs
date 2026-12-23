using NightCourier.Core;

namespace NightCourier.UI
{
    /// <summary>Card text for items and garage upgrades in English (also the localization key), and their icons.</summary>
    public static class ItemText
    {
        public static string Name(ItemKind item) => item switch
        {
            ItemKind.Headlight => "Headlight",
            ItemKind.SpokeCards => "Spoke Cards",
            ItemKind.Bell => "Bell",
            ItemKind.ChainWhip => "Chain Whip",
            ItemKind.TyreSpikes => "Tyre Spikes",
            ItemKind.PannierDrone => "Pannier Drone",
            ItemKind.BigBasket => "Big Basket",
            ItemKind.GearRatio => "Gear Ratio",
            ItemKind.Helmet => "Helmet",
            ItemKind.LighterFrame => "Lighter Frame",
            ItemKind.BetterBrakes => "Better Brakes",
            ItemKind.EnergyGel => "Energy Gel",
            _ => item.ToString(),
        };

        /// <summary>The evolved weapon's name, for the EVOLVE card.</summary>
        public static string EvolvedName(ItemKind item) => item switch
        {
            ItemKind.Headlight => "High Beam",
            ItemKind.Bell => "Thunder Bell",
            ItemKind.SpokeCards => "Wheel of Blades",
            ItemKind.TyreSpikes => "Burning Trail",
            _ => Name(item),
        };

        public static bool IsWeapon(ItemKind item) => item <= ItemKind.PannierDrone;

        /// <summary>Sprite name of an item's icon; an evolved weapon has its own.</summary>
        public static string Icon(ItemKind item, bool evolved = false) => item switch
        {
            ItemKind.Headlight => evolved ? "icon_high_beam" : "icon_headlight",
            ItemKind.SpokeCards => evolved ? "icon_wheel_of_blades" : "icon_spoke_cards",
            ItemKind.Bell => evolved ? "icon_thunder_bell" : "icon_bell",
            ItemKind.ChainWhip => "icon_chain_whip",
            ItemKind.TyreSpikes => evolved ? "icon_burning_trail" : "icon_tyre_spikes",
            ItemKind.PannierDrone => "icon_pannier_drone",
            ItemKind.BigBasket => "icon_big_basket",
            ItemKind.GearRatio => "icon_gear_ratio",
            ItemKind.Helmet => "icon_helmet",
            ItemKind.LighterFrame => "icon_lighter_frame",
            ItemKind.BetterBrakes => "icon_better_brakes",
            _ => "icon_energy_gel",
        };

        /// <summary>"name: effect" of a garage upgrade.</summary>
        public static string Upgrade(GarageUpgrade upgrade) => upgrade switch
        {
            GarageUpgrade.MaxHp => "Sturdier frame: +10 HP",
            GarageUpgrade.XpGain => "Courier app: +10% XP",
            GarageUpgrade.StartSpeed => "Better gears: +0.2 cruise",
            _ => "Spare map: 1 card reroll a ride",
        };

        public static string UpgradeIcon(GarageUpgrade upgrade) => upgrade switch
        {
            GarageUpgrade.MaxHp => "icon_up_hp",
            GarageUpgrade.XpGain => "icon_up_xp",
            GarageUpgrade.StartSpeed => "icon_up_speed",
            _ => "icon_up_reroll",
        };

        public static string Line(ItemKind item) => item switch
        {
            ItemKind.Headlight => "Burns drones ahead. Wider and hotter.",
            ItemKind.SpokeCards => "Blades orbit the bike. One more blade.",
            ItemKind.Bell => "A shockwave that knocks drones back.",
            ItemKind.ChainWhip => "Lashes the side you turn toward.",
            ItemKind.TyreSpikes => "Leaves a burning trail. Longer at speed.",
            ItemKind.PannierDrone => "Your own drone fires homing shots.",
            ItemKind.BigBasket => "Pulls parcels in from 25% further.",
            ItemKind.GearRatio => "Weapons recharge 8% faster.",
            ItemKind.Helmet => "Drone hits hurt 8% less.",
            ItemKind.LighterFrame => "6% faster top and cruise speed.",
            ItemKind.BetterBrakes => "Keep the speed bonus while braking.",
            ItemKind.EnergyGel => "Regain 0.4 HP a second.",
            _ => "",
        };
    }
}
