using UnityEngine;

[CreateAssetMenu(menuName = "Midas Legion/Unit Data")]
public class UnitData : ScriptableObject
{
    public string unitName;
    public string description;

    public Sprite portrait;

    public int level = 1;
    public int cost = 2;

    public int damage;
    public int health;
    public float attackSpeed;
    public float moveSpeed;
    public float range;
}