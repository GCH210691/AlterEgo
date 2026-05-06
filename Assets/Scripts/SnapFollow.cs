using UnityEngine;

public class SnapFollow : MonoBehaviour
{
    public Transform target;
    public float snap = 50f;


    // Update is called once per frame
    void Update()
    {
        if (target != null && snap > 0f)
        {
            float snappedX = Mathf.Round(target.position.x / snap) * snap;

            Vector3 pos = transform.position;
            pos.x = snappedX;
            transform.position = pos;
        }
    }
}
