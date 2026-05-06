using System;
using UnityEngine;

public class EnemyHealth : DamageableTarget
{
    private EnemyWaveController ownerWave;
    private Action<EnemyHealth> onDeath;

    public void SetOwnerWave(EnemyWaveController wave)
    {
        ownerWave = wave;
    }

    public void SetDeathCallback(Action<EnemyHealth> callback)
    {
        onDeath = callback;
    }

    protected override void HandleDeath()
    {
        onDeath?.Invoke(this);

        if (ownerWave != null)
        {
            ownerWave.NotifyEnemyDestroyed(this);
        }

        Destroy(gameObject);
    }
}