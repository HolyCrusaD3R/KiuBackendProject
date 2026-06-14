namespace BackendProject.Models
{
    public class DiscoveryPayload
    {
        public string Nickname { get; set; } = string.Empty;
        public long Deadline { get; set; }
        public int TcpPort { get; set; }
        public string Uuid { get; set; } = string.Empty;
        public string InitiatorIp { get; set; } = string.Empty;

        public override string ToString()
        {
            return $"{ProtocolConstants.Discover}|{Nickname}|{Deadline}|{TcpPort}|{Uuid}\n";
        }

        public static DiscoveryPayload? Parse(string message, string ip)
        {
            var parts = message.Trim().Split('|');
            if (parts.Length == 5 && parts[0] == ProtocolConstants.Discover)
            {
                return new DiscoveryPayload
                {
                    Nickname = parts[1],
                    Deadline = long.Parse(parts[2]),
                    TcpPort = int.Parse(parts[3]),
                    Uuid = parts[4],
                    InitiatorIp = ip
                };
            }
            return null;
        }
    }
}
