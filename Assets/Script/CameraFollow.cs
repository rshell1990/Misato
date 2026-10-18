using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Transform playerTransform;
    public Vector3 offset;
    public float smoothSpeed = 0.125f;

    private void LateUpdate()
    {
        Vector3 desiredPosition = playerTransform.position + offset;
        // Exponential smoothing: the fraction closed per frame is independent of the
        // frame rate, so the camera trails by the same amount at 30 fps and at 144 fps.
        // A plain smoothSpeed * Time.deltaTime lerp scales with the time step and makes
        // the follow feel tighter on slow frames and lag further behind on fast ones.
        float t = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, t);
    }
}
