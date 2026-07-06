using System;

namespace BlueForge.Services;

public interface IAudioCaptureService
{
    event EventHandler<float> AudioLevelUpdated;
    void Start();
    void Stop();
    bool IsRecording { get; }
}
