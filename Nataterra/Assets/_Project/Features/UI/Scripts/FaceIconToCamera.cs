using UnityEngine;

public class FaceIconToCamera : MonoBehaviour
{
    [Header("Icon Scale Settings")]
    [SerializeField] bool EnableScale = true;
    [SerializeField] float Scale = 0.05f;
    [SerializeField] float ScaleReferenceDistance = 10f;
    [SerializeField][Range(0, 1)] float ScaleDistanceMultiplier = 1f;


    Vector3 _origin;
    Camera _cam;

    private void Start()
    {
        _origin = Vector3.zero;
        _cam = Camera.main;
    }

    void Update()
    {
        if (EnableScale)
        {
            float distance = Vector3.Distance(_origin, _cam.transform.position);

            float scaleDistanceFactor = distance / Mathf.Max(ScaleReferenceDistance, 0.001f);
            float iconScale = Scale * Mathf.Lerp(1f, scaleDistanceFactor, ScaleDistanceMultiplier);

            transform.localScale = Vector3.one * iconScale;
        }
        
        transform.rotation = _cam.transform.rotation;
    }

    
}
