using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using ImproveGame.Common.ModPlayers;
using ImproveGame.Content.Items.ItemContainer;
using ImproveGame.UI.ItemContainer;

namespace AEBeyondDimensions;

internal static class ImproveGamePickup
{
    private const byte Banner = 1, Potion = 2;

    internal static bool CanAccept(Player player, Item item) =>
        ModLoader.HasMod("ImproveGame") && CanAcceptLoaded(player, item);

    [JITWhenModsEnabled("ImproveGame")]
    private static bool CanAcceptLoaded(Player player, Item item) =>
        player.TryGetModPlayer<ImprovePlayer>(out var improve) &&
        (HasRoom(improve.BannerChest, item, 500) || HasRoom(improve.PotionBag, item, 200));

    [JITWhenModsEnabled("ImproveGame")]
    private static bool HasRoom(IItemContainer container, Item item, int slots)
    {
        if (container?.AutoStorage != true || !container.MeetEntryCriteria(item)) return false;
        if (HasFreeSlot(container, slots)) return true;
        foreach (var stored in container.ItemContainer)
            if (!stored.IsAir && stored.type == item.type && stored.stack < stored.maxStack && ItemLoader.CanStack(stored, item))
                return true;
        return false;
    }

    [JITWhenModsEnabled("ImproveGame")]
    private static bool HasFreeSlot(IItemContainer container, int slots)
    {
        int occupied = container.ItemContainer.Count;
        if (occupied < slots) return true;
        foreach (var stored in container.ItemContainer)
            if (stored.IsAir && --occupied < slots) return true;
        return false;
    }

    internal static byte GetCapacity(Player player, HashSet<(int Type, int Prefix)> partial)
    {
        partial.Clear();
        return ModLoader.HasMod("ImproveGame") ? GetCapacityLoaded(player, partial) : (byte)0;
    }

    [JITWhenModsEnabled("ImproveGame")]
    private static byte GetCapacityLoaded(Player player, HashSet<(int Type, int Prefix)> partial)
    {
        if (!player.TryGetModPlayer<ImprovePlayer>(out var improve)) return 0;
        byte banner = ReadCapacity(improve.BannerChest, 500, Banner, partial);
        byte potion = ReadCapacity(improve.PotionBag, 200, Potion, partial);
        return (byte)(banner | potion);
    }

    [JITWhenModsEnabled("ImproveGame")]
    private static byte ReadCapacity(IItemContainer container, int slots, byte flag, HashSet<(int Type, int Prefix)> partial)
    {
        if (container?.AutoStorage != true) return 0;
        if (HasFreeSlot(container, slots)) return flag;
        foreach (var stored in container.ItemContainer)
            if (!stored.IsAir && stored.stack < stored.maxStack && container.MeetEntryCriteria(stored))
                partial.Add((stored.type, stored.prefix));
        return 0;
    }

    internal static bool MatchesEnabled(byte flags, Item item) =>
        flags != 0 && ModLoader.HasMod("ImproveGame") && MatchesEnabledLoaded(flags, item);

    [JITWhenModsEnabled("ImproveGame")]
    private static bool MatchesEnabledLoaded(byte flags, Item item) =>
        ((flags & Banner) != 0 && ModContent.GetInstance<BannerChest>().MeetEntryCriteria(item)) ||
        ((flags & Potion) != 0 && ModContent.GetInstance<PotionBag>().MeetEntryCriteria(item));

    // Direct deliveries bypass the native OnPickup chain.
    [JITWhenModsEnabled("ImproveGame")]
    internal static void Store(Player player, Item item)
    {
        if (!player.TryGetModPlayer<ImprovePlayer>(out var improve)) return;
        StoreIn(improve.BannerChest, item);
        if (!item.IsAir) StoreIn(improve.PotionBag, item);
    }

    [JITWhenModsEnabled("ImproveGame")]
    private static void StoreIn(IItemContainer container, Item item)
    {
        if (container?.AutoStorage != true || !container.MeetEntryCriteria(item)) return;
        var before = item.Clone();
        container.ItemIntoContainer(item);
        if (before.stack > item.stack)
            PopupText.NewText(PopupTextContext.ItemPickupToVoidContainer, before, before.stack - item.stack);
    }
}
