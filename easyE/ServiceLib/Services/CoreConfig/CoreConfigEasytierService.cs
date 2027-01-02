using System.Text;

namespace ServiceLib.Services.CoreConfig;

/// <summary>
/// Generates the easytier-core client toml for an EasyTier node.
/// TUN mode is easytier's own TUN device: when the context has TUN enabled the
/// generated config uses no_tun=false (needs admin/root, handled by the core
/// launcher elevation path); otherwise easytier runs in user-space proxy mode.
/// </summary>
public class CoreConfigEasytierService(CoreConfigContext context)
{
    private static readonly string _tag = "CoreConfigEasytierService";
    private readonly ProfileItem _node = context.Node;

    public RetResult GenerateClientConfigContent()
    {
        var ret = new RetResult();
        try
        {
            if (_node == null || !_node.IsValid())
            {
                ret.Msg = ResUI.CheckServerSettings;
                return ret;
            }

            var extra = _node.GetProtocolExtra();
            var secret = _node.Password?.TrimEx() ?? string.Empty;
            var networkName = extra.EtNetworkName?.TrimEx() ?? string.Empty;
            var ifaceAddress = extra.EtInterfaceAddress?.TrimEx() ?? string.Empty;
            var hostname = extra.EtHostname?.TrimEx();
            if (hostname.IsNullOrEmpty())
            {
                hostname = _node.Remarks;
            }
            if (secret.IsNullOrEmpty() || networkName.IsNullOrEmpty() || ifaceAddress.IsNullOrEmpty())
            {
                ret.Msg = ResUI.CheckServerSettings;
                return ret;
            }

            var peerHost = _node.Address.TrimEx();
            if (peerHost.Contains(':') && !peerHost.StartsWith('['))
            {
                peerHost = $"[{peerHost}]";
            }
            var peerUri = $"udp://{peerHost}:{_node.Port}";

            var sb = new StringBuilder();
            sb.AppendLine($"hostname = {TomlString(hostname)}");
            sb.AppendLine($"ipv4 = {TomlString(ifaceAddress)}");
            // Client nodes only dial out to the hub; inbound listeners are unnecessary
            // and collide with any other easytier-core on the machine (default port 11010).
            sb.AppendLine("listeners = []");
            sb.AppendLine();
            sb.AppendLine("[network_identity]");
            sb.AppendLine($"network_name = {TomlString(networkName)}");
            sb.AppendLine($"network_secret = {TomlString(secret)}");
            sb.AppendLine();
            sb.AppendLine("[[peer]]");
            sb.AppendLine($"uri = {TomlString(peerUri)}");
            sb.AppendLine();
            sb.AppendLine("[flags]");
            sb.AppendLine($"no_tun = {(context.IsTunEnabled ? "false" : "true")}");
            // In TUN mode the peer sockets must bind to the physical device,
            // otherwise packets to the hub can be captured by the TUN device.
            sb.AppendLine($"bind_device = {(context.IsTunEnabled ? "true" : "false")}");
            if (extra.EtDisableP2p)
            {
                sb.AppendLine("disable_p2p = true");
            }
            if (extra.EtLatencyFirst)
            {
                sb.AppendLine("latency_first = true");
            }
            if (extra.EtMtu is > 0)
            {
                sb.AppendLine($"mtu = {extra.EtMtu.Value}");
            }
            // Proxy-group nodes double as the hub's exit node for server downloads.
            if (extra.EtExitNode)
            {
                sb.AppendLine("enable_exit_node = true");
            }
            // DMP device mode: the hub roster authenticates us by this node's own
            // per-device secret (Password) over the Noise handshake, so secure_mode
            // must be on (stock easytier would use the legacy plain handshake).
            sb.AppendLine();
            sb.AppendLine("[secure_mode]");
            sb.AppendLine("enabled = true");

            ret.Msg = ResUI.InitialConfiguration;
            ret.Success = true;
            ret.Data = sb.ToString();
            return ret;
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
            ret.Msg = ResUI.FailedGenDefaultConfiguration;
            return ret;
        }
    }

    private static string TomlString(string? value)
    {
        var escaped = (value ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"");
        return $"\"{escaped}\"";
    }
}
