using System.Net;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Input;

namespace WindowsIPCalculator;

public partial class MainWindow : Window
{
    private string _copyText = "";
    private bool _updatingPrefix = false;
    private sealed record SubnetRow(string Network, string FirstHost, string LastHost, string Broadcast);
    public MainWindow()
    {
        InitializeComponent();
        for (int i = 0; i <= 32; i++) PrefixBox.Items.Add($"/{i}");
        PrefixBox.SelectedIndex = 24;
        Calculate();
    }

    private static uint ToUInt(IPAddress ip) => BitConverter.ToUInt32(ip.GetAddressBytes().Reverse().ToArray());
    private static string ToIp(uint value) => new IPAddress(BitConverter.GetBytes(value).Reverse().ToArray()).ToString();
    private static string MaskText(uint mask) => ToIp(mask);

    private void Calculate_Click(object sender, RoutedEventArgs e) => Calculate();
    private void AddressBox_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) Calculate(); }

    private void Calculate()
    {
        try
        {
            var input = AddressBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(input)) throw new FormatException("Please enter an IPv4 address.");
            string[] parts = input.Split('/');
            if (!IPAddress.TryParse(parts[0], out var parsed) || parsed.AddressFamily != AddressFamily.InterNetwork)
                throw new FormatException("Invalid IPv4 address. Example: 192.168.1.10/24");
            int prefix = parts.Length > 1
                ? (int.TryParse(parts[1], out var p) ? p : -1)
                : PrefixBox.SelectedIndex;
            if (parts.Length > 2 || prefix < 0 || prefix > 32) throw new FormatException("CIDR prefix must be between /0 and /32.");
            _updatingPrefix = true;
            PrefixBox.SelectedIndex = prefix;
            _updatingPrefix = false;

            uint ip = ToUInt(parsed);
            uint mask = prefix == 0 ? 0u : uint.MaxValue << (32 - prefix);
            uint network = ip & mask;
            uint broadcast = network | ~mask;
            ulong total = 1UL << (32 - prefix);
            ulong usable = prefix >= 31 ? total : total - 2;
            string first = prefix >= 31 ? ToIp(network) : ToIp(network + 1);
            string last = prefix >= 31 ? ToIp(broadcast) : ToIp(broadcast - 1);
            string wildcard = ToIp(~mask);
            byte firstOctet = parsed.GetAddressBytes()[0];
            string ipClass = firstOctet < 128 ? "A" : firstOctet < 192 ? "B" : firstOctet < 224 ? "C" : firstOctet < 240 ? "D (Multicast)" : "E (Experimental)";
            string ipType = IPAddress.IsLoopback(parsed) ? "Loopback" :
                firstOctet == 10 || (firstOctet == 172 && parsed.GetAddressBytes()[1] >= 16 && parsed.GetAddressBytes()[1] <= 31) ||
                (firstOctet == 192 && parsed.GetAddressBytes()[1] == 168) ? "Private" :
                firstOctet == 169 && parsed.GetAddressBytes()[1] == 254 ? "Link-local" : "Public / Other";

            NetworkValue.Text = ToIp(network);
            BroadcastValue.Text = ToIp(broadcast);
            MaskValue.Text = MaskText(mask);
            FirstValue.Text = first;
            LastValue.Text = last;
            HostsValue.Text = usable.ToString("N0");
            CidrValue.Text = $"/{prefix}";
            WildcardValue.Text = wildcard;
            ClassValue.Text = ipClass;
            TypeValue.Text = ipType;
            TotalValue.Text = total.ToString("N0");
            InputValue.Text = parsed.ToString();

            // Show the next 10 network blocks that use the same prefix.
            var nextNetworks = new List<SubnetRow>();
            ulong nextNetwork = (ulong)network + total;
            const ulong addressSpace = 1UL << 32;
            for (int i = 0; i < 10 && nextNetwork < addressSpace; i++)
            {
                uint rowNetwork = (uint)nextNetwork;
                uint rowBroadcast = (uint)(nextNetwork + total - 1);
                string rowFirst = prefix >= 31 ? ToIp(rowNetwork) : ToIp(rowNetwork + 1);
                string rowLast = prefix >= 31 ? ToIp(rowBroadcast) : ToIp(rowBroadcast - 1);
                nextNetworks.Add(new SubnetRow(
                    $"{ToIp(rowNetwork)}/{prefix}",
                    rowFirst,
                    rowLast,
                    ToIp(rowBroadcast)));
                nextNetwork += total;
            }
            NetworkTable.ItemsSource = nextNetworks;

            StatusText.Text = $"Calculation complete  •  {prefix}/32 prefix bits  •  {total:N0} total addresses";
            _copyText = $"IP Calculator Results\nInput IP: {parsed}/{prefix}\nNetwork: {ToIp(network)}\nBroadcast: {ToIp(broadcast)}\nSubnet Mask: {MaskText(mask)}\nWildcard Mask: {wildcard}\nFirst Usable: {first}\nLast Usable: {last}\nTotal Addresses: {total:N0}\nUsable Hosts: {usable:N0}\nIP Class: {ipClass}\nIP Type: {ipType}";
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
            MessageBox.Show(ex.Message, "Invalid IP address", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void PrefixBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _updatingPrefix || PrefixBox.SelectedIndex < 0) return;
        string address = AddressBox.Text.Trim();
        int slash = address.IndexOf('/');
        string ipPart = slash >= 0 ? address.Substring(0, slash) : address;
        AddressBox.Text = ipPart + "/" + PrefixBox.SelectedIndex;
        Calculate();
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        AddressBox.Text = "192.168.1.10/24";
        PrefixBox.SelectedIndex = 24;
        Calculate();
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_copyText))
        {
            Clipboard.SetText(_copyText);
            StatusText.Text = "Results copied to clipboard.";
        }
    }
}