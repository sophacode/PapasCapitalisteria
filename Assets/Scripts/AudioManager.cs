using System;
using System.Collections.Generic;
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
#endif
using UnityEngine;

public enum SoundEffect
{
    CardPickup,
    CorrectPlacement,
    IncorrectPlacement,
    TaskCompleted,
    TaskFailed
}

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Settings")]
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [SerializeField, Range(0f, 0.5f)] private float pitchVariation = 0.05f;
    [SerializeField, Min(1)] private int poolSize = 8;

    [Header("Audio Clips (in SoundEffect order)")]
    [SerializeField] private AudioClip[] clips;

    [Header("Looping Audio")]
    [SerializeField] private AudioClip backgroundMusicClip;
    [SerializeField, Range(0f, 1f)] private float backgroundMusicVolume = 0.5f;
    [SerializeField] private AudioClip taskWorkLoopClip;
    [SerializeField, Range(0f, 1f)] private float taskWorkLoopVolume = 1f;

    [Header("Dialogue Voice Clips")]
    [SerializeField] private AudioClip frogDialogueClip;
    [SerializeField] private AudioClip mouseDialogueClip;
    [SerializeField] private AudioClip hawkDialogueClip;

    private AudioSource[] pool;
    private AudioSource backgroundMusicSource;
    private AudioSource taskWorkLoopSource;
    private AudioSource[] dialogueVoiceSources;
    private readonly HashSet<int> activeTaskIds = new HashSet<int>();
    private int nextSource;
    private static bool missingInstanceWarningShown;
    private static readonly bool[] missingClipWarningsShown =
        new bool[Enum.GetValues(typeof(SoundEffect)).Length];

#if UNITY_EDITOR
    [ContextMenu("Load Clips")]
    private void LoadClips()
    {
        clips = Array.ConvertAll(
            new[] { "pickup", "place", "error", "taskcomplete", "taskincomplete" },
            LoadClipByName);
        backgroundMusicClip = LoadClipByName("bgm");
        taskWorkLoopClip = LoadClipByName("whiletasksgo");
        frogDialogueClip = LoadClipByName("frog");
        mouseDialogueClip = LoadClipByName("mouse");
        hawkDialogueClip = LoadClipByName("hawk");

        EditorUtility.SetDirty(this);
        if (PrefabUtility.IsPartOfPrefabInstance(this))
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(this);
        }
    }

    private AudioClip LoadClipByName(string clipName)
    {
        foreach (string guid in AssetDatabase.FindAssets(
                     clipName + " t:AudioClip",
                     new[] { "Assets/sounds" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.Equals(Path.GetFileNameWithoutExtension(path), clipName, StringComparison.OrdinalIgnoreCase))
            {
                return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
        }

        Debug.LogWarning($"AudioManager: could not find '{clipName}' in Assets/sounds.", this);
        return null;
    }
#endif

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        pool = new AudioSource[Mathf.Max(1, poolSize)];
        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = new GameObject($"AudioSource_{i}").AddComponent<AudioSource>();
            pool[i].transform.SetParent(transform);
            pool[i].playOnAwake = false;
        }

        backgroundMusicSource = CreateLoopingSource("BackgroundMusic", backgroundMusicClip, backgroundMusicVolume);
        taskWorkLoopSource = CreateLoopingSource("TaskWorkLoop", taskWorkLoopClip, taskWorkLoopVolume);
        dialogueVoiceSources = new[]
        {
            CreateLoopingSource("FrogDialogueVoice", frogDialogueClip, 1f, 1.5f),
            CreateLoopingSource("MouseDialogueVoice", mouseDialogueClip, 1f, 1.5f),
            CreateLoopingSource("HawkDialogueVoice", hawkDialogueClip, 1f, 1.5f)
        };

        ApplyVolumes();
        backgroundMusicSource?.Play();
    }

    private void OnValidate() => ApplyVolumes();

    private void ApplyVolumes()
    {
        float masterVolume = Mathf.Clamp01(volume);
        SetSourceVolume(pool, masterVolume);
        SetSourceVolume(backgroundMusicSource, masterVolume * backgroundMusicVolume);
        SetSourceVolume(taskWorkLoopSource, masterVolume * taskWorkLoopVolume);
        SetSourceVolume(dialogueVoiceSources, masterVolume);
    }

    private static void SetSourceVolume(AudioSource source, float sourceVolume)
    {
        if (source != null) source.volume = sourceVolume;
    }

    private static void SetSourceVolume(AudioSource[] sources, float sourceVolume)
    {
        if (sources == null) return;
        foreach (AudioSource source in sources) SetSourceVolume(source, sourceVolume);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void Play(SoundEffect effect)
    {
        if (Instance == null)
        {
            if (!missingInstanceWarningShown)
            {
                Debug.LogWarning("AudioManager: add an AudioManager to the active scene to play sound effects.");
                missingInstanceWarningShown = true;
            }

            return;
        }

        Instance.PlayInternal(effect);
    }

    public static void SetTaskWorkLoop(int taskId, bool isWorking)
    {
        if (Instance != null) Instance.SetTaskWorkLoopInternal(taskId, isWorking);
    }

    public static void PauseBackgroundMusic()
    {
        if (Instance != null) Instance.backgroundMusicSource?.Pause();
    }

    public static void ResumeBackgroundMusic()
    {
        if (Instance != null) Instance.backgroundMusicSource?.UnPause();
    }

    public static void PlayDialogueVoice(DialogueManager.Speaker speaker)
    {
        if (Instance != null) Instance.PlayDialogueVoiceInternal(speaker);
    }

    public static void StopDialogueVoice()
    {
        if (Instance != null) Instance.StopDialogueVoiceInternal();
    }

    private AudioSource CreateLoopingSource(string sourceName, AudioClip clip, float sourceVolume, float pitch = 1f)
    {
        if (clip == null)
        {
            Debug.LogWarning($"AudioManager: no clip assigned for {sourceName}. Use the Load Clips context menu.", this);
            return null;
        }

        AudioSource source = new GameObject(sourceName).AddComponent<AudioSource>();
        source.transform.SetParent(transform);
        source.clip = clip;
        source.loop = true;
        source.volume = sourceVolume;
        source.pitch = pitch;
        source.spatialBlend = 0f;
        source.playOnAwake = false;
        return source;
    }

    private void PlayDialogueVoiceInternal(DialogueManager.Speaker speaker)
    {
        if (dialogueVoiceSources == null) return;
        StopDialogueVoiceInternal();

        int sourceIndex = (int)speaker - 1;
        if (sourceIndex < 0 || sourceIndex >= dialogueVoiceSources.Length) return;

        AudioSource source = dialogueVoiceSources[sourceIndex];
        if (source == null) return;
        source.pitch = 3f + UnityEngine.Random.Range(-pitchVariation, pitchVariation);
        source.Play();
    }

    private void StopDialogueVoiceInternal()
    {
        if (dialogueVoiceSources == null) return;
        foreach (AudioSource source in dialogueVoiceSources)
        {
            if (source != null && source.isPlaying) source.Stop();
        }
    }

    private void SetTaskWorkLoopInternal(int taskId, bool isWorking)
    {
        bool changed = isWorking ? activeTaskIds.Add(taskId) : activeTaskIds.Remove(taskId);
        if (!changed || taskWorkLoopSource == null) return;

        if (activeTaskIds.Count == 0) taskWorkLoopSource.Stop();
        else if (!taskWorkLoopSource.isPlaying) taskWorkLoopSource.Play();
    }

    private void PlayInternal(SoundEffect effect)
    {
        int index = (int)effect;
        if (clips == null || index < 0 || index >= clips.Length || clips[index] == null)
        {
            if (index >= 0 && index < missingClipWarningsShown.Length && !missingClipWarningsShown[index])
            {
                Debug.LogWarning($"AudioManager: no audio clip assigned for {effect}. Use the Load Clips context menu.", this);
                missingClipWarningsShown[index] = true;
            }

            return;
        }

        AudioSource source = pool[nextSource];
        nextSource = (nextSource + 1) % pool.Length;
        source.volume = Mathf.Clamp01(volume);
        source.pitch = 1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation);
        source.spatialBlend = 0f;
        source.PlayOneShot(clips[index]);
    }
}
