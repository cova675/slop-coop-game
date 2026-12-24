using Godot;

namespace Raylib_cs;

public readonly record struct Sound(AudioStreamPlayer? Player);
public struct Music
{
    internal AudioStreamPlayer? Player;
    public bool Looping;
}
public sealed class AudioStream(AudioStreamPlayer player, AudioStreamGenerator generator)
{
    internal AudioStreamPlayer Player { get; } = player;
    internal AudioStreamGenerator Generator { get; } = generator;
    internal Vector2[] Scratch { get; set; } = [];
    internal float Pan { get; set; } = .5f;
}
public static partial class Raylib
{
    static int streamFrames = 640;
    public static void InitAudioDevice() { }
    public static void CloseAudioDevice() { }
    public static bool IsAudioDeviceReady() => IsInstanceReady();
    public static void SetAudioStreamBufferSizeDefault(int frames) => streamFrames = Math.Max(1, frames);
    static float Decibels(float gain) => gain <= 0 ? -100 : Mathf.LinearToDb(gain);
    static AudioStreamPlayer NewPlayer(Godot.AudioStream stream, int polyphony = 1)
    {
        var player = new AudioStreamPlayer { Stream = stream, MaxPolyphony = polyphony };
        host.AddChild(player);
        return player;
    }
    public static Sound LoadSound(string path)
    {
        var stream = AudioStreamWav.LoadFromFile(path);
        return new Sound(stream == null ? null : NewPlayer(stream, 4));
    }
    public static bool IsSoundValid(Sound sound) => sound.Player != null;
    public static void SetSoundPitch(Sound sound, float pitch)
    {
        if (sound.Player != null)
            sound.Player.PitchScale = pitch;
    }
    public static void SetSoundVolume(Sound sound, float volume)
    {
        if (sound.Player != null)
            sound.Player.VolumeDb = Decibels(volume);
    }
    public static void PlaySound(Sound sound) => sound.Player?.Play();
    public static void UnloadSound(Sound sound) => sound.Player?.QueueFree();
    public static Music LoadMusicStream(string path)
    {
        var stream = AudioStreamWav.LoadFromFile(path);
        return new Music { Player = stream == null ? null : NewPlayer(stream) };
    }
    public static bool IsMusicValid(Music music) => music.Player != null;
    public static void SetMusicVolume(Music music, float volume)
    {
        if (music.Player != null)
            music.Player.VolumeDb = Decibels(volume);
    }
    public static void PlayMusicStream(Music music)
    {
        if (music.Player?.Stream is AudioStreamWav wave)
        {
            wave.LoopMode = music.Looping ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled;
            if (music.Looping)
                wave.LoopEnd = (int)(wave.GetLength() * wave.MixRate);
            music.Player.Play();
        }
    }
    public static void UpdateMusicStream(Music music) { }
    public static void UnloadMusicStream(Music music) => music.Player?.QueueFree();
    public static AudioStream LoadAudioStream(int rate, int bits, int channels)
    {
        var generator = new AudioStreamGenerator { MixRate = rate, BufferLength = .16f };
        return new AudioStream(NewPlayer(generator), generator);
    }
    public static void PlayAudioStream(AudioStream stream) => stream.Player.Play();
    public static void SetAudioStreamVolume(AudioStream stream, float volume) => stream.Player.VolumeDb = Decibels(volume);
    public static void SetAudioStreamPan(AudioStream stream, float pan) => stream.Pan = Math.Clamp(pan, 0, 1);
    public static bool IsAudioStreamProcessed(AudioStream stream) =>
        stream.Player.GetStreamPlayback() is AudioStreamGeneratorPlayback playback && playback.GetFramesAvailable() >= streamFrames;
    public static unsafe void UpdateAudioStream(AudioStream stream, void* data, int frames)
    {
        if (stream.Player.GetStreamPlayback() is not AudioStreamGeneratorPlayback playback || playback.GetFramesAvailable() < frames)
            return;
        if (stream.Scratch.Length != frames)
            stream.Scratch = new Vector2[frames];
        var pcm = new ReadOnlySpan<short>(data, frames);
        float left = MathF.Min(1, (1-stream.Pan)*2), right = MathF.Min(1, stream.Pan*2);
        for (int i = 0; i < frames; i++)
        {
            float sample = pcm[i] / 32768f;
            stream.Scratch[i] = new Vector2(sample*left, sample*right);
        }
        playback.PushBuffer(stream.Scratch);
    }
    public static void UnloadAudioStream(AudioStream stream) => stream.Player.QueueFree();
}
