using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Fusion;
using UnityEngine.UI;
using TMPro;
public class Health : NetworkBehaviour, IDamageable
{
    [Header("Health User Interface")]
    //UI
    [SerializeField] GameObject HealthInGameUI;
    [SerializeField] GameObject HealthHUDUI;
    [SerializeField] GameObject DeadUI;
    TextMeshProUGUI respawnTimer;
    [SerializeField] Image[] fillImages;

    [Header("change detectors")]
    //change Detector
    private ChangeDetector _changes;
    [Networked] float HealthPoints { get; set; }
    [Networked] public bool isDead { get; set; }

    const float reviveTime = 5f;
    [Networked]float currentReviveTime { get; set; }
    [SerializeField] float maxHealthPoints = 100;

    bool isInitialized;
    bool isPlayer;

    [SerializeField] GameObject model;
    private AudioSource _audioSource;

    private AudioSource audioSource
    {
        get
        {
            if (_audioSource == null)
                _audioSource = GetComponent<AudioSource>();
            return _audioSource;
        }
    }
    [SerializeField] private CharacterEffectsScrObj effects;
    public override void Spawned()
    {
        if (isPlayer)
            _respawnText = DeadUI.GetComponentInChildren<TextMeshProUGUI>();
        _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
        HealthPoints = maxHealthPoints;
        isDead = false;
        isPlayer = this.TryGetComponent(out Player _player);
        isInitialized = true;

        HealthUIHandle();
        UpdateHealthBar();
    }
    void UpdateHealthBar()
    {
        foreach (Image image in fillImages)
        {
            image.fillAmount = (float)(HealthPoints) / (float)(maxHealthPoints);
        }
    }
    private bool _cachedIsDead;
    private bool _cachedHasAuthority;

    private void Update()
    {
        HealthInGameUI.transform.rotation = Quaternion.Euler(30, 45, 0);

        bool currentIsDead = isDead;
        bool currentAuthority = HasInputAuthority;

        if (currentIsDead != _cachedIsDead || currentAuthority != _cachedHasAuthority)
        {
            _cachedIsDead = currentIsDead;
            _cachedHasAuthority = currentAuthority;
            HealthUIHandle();
        }
    }

    private void HealthUIHandle()
    {
        if (isPlayer)
        {
            if (Player.Local)
            {
                DeadUI.SetActive(HasInputAuthority && currentReviveTime > 0);
                HealthHUDUI.SetActive(HasInputAuthority);
                HealthInGameUI.SetActive(!HasInputAuthority);
            }
            else
            {
                HealthHUDUI.SetActive(false);
                HealthInGameUI.SetActive(true);
            }
        }
        else
        {
            HealthInGameUI.SetActive(true);
        }
    }
    private TextMeshProUGUI _respawnText;
    private int _lastDisplayedTime = -1;
    public override void FixedUpdateNetwork()
    {
        if (!isPlayer) return;
        if (currentReviveTime >= 0)
        {
            int roundedTime = Mathf.CeilToInt(currentReviveTime);
            if (roundedTime != _lastDisplayedTime)
            {
                _lastDisplayedTime = roundedTime;
                _respawnText.text = $"Respawn in:\n{roundedTime}";
            }
            currentReviveTime -= Runner.DeltaTime;
            if (currentReviveTime < 0)
                isDead = false;
        }
    }
    public override void Render()
    {
        foreach (var change in _changes.DetectChanges(this, out var previousBuffer, out var currentBuffer))
        {
            switch (change)
            {
                case nameof(HealthPoints):
                    var floatReader = GetPropertyReader<float>(nameof(HealthPoints));
                    var (previousFloat, currentFloat) = floatReader.Read(previousBuffer, currentBuffer);
                    OnHealthChanged(previousFloat, currentFloat);
                    break;
                case nameof(isDead):
                    var boolReader = GetPropertyReader<bool>(nameof(isDead));
                    var (previousBool, currentBool) = boolReader.Read(previousBuffer, currentBuffer);
                    OnBoolChanged(previousBool, currentBool);
                    ;break;
            }
        }
    }
     void OnBoolChanged(bool oldValue, bool value)
    {
        if (value)
            OnDeath();
        else if (!value && oldValue)
            OnRevive();
    }
    private void OnDeath()
    {
        if(!isPlayer)
        {
            model.GetComponentInParent<BaseEnemy>().enabled = false;
            Runner.Despawn(this.gameObject.GetComponent<NetworkObject>());
        }
        else
        {
            currentReviveTime = reviveTime;

        }
        audioSource.PlayOneShot(effects.Death_Sound);
        HealthInGameUI.SetActive(false);
        model.SetActive(false);

    }

    private void OnRevive()
    {
        if (isPlayer)
        {
            model.GetComponentInParent<Player>().enabled = true;
            HealthPoints = maxHealthPoints;
            UpdateHealthBar();
        }
        else
        {
            model.GetComponentInParent<BaseEnemy>().enabled = true;
        }
        HealthInGameUI.SetActive(true);
        model.SetActive(true);
    }
    void OnHealthChanged(float oldValue, float value)
    {
        UpdateHealthBar();
        if (value < oldValue)
            OnHPReduced();
    }
    public void OnTakeDamage(float pDamage)
    {
        if (HealthPoints <= 0) 
            return;

        if (pDamage > HealthPoints)
            pDamage = HealthPoints;
        HealthPoints -= pDamage;

        
    }
    public void OnHPReduced()
    {
        if (!isInitialized) 
            return;
        audioSource.PlayOneShot(effects.Damaged_Sound);

        if (HealthPoints <= 0)
        {
            isDead = true;
        }
    }
    private void OnHPIncreased()
    {

    }
    
}
