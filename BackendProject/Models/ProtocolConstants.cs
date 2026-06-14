namespace BackendProject.Models
{
    public static class ProtocolConstants
    {
        public const string Discover = "LNCP-DISCOVER";
        public const string Handshake = "LNCP-HANDSHAKE";
        public const string Response = "LNCP-RESPONSE";
        public const string Msg = "LNCP-MSG";
        public const string Ack = "LNCP-ACK";
        public const string Close = "LNCP-CLOSE";

        public const string Accept = "ACCEPT";
        public const string Reject = "REJECT";

        public const int BroadcastPort = 15000; // Fixed port for UDP discovery
    }
}
