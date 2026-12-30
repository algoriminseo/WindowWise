namespace WindowWise.Services;

internal static class WindowWiseEndpoints
{
    public static readonly Uri Account = new("https://drop.datbl.com/me");
    public static readonly Uri Signaling = new("wss://drop.datbl.com/signal");
    public static readonly Uri TurnCredentials = new("https://drop.datbl.com/turn-credentials");
}
