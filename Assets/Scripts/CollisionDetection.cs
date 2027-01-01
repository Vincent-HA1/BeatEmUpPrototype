using UnityEngine;

public static class CollisionDetection 
{
    const float YDetectRange = 0.5f;
    public static bool CollisionValid(Transform object1, Transform object2)
    {
        return Mathf.Abs(object1.position.y - object2.position.y) <= YDetectRange;
    }

    public static bool CollisionValid(float yPosition1, float yPosition2)
    {
        return Mathf.Abs(yPosition1 - yPosition2) <= YDetectRange;
    }
}
