namespace ServiceLib.Handler.Fmt;

/// <summary>
/// EasyTier share URI (the line unit of DMP easytier subscriptions):
/// easytier://&lt;network-secret&gt;@&lt;peer-host&gt;:&lt;listen-port&gt;
///   ?name=&lt;network-name&gt;&amp;address=&lt;virtual-ip/prefix&gt;&amp;hostname=&lt;device-name&gt;#&lt;remark&gt;
/// The network secret travels in userinfo (like a password), the peer endpoint is
/// the Hub access address, and query carries the network identity + interface address.
/// </summary>
public class EasytierFmt : BaseFmt
{
    public static ProfileItem? Resolve(string str, out string msg)
    {
        msg = ResUI.ConfigurationFormatIncorrect;

        ProfileItem item = new()
        {
            ConfigType = EConfigType.EasyTier
        };

        var url = Utils.TryUri(str);
        if (url == null)
        {
            return null;
        }

        item.Address = url.IdnHost;
        var port = 0;
        try
        {
            port = url.Port;
        }
        catch (InvalidOperationException)
        {
            port = -1;
        }
        item.Port = port is > 0 and <= 65535 ? port : 11010;
        item.Remarks = url.GetComponents(UriComponents.Fragment, UriFormat.Unescaped);
        item.Password = Utils.UrlDecode(url.UserInfo);

        var query = Utils.ParseQueryString(url.Query);
        var ifaceAddress = GetQueryDecoded(query, "address");
        if (ifaceAddress.IsNullOrEmpty())
        {
            ifaceAddress = GetQueryDecoded(query, "ip");
        }

        item.SetProtocolExtra(item.GetProtocolExtra() with
        {
            EtNetworkName = GetQueryDecoded(query, "name"),
            EtInterfaceAddress = ifaceAddress,
            EtHostname = GetQueryDecoded(query, "hostname"),
            EtExitNode = GetQueryDecoded(query, "exit") == "1",
            EtDisableP2p = GetQueryDecoded(query, "disable_p2p") == "1",
            EtLatencyFirst = GetQueryDecoded(query, "latency_first") == "1",
            EtMtu = int.TryParse(GetQueryDecoded(query, "mtu"), out var etMtu) && etMtu > 0 ? etMtu : null,
            EtHubVirtualIP = GetQueryDecoded(query, "hub"),
            EtTcpPorts = GetQueryDecoded(query, "tcp"),
            EtUdpPorts = GetQueryDecoded(query, "udp"),
        });

        if (item.Password.IsNullOrEmpty() || item.Address.IsNullOrEmpty())
        {
            return null;
        }

        msg = string.Empty;
        return item;
    }

    public static string? ToUri(ProfileItem? item)
    {
        if (item == null)
        {
            return null;
        }

        var remark = string.Empty;
        if (item.Remarks.IsNotEmpty())
        {
            remark = "#" + Utils.UrlEncode(item.Remarks);
        }

        var protoExtra = item.GetProtocolExtra();
        var dicQuery = new Dictionary<string, string>();
        if (!protoExtra.EtNetworkName.IsNullOrEmpty())
        {
            dicQuery.Add("name", Utils.UrlEncode(protoExtra.EtNetworkName));
        }
        if (!protoExtra.EtInterfaceAddress.IsNullOrEmpty())
        {
            dicQuery.Add("address", Utils.UrlEncode(protoExtra.EtInterfaceAddress));
        }
        if (!protoExtra.EtHostname.IsNullOrEmpty())
        {
            dicQuery.Add("hostname", Utils.UrlEncode(protoExtra.EtHostname));
        }
        if (protoExtra.EtExitNode)
        {
            dicQuery.Add("exit", "1");
        }
        if (protoExtra.EtDisableP2p)
        {
            dicQuery.Add("disable_p2p", "1");
        }
        if (protoExtra.EtLatencyFirst)
        {
            dicQuery.Add("latency_first", "1");
        }
        if (protoExtra.EtMtu is > 0)
        {
            dicQuery.Add("mtu", protoExtra.EtMtu.Value.ToString());
        }
        if (!protoExtra.EtHubVirtualIP.IsNullOrEmpty())
        {
            dicQuery.Add("hub", Utils.UrlEncode(protoExtra.EtHubVirtualIP));
        }
        if (!protoExtra.EtTcpPorts.IsNullOrEmpty())
        {
            dicQuery.Add("tcp", Utils.UrlEncode(protoExtra.EtTcpPorts));
        }
        if (!protoExtra.EtUdpPorts.IsNullOrEmpty())
        {
            dicQuery.Add("udp", Utils.UrlEncode(protoExtra.EtUdpPorts));
        }
        return ToUri(EConfigType.EasyTier, item.Address, item.Port, item.Password, dicQuery, remark);
    }
}
