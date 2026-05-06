// BoatPanelEvents.cs  (put on the Boat root)
using UnityEngine;

public class BoatPanelEvents : MonoBehaviour
{
    public GameplayUIButtons uiButtons; // optional; drag your HUD GameplayUIButtons here

    public void CloseBoat()
    {
        var target = uiButtons ? uiButtons : FindObjectOfType<GameplayUIButtons>(true);
        if (target != null) target.OnBoatCloseClicked();
    }

    public void OpenBoatInventory()
    {
        var target = uiButtons ? uiButtons : FindObjectOfType<GameplayUIButtons>(true);
        if (target != null) target.OnBoatClicked(); // opens with controls
    }

    public void OpenBoatInventoryFromSurvey()
    {
        var target = uiButtons ? uiButtons : FindObjectOfType<GameplayUIButtons>(true);
        if (target != null) target.OpenBoatToInventoryFromSurvey(); // opens w/o Throw/Close
    }
}
