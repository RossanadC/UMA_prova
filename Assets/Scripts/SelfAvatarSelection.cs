using UnityEngine;

public static class SelfAvatarSelection
{
    public static string SelectedRace { get; set; }

    public static bool HasSelection =>
        !string.IsNullOrEmpty(SelectedRace);

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        SelectedRace = null;
    }
}