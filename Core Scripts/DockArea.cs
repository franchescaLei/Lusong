// DockArea.cs
using UnityEngine;

public class DockArea : MonoBehaviour
{
    [Header("Links")]
    public Island island;                 // auto-assigned from parent if null
    [Tooltip("Optional: use a specific UI prefab for this dock; otherwise island.islandUIPrefab is used.")]
    public GameObject dockUIPrefabOverride;

    [Header("Dock Points")]
    public Transform snapPoint;           // where the boat snaps
    public Transform cameraAnchor;        // where the camera locks (Dredge-style)

    void Awake()
    {
        if (island == null)
            island = GetComponentInParent<Island>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        GameManager.Instance.ShowDockButton(this);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        GameManager.Instance.HideDockButton(this);
    }

    // Returns the UI prefab to spawn for this dock
    public GameObject GetUIPrefab()
    {
        if (dockUIPrefabOverride) return dockUIPrefabOverride;
        return island ? island.islandUIPrefab : null;
    }
}
