using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target; // Nhân vật cần theo dõi
    public float smoothSpeed = 0.125f; // Tốc độ mượt mà, giá trị càng cao camera càng bám sát
    public Vector3 offset; // Khoảng cách giữa camera và nhân vật

    void LateUpdate()
    {
        if (target == null)
        {
            Debug.LogWarning("CameraFollow2D: Target is not assigned!");
            return;
        }

        Vector3 desiredPosition = target.position + offset;
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
        transform.position = smoothedPosition;
    }
}