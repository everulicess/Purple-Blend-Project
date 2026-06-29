using UnityEngine;
using Fusion;

public class BaseSpawner : NetworkBehaviour
{
    [SerializeField] private NetworkObject enemy;
    private NetworkObject spawnedEnemy;
    [SerializeField] private bool isSpawnRoom = false;
    public void SpawnEnemy()
    {
        if (isSpawnRoom) return;
        spawnedEnemy = Runner.Spawn(enemy, transform.position);
    }
}
