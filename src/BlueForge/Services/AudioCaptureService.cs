using System;
using NAudio.Wave;

namespace BlueForge.Services;

public class AudioCaptureService : IAudioCaptureService, IDisposable
{
    private WaveInEvent? _waveIn;
    
    public event EventHandler<float>? AudioLevelUpdated;
    
    public bool IsRecording { get; private set; }

    public void Start()
    {
        if (IsRecording) return;
        
        try
        {
            _waveIn = new WaveInEvent();
            _waveIn.DeviceNumber = 0; // default mic
            _waveIn.WaveFormat = new WaveFormat(44100, 1); // mono
            _waveIn.BufferMilliseconds = 50; // update every 50ms
            
            _waveIn.DataAvailable += OnDataAvailable;
            _waveIn.StartRecording();
            IsRecording = true;
        }
        catch (Exception)
        {
            // Usually happens if no microphone is present
            IsRecording = false;
        }
    }

    public void Stop()
    {
        if (!IsRecording) return;
        
        _waveIn?.StopRecording();
        if (_waveIn != null)
        {
            _waveIn.DataAvailable -= OnDataAvailable;
            _waveIn.Dispose();
        }
        _waveIn = null;
        IsRecording = false;
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        float max = 0;
        for (int index = 0; index < e.BytesRecorded; index += 2)
        {
            short sample = (short)((e.Buffer[index + 1] << 8) | e.Buffer[index]);
            var sample32 = sample / 32768f;
            if (sample32 < 0) sample32 = -sample32;
            if (sample32 > max) max = sample32;
        }
        
        AudioLevelUpdated?.Invoke(this, max);
    }

    public void Dispose()
    {
        Stop();
    }
}
