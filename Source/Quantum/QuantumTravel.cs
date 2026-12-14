using SubworldLibrary;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AEBeyondDimensions;

[ExtendsFromMod("SubworldLibrary")]
[JITWhenModsEnabled("SubworldLibrary")]
public sealed class QuantumTravel : ModSystem, ICopyWorldData
{
    private const string Key = "!AEBeyondDimensions.QuantumTrip";
    public void CopyMainWorldData()
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
            SubworldSystem.CopyWorldData(Key, SingleTerminal.Depart());
    }

    public void ReadCopiedMainWorldData()
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
            SingleTerminal.Arrive(SubworldSystem.ReadCopiedWorldData<string>(Key), SubworldSystem.Current != null);
    }
}
