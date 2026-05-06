using UnityEngine;

[System.Serializable]
public class EnemyAttackInfo
{
    public string attackName = "Enemy Attack";
    public int damage = 1;
    public bool isParryable = false;
    public bool ignoreDashInvulnerability = false;
}