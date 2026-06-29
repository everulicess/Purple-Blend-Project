using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using Fusion;

public class SoundManager : MonoBehaviour
{
    [SerializeField] Sound[] sounds;

    static readonly Dictionary<SoundName, AudioClip> SoundDictionary = new();
    [SerializeField] private int poolSize = 15;
    static NetworkRunner _Runner;
    public static SoundManager instance;
    AudioSource audioSource;
    private static Queue<AudioSource> _audioPool = new();
    private static List<AudioSource> _activeSources = new();
    private void Start()
    {
        audioSource= GetComponent<AudioSource>();
        SoundDictionary.Clear();
        foreach (Sound s in sounds)
        {
            SoundDictionary.Add(s.Name, s.SoundToPlay);
        }
        instance = this;
        if (_Runner == null)
        {
            _Runner = FindObjectOfType<NetworkRunner>();
        }
        InitializePool();
    }
    private void InitializePool()
    {
        _audioPool.Clear();
        _activeSources.Clear();

        for (int i = 0; i < poolSize; i++)
        {
            AudioSource source = CreatePooledSource();
            _audioPool.Enqueue(source);
        }
    }
    private AudioSource CreatePooledSource()
    {
        GameObject obj = new GameObject("PooledAudio");
        obj.transform.SetParent(transform);
        AudioSource source = obj.AddComponent<AudioSource>();
        obj.SetActive(false);
        return source;
    }
    private void Update()
    {
        for (int i = _activeSources.Count - 1; i >= 0; i--)
        {
            if (!_activeSources[i].isPlaying)
            {
                AudioSource source = _activeSources[i];
    _activeSources.RemoveAt(i);
                source.gameObject.SetActive(false);
                _audioPool.Enqueue(source);
            }
        }
    }
    public static void PlaySoundAtPoint(AudioClip clip, Vector3 position)
    {
        if (clip == null) return;
        if (instance == null) return;

        AudioSource source;

        if (_audioPool.Count > 0)
        {
            source = _audioPool.Dequeue();
        }
        else
        {
            // pool is exhausted — expand it
            Debug.LogWarning("Audio pool exhausted, expanding.");
            source = instance.CreatePooledSource();
        }

        source.transform.position = position;
        source.clip = clip;
        source.gameObject.SetActive(true);
        source.Play();

        _activeSources.Add(source);
    }

    [Rpc(sources: RpcSources.All, targets: RpcTargets.StateAuthority, Channel = RpcChannel.Unreliable)]
    public static void RPC_PlaySound(SoundName pName, Vector3 pPosition, RpcInfo info = default)
    {
        RPC_ServerToClient_PlaySound(pName, pPosition, info.Source);
    }
    [Rpc(sources: RpcSources.StateAuthority, targets: RpcTargets.All, Channel = RpcChannel.Unreliable)]
    public static void RPC_ServerToClient_PlaySound(SoundName pName, Vector3 pPosition, PlayerRef messageSource)
    {
        //Debug.LogError($"sound name {pName}, at position {pPosition}");

        //if (SoundDictionary.TryGetValue(pName, out AudioClip sound))
        //{
        //    if (messageSource == _Runner.LocalPlayer)
        //    {
        //        AudioSource.PlayClipAtPoint(sound, pPosition);
        //    }
        //    else
        //    {
        //        AudioSource.PlayClipAtPoint(sound, pPosition);
        //    }
        //}
        if (SoundDictionary.TryGetValue(pName, out AudioClip sound))
            PlaySoundAtPoint(sound, pPosition);

    }
}

[Serializable]
public class Sound
{
    public SoundName Name;
    public AudioClip SoundToPlay;
}

public enum SoundName
{
    MuleAttack1,
    MuleAttack2,
    MuleAttack3,
    MuleStep,
    MuleDeath,
    MuleHurt,
    SirenHurt,
    SirenAttack,
    SirenDeath,
    SirenStep,
    BoomstickHurt,
    BoomstickDeath,
    BoomstickFlintlock,
    BoomstickStep,
    BoomstickSword,
    GruntAttack1,
    GruntAttack2,
    GruntAttack3,
    GruntDeath,
    GruntHurt1,
    GruntHurt2,
    GruntHurt3,
    GruntStep,
    JuggernautAttack,
    JuggernautHurt,
    JuggernautDeath,
    JuggernautStep,
    RangedGruntAttack,
    Ambient,
    Drip,
    CoinsPickup,
    RelicPickup,
    LootDelivered
}
