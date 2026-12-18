using UnityEngine;

public class AutoDestroy : MonoBehaviour
{
    // BubbleExplosion is instantiated per pop and has no pool to reclaim inactive clones.
    void OnEnable() => Destroy(gameObject, 3f);
}
