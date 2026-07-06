namespace BlueForge.Models;

public class AudioPlotPoint
{
    public double NormalizedX { get; set; }
    public double NormalizedY { get; set; }
    public bool IsCommandSent { get; set; }
    public ulong CommandValue { get; set; }
}
