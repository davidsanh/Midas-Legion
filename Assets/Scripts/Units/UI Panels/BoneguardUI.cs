using TMPro;
using UnityEngine;


public class BoneguardUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text attackText;
    [SerializeField] private TMP_Text defenseText;
    [SerializeField] private TMP_Text movementSpeedText;
    [SerializeField] private TMP_Text attackSpeedText;

    public void UpdateUI(Boneguard boneguard)
    {
        attackText.text = "" + boneguard.attack;
        defenseText.text = "" + boneguard.defense;
        movementSpeedText.text = "" + boneguard.movementSpeed;
        attackSpeedText.text = "" + boneguard.attackSpeed;
    }
}