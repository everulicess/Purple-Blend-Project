using UnityEngine;
using Fusion;
using TMPro;
using System.Collections;

[RequireComponent(
    typeof(NetworkCharacterController),
    typeof(AudioSource),
    typeof(Collector)
    )]
public class Player : NetworkBehaviour, IPlayerLeft
{
    public static Player Local { get; set; }
    public static Camera PlayerCamera { get; set; }

    [Header("Sounds")]
    [SerializeField] private CharacterEffectsScrObj effects;
    AudioSource m_AudioSource;

    [SerializeField] private float turnSpeed = 360f;
    [SerializeField] CharacterStatsScrObj Character;
    [SerializeField] private Transform camTarget;
    [SerializeField] private GameObject escapeMenu;

    public static Vector3 m_MousePosition;

    private NetworkCharacterController m_CharacterController;
    private Animator anim;
    private CombatController m_CombatController;
    InGameMenu m_InGameMenu;

    [SerializeField] private float attackLength = 1.6f;
    private float attackTime = 0f;
    private readonly Quaternion skew = Quaternion.Euler(0, 45, 0);

    [SerializeField] GameObject cam;
    GameObject localCamera;

    private bool isAttacking = false;
    public bool canEndGame;
    [Networked] private bool endGame { get; set; }

    Collector m_Collector;
    Health m_Health;
    Vector3 forward;
    bool isCarrying = false;

    private MapManager _mapManager;

    public bool IsAttacking
    {
        get { return isAttacking; }
        set
        {
            isAttacking = value;
            if (isAttacking) attackTime = attackLength;
            anim.SetBool("Attacking", isAttacking);
        }
    }

    [Header("Dodge variables")]
    bool isDodging = false;
    bool canDodge = true;

    // replaced with networked timers
    [Networked] private float _dodgeBoostTimer { get; set; }
    [Networked] private float _dodgeStopTimer { get; set; }
    [Networked] private float _dodgeCooldownTimer { get; set; }

    private const float DodgeBoostDuration = 0.5f;
    private const float DodgeStopDuration = 0.2f;
    private const float DodgeCooldown = 3f;

    [SerializeField] TextMeshProUGUI counterText;
    GameObject endCanvas;

    public override void Spawned()
    {
        if (Object.HasInputAuthority)
        {
            Local = this;
            localCamera = Instantiate(cam);
            localCamera.GetComponent<LocalCamera>().SetTarget(camTarget);
            PlayerCamera = localCamera.GetComponentInChildren<Camera>();

            endCanvas = GameObject.FindGameObjectWithTag("EndCanvas");
            if (endCanvas == null)
                Debug.LogError("EndCanvas not found. Make sure it exists in the scene and has the correct tag.");
            else
                endCanvas.SetActive(false);
        }

        m_InGameMenu = GetComponentInChildren<InGameMenu>();
        m_CharacterController = GetComponent<NetworkCharacterController>();
        m_CharacterController.maxSpeed = Character.MovementStats.MovementSpeed;
        anim = GetComponent<Animator>();
        m_Collector = GetComponent<Collector>();
        m_Health = GetComponent<Health>();
        m_CombatController = GetComponent<CombatController>();
        m_AudioSource = GetComponent<AudioSource>();
        _mapManager = FindObjectOfType<MapManager>();
        _mapManager.RegisterPlayer(this);
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        _mapManager?.UnregisterPlayer(this);
    }

    [Networked] bool stopGoing { get; set; } = false;

    public override void FixedUpdateNetwork()
    {
        if (!Player.Local) return;
        if (stopGoing) return;

        if (endGame)
        {
            if (endCanvas != null) endCanvas.SetActive(true);
            localCamera.SetActive(false);
            gameObject.SetActive(false);
            stopGoing = true;
        }

        HandleDeath();
        Falling();

        if (m_Health.isDead) return;

        if (IsAttacking && attackTime > 0)
        {
            attackTime -= Runner.DeltaTime;
            if (attackTime <= 0 && !isDodging) IsAttacking = false;
        }

        if (!GetInput(out NetworkInputData data) && !Runner.IsForward) return;

        KnockBackHandler(data);

        if (m_CombatController.ranged)
            m_CombatController.attackArea.transform.position = data.pointToLookAt;

        if (data.buttons.IsSet(MyButtons.AttackButton) && !IsAttacking && !isDodging)
        {
            IsAttacking = true;
            FaceTo(data);
        }

        if (data.buttons.IsSet(MyButtons.SpecialButton) && !IsAttacking && !isDodging)
        {
            anim.SetBool("Special", true);
            IsAttacking = true;
            m_CombatController.special = true;
            FaceTo(data);
        }

        m_InGameMenu.SetMenuInteraction(data.buttons.IsSet(MyButtons.MenuButton));

        WalkAnim();
        HandleDodge(data);

        m_Collector.SetInteractionBool(data.buttons.IsSet(MyButtons.InteractButton));
        isCarrying = m_Collector.GetCarryingBool();
        anim.SetBool("isCarrying", isCarrying);

        m_CharacterController.Move(forward);
        anim.SetBool("Moving", m_CharacterController.Velocity != Vector3.zero);

        if (data.buttons.IsSet(MyButtons.TestingButtonQ))
            m_Health.OnTakeDamage(10);

        if (canEndGame && data.buttons.IsSet(MyButtons.InteractButton))
            EndGameCountdown();
    }

    private void Update()
    {
        UpdateDodgeUI();
    }

    private void HandleDodge(NetworkInputData data)
    {
        if (data.buttons.IsSet(MyButtons.DodgeButton) && !isDodging && canDodge)
            StartDodge();

        if (isDodging)
        {
            if (_dodgeBoostTimer > 0f)
            {
                _dodgeBoostTimer -= Runner.DeltaTime;

                if (_dodgeBoostTimer <= 0f)
                {
                    m_CharacterController.acceleration = 0f;
                    m_CharacterController.maxSpeed = 0f;
                    _dodgeStopTimer = DodgeStopDuration;
                }
            }
            else if (_dodgeStopTimer > 0f)
            {
                _dodgeStopTimer -= Runner.DeltaTime;

                if (_dodgeStopTimer <= 0f)
                    EndDodge();
            }
        }

        if (_dodgeCooldownTimer > 0f)
            _dodgeCooldownTimer -= Runner.DeltaTime;
    }

    private void StartDodge()
    {
        anim.SetTrigger("Dash");
        isDodging = true;
        canDodge = false;
        _dodgeBoostTimer = DodgeBoostDuration;
        _dodgeCooldownTimer = DodgeCooldown;
        m_CharacterController.acceleration *= 2f;
        m_CharacterController.maxSpeed *= 2f;
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            Quaternion.LookRotation(forward, Vector3.up),
            turnSpeed * 90f
        );
    }

    private void EndDodge()
    {
        isDodging = false;
        canDodge = false;
        m_CharacterController.acceleration = Character.MovementStats.MovementSpeed;
        m_CharacterController.maxSpeed = Character.MovementStats.MovementSpeed;
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            Quaternion.LookRotation(forward, Vector3.up),
            turnSpeed * 90f
        );
    }

    private void UpdateDodgeUI()
    {
        if (_dodgeCooldownTimer > 0f)
        {
            counterText.text = _dodgeCooldownTimer.ToString("0.0");
        }
        else
        {
            counterText.text = "0";
            canDodge = true;
        }
    }

    private void HandleDeath()
    {
        if (m_Health.isDead)
            m_CharacterController.Teleport(new Vector3(0, 1.5f, 0));
    }

    private void Falling()
    {
        if (transform.position.y <= -7f)
            m_Health.OnTakeDamage(100);
    }

    private void WalkAnim()
    {
        if (m_CharacterController.Velocity == Vector3.zero)
        {
            anim.SetFloat("MoveX", 0);
            anim.SetFloat("MoveY", 0);
        }
        else
        {
            float angle = Vector3.SignedAngle(transform.forward, m_CharacterController.Velocity, Vector3.up) * 0.0174532925199f;
            float ratio = m_CharacterController.Velocity.magnitude / m_CharacterController.maxSpeed;
            anim.SetFloat("MoveX", Mathf.Sin(angle) * ratio);
            anim.SetFloat("MoveY", Mathf.Cos(angle) * ratio);
        }
    }

    public void PlayFootstepSound()
    {
        m_AudioSource.PlayOneShot(effects.Footsteps_Sound);
    }

    private void KnockBackHandler(NetworkInputData data)
    {
        if (data.movementInput != Vector3.zero && !isDodging)
        {
            forward = skew * data.movementInput;
            if (!IsAttacking)
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    Quaternion.LookRotation(forward, Vector3.up),
                    turnSpeed * Runner.DeltaTime
                );
            forward.Normalize();
        }
        else if (!isDodging)
        {
            forward = Vector3.zero;
        }
    }

    private void FaceTo(NetworkInputData _data)
    {
        if (Player.Local == null) return;
        Vector3 relativePos = new(_data.pointToLookAt.x - transform.position.x, 0f, _data.pointToLookAt.z - transform.position.z);
        Quaternion lookRotation = Quaternion.LookRotation(relativePos, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Runner.DeltaTime * 90);
    }

    public void OnRespawn()
    {
        m_CharacterController.Teleport(new Vector3(0f, 1f, 0f));
    }

    public void PlayerLeft(PlayerRef player)
    {
        if (player == Object.InputAuthority)
            Runner.Despawn(Object);
    }

    public void OpenMenu()
    {
        escapeMenu.gameObject.SetActive(!escapeMenu.activeInHierarchy);
    }

    private void EndGameCountdown()
    {
        _mapManager.canStartCountdown = true;
    }

    public void ChangeCamera()
    {
        endGame = true;
    }
}
