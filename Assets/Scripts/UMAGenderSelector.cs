using UnityEngine;
using UMA.CharacterSystem;

public class UMAGenderSelector : MonoBehaviour
{
    [SerializeField] private DynamicCharacterAvatar avatar;

    private void Awake()
    {
        if (avatar == null)
            avatar = GetComponent<DynamicCharacterAvatar>();
    }


    public void SelectFemale()
    {
        ChangeRace("Human Female 3.0");
    }

    public void SelectMale()
    {
        ChangeRace("Human Male 3.0");
    }

    //private void ChangeRace(string raceName)
    //{
    //    if (avatar == null)
    //    {
    //        Debug.LogError("[UMAGenderSelector] Avatar non assegnato.");
    //        return;
    //    }

    //    if (avatar.activeRace != null &&
    //        avatar.activeRace.name == raceName)
    //        return;

    //    if (!avatar.ChangeRace(raceName))
    //        Debug.LogError($"[UMAGenderSelector] Cambio razza fallito: {raceName}");
    //}


    private void ChangeRace(string raceName)
    {
        if (avatar == null)
        {
            Debug.LogError("[UMAGenderSelector] Avatar non assegnato!");
            return;
        }

        string currentRace = avatar.activeRace != null
            ? avatar.activeRace.name
            : "None";

        Debug.Log($"[UMAGenderSelector] Razza attuale: {currentRace}");
        Debug.Log($"[UMAGenderSelector] Razza richiesta: {raceName}");

        bool success = avatar.ChangeRace(raceName);

        Debug.Log($"[UMAGenderSelector] ChangeRace riuscito: {success}");

        if (!success)
            Debug.LogError($"[UMAGenderSelector] Impossibile selezionare {raceName}");
    }
}