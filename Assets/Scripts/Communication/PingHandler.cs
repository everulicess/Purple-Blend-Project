using Fusion;

public class PingHandler : NetworkBehaviour
{
    float destroyingTime;
    NetworkObject ThisObject;

    private void Awake()
    {
        Init();
    }
    public override void Spawned()
    {
        ThisObject = GetComponent<NetworkObject>();
    }
    public void Init()
    {
        destroyingTime = 1.5f;
    }
    public override void FixedUpdateNetwork()
    {
        destroyingTime -= Runner.DeltaTime; // tick on the simulation
        if (destroyingTime < 0)
        {
            Runner.Despawn(ThisObject);
        }
    }
}
