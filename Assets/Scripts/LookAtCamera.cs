using UnityEngine;

public class LookAtCamera : MonoBehaviour
{
    // Drag the camera into this field in the Inspector
    // Replaces the fragile GameObject.Find("Camera") call
    [SerializeField] private Camera targetCamera;
    public Transform Player;

    void Update()
    {
        if (targetCamera == null) return;
        Vector3 targetPosition = new Vector3(targetCamera.transform.position.x, transform.position.y, targetCamera.transform.position.z);
        transform.LookAt(targetPosition);
        transform.position = new Vector3(Player.transform.position.x, Player.position.y + 1.5f, Player.transform.position.z);
    }
}
