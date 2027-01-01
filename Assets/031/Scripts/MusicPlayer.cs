using System;
using UnityEngine;

namespace Game031
{
    [DisallowMultipleComponent]
    public sealed class MusicPlayer : MonoBehaviour
    {
        [SerializeField] private MusicTrack defaultTrack;
        [SerializeField, Range(0, 1)] private float volume = 0.7f;
#if UNITY_EDITOR
        [Header("Loop preview (Play Mode only)")]
        [SerializeField] private bool testLoop;
        [SerializeField, Min(0.1f)] private float secondsEachSide = 3f;
        private double previewEnd;
#endif

        private readonly AudioSource[] sources = new AudioSource[2];
        private int loopStart, loopEnd, firstSample, pausedSample, active;
        private double startTime, boundary, loopDuration;
        private bool nativeLoop;
        private AudioClip smoothedClip;
        private AudioClip originalClip;
        public MusicTrack CurrentTrack { get; private set; }
        public bool IsPlaying { get; private set; }
        public bool IsPaused { get; private set; }

        private void Awake()
        {
            for (int i = 0; i < sources.Length; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
                source.volume = volume;
                sources[i] = source;
            }
            if (defaultTrack) ChangeMusic(defaultTrack);
        }

        public void ChangeMusic(MusicTrack track)
        {
            if (track && track == CurrentTrack && IsPlaying) return;
            if (!track || !track.TryGetLoop(out int start, out int end))
            {
                Debug.LogWarning("Music: missing clip or invalid loop points.", track);
                return;
            }

            StopMusic();
            if (originalClip != track.clip || loopStart != start || loopEnd != end)
            {
                if (smoothedClip) Destroy(smoothedClip);
                originalClip = track.clip;
                smoothedClip = SmoothLoopEnd(originalClip, start, end);
            }
            CurrentTrack = track;
            loopStart = start;
            loopEnd = end;
            loopDuration = (end - start) / (double)track.clip.frequency;
            nativeLoop = start == 0 && end == track.clip.samples;
            foreach (var source in sources)
            {
                source.clip = smoothedClip ? smoothedClip : track.clip;
                source.loop = nativeLoop;
            }
            StartTrack();
        }

        // Blend into the audio immediately BEFORE the restart, so neither beat moves.
        // Work on a private copy: the imported clip may also be used by other sources.
        private static AudioClip SmoothLoopEnd(AudioClip clip, int start, int end)
        {
            int frames = Math.Min(clip.frequency / 100, Math.Min(start, end - start));
            if (frames < 2 || clip.loadType != AudioClipLoadType.DecompressOnLoad)
                return null;

            int channels = clip.channels;
            int length = Math.Min(clip.samples, end + frames);
            var data = new float[length * channels];
            if (!clip.GetData(data, 0)) return null;

            for (int i = 0; i < frames; i++)
            {
                float mix = Mathf.SmoothStep(0f, 1f, i / (frames - 1f));
                int tail = (end - frames + i) * channels;
                int lead = (start - frames + i) * channels;
                for (int c = 0; c < channels; c++)
                    data[tail + c] = Mathf.Lerp(data[tail + c], data[lead + c], mix);
            }
            // Supply continuous samples beyond the cut for output resampling.
            Array.Copy(data, start * channels, data, end * channels, (length - end) * channels);
            var result = AudioClip.Create(clip.name + " (loop)", length, channels, clip.frequency, false);
            if (result.SetData(data, 0)) return result;
            Destroy(result);
            return null;
        }

        private void OnDestroy()
        {
            if (smoothedClip) Destroy(smoothedClip);
        }

        public void PlayMusic()
        {
            if (!CurrentTrack) return;
            StopMusic();
            StartTrack();
        }

        private void StartTrack()
        {
#if UNITY_EDITOR
            if (testLoop)
            {
                int count = Mathf.Clamp(Mathf.RoundToInt(secondsEachSide * CurrentTrack.clip.frequency),
                    1, loopEnd - loopStart);
                Begin(loopEnd - count);
                previewEnd = boundary + count / (double)CurrentTrack.clip.frequency;
                sources[nativeLoop ? 0 : 1].SetScheduledEndTime(previewEnd);
                return;
            }
#endif
            Begin(0);
        }

        public void StopMusic()
        {
#if UNITY_EDITOR
            previewEnd = 0;
#endif
            foreach (var source in sources) source.Stop();
            IsPlaying = IsPaused = false;
        }

        public void PauseMusic()
        {
            if (!IsPlaying) return;
            // Cancel both scheduled voices; leaving the queued one alive would restart the loop.
            pausedSample = SampleAt(AudioSettings.dspTime);
            StopMusic();
            IsPaused = true;
        }

        public void ResumeMusic()
        {
#if UNITY_EDITOR
            if (IsPaused && testLoop)
            {
                StartTrack();
                return;
            }
#endif
            if (IsPaused) Begin(pausedSample);
        }

        public void SetMusicVolume(float value)
        {
            volume = Mathf.Clamp01(value);
            foreach (var source in sources) source.volume = volume;
        }

        private int SampleAt(double time)
        {
            long sample = firstSample + (long)(Math.Max(0, time - startTime) * sources[0].clip.frequency);
            return sample < loopEnd ? (int)sample : loopStart + (int)((sample - loopEnd) % (loopEnd - loopStart));
        }

        private void Begin(int sample)
        {
            IsPaused = false;
            IsPlaying = true;
            firstSample = sample;
            active = 0;
            startTime = AudioSettings.dspTime + 0.05;
            boundary = startTime + (loopEnd - sample) / (double)sources[0].clip.frequency;
            sources[0].timeSamples = sample;
            sources[0].PlayScheduled(startTime);
            if (nativeLoop) return;
            sources[0].SetScheduledEndTime(boundary);
            QueueLoop(sources[1]);
        }

        private void QueueLoop(AudioSource source)
        {
            source.timeSamples = loopStart;
            source.PlayScheduled(boundary);
            source.SetScheduledEndTime(boundary + loopDuration);
        }

        private void Update()
        {
#if UNITY_EDITOR
            if (IsPlaying && (testLoop != (previewEnd > 0) ||
                              (testLoop && AudioSettings.dspTime >= previewEnd)))
            {
                // Re-read edited loop points for every audition.
                StopMusic();
                ChangeMusic(CurrentTrack);
                return;
            }
            if (previewEnd > 0) return;
#endif
            if (!IsPlaying || nativeLoop) return;
            double now = AudioSettings.dspTime;
            if (now < boundary) return;
            // A long scene load may have outlasted even the queued loop.
            if (now >= boundary + loopDuration)
            {
                int sample = SampleAt(now);
                StopMusic();
                Begin(sample);
                return;
            }
            boundary += loopDuration;
            QueueLoop(sources[active]);
            active = 1 - active;
        }
    }
}
