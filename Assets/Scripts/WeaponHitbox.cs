using UnityEngine;

public class WeaponHitbox : MonoBehaviour
{
    private Collider hitboxCollider;

    private Unit owner;

    private bool canDamage;


    private void Awake()
    {
        hitboxCollider = GetComponent<Collider>();
        hitboxCollider.enabled = false;

        owner = GetComponentInParent<Unit>();
    }


    public void EnableHitbox()
    {
        canDamage = true;
        hitboxCollider.enabled = true;
    }


    public void DisableHitbox()
    {
        canDamage = false;
        hitboxCollider.enabled = false;
    }


    private void OnTriggerEnter(Collider other)
    {
        if (!canDamage)
            return;


        Unit target = other.GetComponentInParent<Unit>();

        if (target == null)
            return;


        if (target == owner)
            return;


        target.TakeDamage(owner.attack);


        DisableHitbox();
    }
}