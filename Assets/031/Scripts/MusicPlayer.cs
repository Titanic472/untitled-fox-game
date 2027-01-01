using System;
using UnityEngine;

namespace Game031
{
    [DisallowMultipleComponent]
    public sealed class MusicPlayer : MonoBehaviour
    {
        [SerializeField] private MusicTrack defaultTrack;
        [SerializeField, Range(0, 1)] private float volume = 0.7f;
        internal float UserVolume { get; private set; }
        private float sceneVolume = 1f;
        [SerializeField, Min(0), Tooltip("Duration of track changes, fade-in and fade-out. Zero disables fades.")]
        private float fadeSeconds = 1f;
#if UNITY_EDITOR
        [Header("Loop preview (Play Mode only)")]
        [SerializeField] private bool testLoop;
        [SerializeField, Min(0.1f)] private float secondsEachSide = 3f;
        private double previewEnd;
#endif

        private AudioSource[] sources = new AudioSource[2];
        private AudioSource[] outgoing = new AudioSource[2];
        private AudioClip outgoingCopy;
        private double fadeStart;
        private float fadeDuration, gain, outgoingGain;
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
            UserVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(AudioSettingsMenu.MusicKey, volume));
            CreateSources(sources);
            CreateSources(outgoing);
            if (defaultTrack) ChangeMusic(defaultTrack);
        }

        internal void RestoreMenuMusic()
        {
            if (defaultTrack) ChangeMusic(defaultTrack);
            SetMusicVolume(1f);
        }

        private void CreateSources(AudioSource[] pair)
        {
            for (int i = 0; i < pair.Length; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
                source.volume = UserVolume;
                pair[i] = source;
            }
        }

        public void ChangeMusic(MusicTrack track)
        {
            if (track && track == CurrentTrack && IsPlaying) return;
            if (!track || !track.TryGetLoop(out int start, out int end))
            {
                Debug.LogWarning("Music: missing clip or invalid loop points.", track);
                return;
            }

            FadeOut(Duration);
            if (originalClip != track.clip || loopStart != start || loopEnd != end)
            {
                if (outgoingGain > 0) outgoingCopy = smoothedClip;
                else if (smoothedClip) Destroy(smoothedClip);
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
            if (outgoingCopy) Destroy(outgoingCopy);
            if (smoothedClip) Destroy(smoothedClip);
        }

        public void PlayMusic()
        {
            if (!CurrentTrack) return;
            FadeOut(Duration);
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
            Begin(0, Duration);
        }

        public void SetMusicFadeSeconds(float seconds) => fadeSeconds = Mathf.Max(0, seconds);

        private float Duration
        {
            get
            {
#if UNITY_EDITOR
                if (testLoop || previewEnd > 0) return 0;
#endif
                return fadeSeconds;
            }
        }

        private void ClearOutgoing()
        {
            foreach (var source in outgoing)
            {
                source.Stop();
                source.clip = null;
            }
            if (outgoingCopy) Destroy(outgoingCopy);
            outgoingCopy = null;
            outgoingGain = 0;
        }

        private void FadeOut(float duration)
        {
            if (!IsPlaying) return;

            ClearOutgoing();
            if (duration > 0 && gain > 0)
            {
                // Keep both scheduled voices alive if a fade straddles a loop boundary.
                (sources, outgoing) = (outgoing, sources);
                outgoingGain = gain;
                foreach (var source in sources)
                {
                    source.clip = outgoing[0].clip;
                    source.loop = nativeLoop;
                }
                fadeStart = AudioSettings.dspTime;
                fadeDuration = duration;
            }
            StopCurrent();
        }

        private void StopCurrent()
        {
#if UNITY_EDITOR
            previewEnd = 0;
#endif
            foreach (var source in sources) source.Stop();
            IsPlaying = IsPaused = false;
            gain = 0;
        }

        public void StopMusic()
        {
            FadeOut(Duration);
            IsPaused = false;
            if (Duration <= 0) ClearOutgoing();
        }

        public void PauseMusic()
        {
            if (!IsPlaying) return;
            pausedSample = SampleAt(AudioSettings.dspTime + (gain > 0 ? Duration : 0));
            FadeOut(Duration);
            IsPaused = true;
        }

        public void ResumeMusic()
        {
            if (!IsPaused) return;
            if (outgoingGain > 0)
            {
                pausedSample = SampleAt(Math.Min(AudioSettings.dspTime, fadeStart + fadeDuration));
                ClearOutgoing();
            }
#if UNITY_EDITOR
            if (IsPaused && testLoop)
            {
                StartTrack();
                return;
            }
#endif
            if (IsPaused) Begin(pausedSample, Duration);
        }

        public void SetMusicVolume(float value)
        {
            sceneVolume = Mathf.Clamp01(value);
            UpdateFade();
        }

        internal void SetUserVolume(float value)
        {
            UserVolume = Mathf.Clamp01(value);
            UpdateFade();
        }

        private void UpdateFade()
        {
            float t = fadeDuration <= 0 ? 1f :
                Mathf.SmoothStep(0, 1, (float)(AudioSettings.dspTime - fadeStart) / fadeDuration);
            gain = IsPlaying ? t : 0;
            float level = UserVolume * sceneVolume;
            foreach (var source in sources) source.volume = level * gain;
            if (outgoingGain <= 0) return;
            foreach (var source in outgoing) source.volume = level * outgoingGain * (1 - t);
            if (t >= 1) ClearOutgoing();
        }

        private int SampleAt(double time)
        {
            long sample = firstSample + (long)(Math.Max(0, time - startTime) * CurrentTrack.clip.frequency);
            return sample < loopEnd ? (int)sample : loopStart + (int)((sample - loopEnd) % (loopEnd - loopStart));
        }

        private void Begin(int sample, float duration = 0)
        {
            IsPaused = false;
            IsPlaying = true;
            firstSample = sample;
            active = 0;
            startTime = AudioSettings.dspTime + 0.05;
            fadeStart = startTime;
            fadeDuration = duration;
            UpdateFade();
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
            if (outgoingGain > 0 || (IsPlaying && gain < 1)) UpdateFade();
#if UNITY_EDITOR
            if (IsPlaying && (testLoop != (previewEnd > 0) ||
                              (testLoop && AudioSettings.dspTime >= previewEnd)))
            {
                // Re-read edited loop points for every audition.
                StopCurrent();
                ClearOutgoing();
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
                StopCurrent();
                Begin(sample);
                return;
            }
            boundary += loopDuration;
            QueueLoop(sources[active]);
            active = 1 - active;
        }
    }
}
