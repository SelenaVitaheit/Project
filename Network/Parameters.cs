using System;

namespace Project;

public enum ProtocolType { TCP, UDP }

public class Parameters
{
    public string IpAddress { get; set; } = "127.0.0.1";
    public int Port { get; set; }
    public ProtocolType Protocol { get; set; }

    public int MinPackets { get; set; }
    public int MaxPackets { get; set; }

    public int MinDelay { get; set; }
    public int MaxDelay { get; set; }

    public int MinPayload { get; set; }
    public int MaxPayload { get; set; }
}