using System.Net.NetworkInformation;

namespace Translator.Infrastructure.Ag;

// Calisir durumda ve varsayilan agi (gateway) olan bir ag karti var mi?
// NetworkInterface.GetIsNetworkAvailable() yetmiyor: Docker/WSL/Hyper-V'nin sanal kartlari Wi-Fi kapaliyken de
// "Up" gorunur; ama bunlarin varsayilan agi yoktur. Wi-Fi/Ethernet kapaninca gateway'li kart kalmaz.
internal sealed class SistemAgDurumu : IAgDurumu
{
    public bool BagliMi() => NetworkInterface.GetAllNetworkInterfaces().Any(kart =>
        kart.OperationalStatus == OperationalStatus.Up
        && kart.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
        && kart.GetIPProperties().GatewayAddresses.Any(g =>
            !g.Address.Equals(System.Net.IPAddress.Any) && !g.Address.Equals(System.Net.IPAddress.IPv6Any)));
}
