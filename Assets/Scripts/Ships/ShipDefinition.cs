using UnityEngine;

[CreateAssetMenu(fileName = "ShipDef", menuName = "AlterEgo/Ship Definition")]
public class ShipDefinition : ScriptableObject
{
    public int shipId;
    public string shipName = "Unknown Ship";
    [TextArea] public string description;
    public Color shipColor = Color.white;
    public PlayerWeaponManager.WeaponType defaultWeapon = PlayerWeaponManager.WeaponType.Projectile;
    public SkillChoice defaultSkill = SkillChoice.EmpPulse;
}
