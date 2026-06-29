using UnityEngine;
using UnityEngine.AI;
using Fusion;
[RequireComponent(
    typeof(NetworkMecanimAnimator)
    )]
public class BaseEnemy : NetworkBehaviour
{
    private Player[] targets = new Player[9];
    private Player target;
    private NavMeshAgent agent;
    private bool inRange = false;
    private CombatController combatController;
    private Animator anim;
    
    [SerializeField] private float speed;
    [SerializeField] private float acceleration;
    [SerializeField] private float stoppingDistance;

    [SerializeField] private float attackMaxTime;
    private float attackTimer;
    private bool canAttack = true;
    [SerializeField] private CharacterEffectsScrObj effects;
    private AudioSource _audioSource;

    private bool _wasAttacking;
    private bool _wasMoving;
    private AudioSource audioSource
    {
        get
        {
            if (_audioSource == null)
                _audioSource = GetComponent<AudioSource>();
            return _audioSource;
        }
    }
    public override void Spawned()
    {
        agent = gameObject.GetComponent<NavMeshAgent>();
        agent.enabled = true;
        combatController = gameObject.GetComponent<CombatController>();
        attackTimer = attackMaxTime;
        anim = gameObject.GetComponent<Animator>();
        agent.speed = speed;
        agent.acceleration = acceleration;
        agent.stoppingDistance = stoppingDistance;
    }
    public override void FixedUpdateNetwork()
    {
        if (attackTimer > 0f && !canAttack)
        {
            attackTimer -= Runner.DeltaTime;
        } else if (attackTimer <= 0f && !canAttack)
        {
            attackTimer = 0f;
            canAttack = true;
        }
        bool attacking = false;
        bool moving = false;

        if (target)
        {
            agent.destination = target.gameObject.transform.position;
            if (inRange && canAttack)
            {
                attackTimer = attackMaxTime;
                canAttack = false;
                attacking = true;
            }
            else
            {
                Vector3 targetLookAt = new Vector3(target.gameObject.transform.position.x, this.transform.position.y, target.gameObject.transform.position.z);
                transform.LookAt(targetLookAt);
                moving = true;
            }
        }

        // Only call SetBool when the value actually changes
        if (attacking != _wasAttacking)
        {
            anim.SetBool("Attacking", attacking);
            _wasAttacking = attacking;
        }
        if (moving != _wasMoving)
        {
            anim.SetBool("Moving", moving);
            _wasMoving = moving;
        }
    }

    public void InRangeSetter(bool set)
    {
        inRange = set;
    }

    public void TargetSetter(Collider[] set)
    {
        if (set[0] != null)
        {
            Player[] playerTargets = new Player[9];
            for (int i = 0; i < set.Length; i++)
            {
                if (set[i] != null)
                {
                    playerTargets[i] = set[i].GetComponent<Player>();
                }
            }
            targets = playerTargets;
            target = targets[0];
        } else target = null;
    }

    //Sound
    public void PlayFootstepSound()
    {
        audioSource.PlayOneShot(effects.Footsteps_Sound);
    }
}
