using UnityEngine;
using Cinemachine;

public class ImpulseFixer : MonoBehaviour
{
    void Start()
    {
        if (GetComponent<CinemachineImpulseListener>() == null)
        {
            gameObject.AddComponent<CinemachineImpulseListener>();
            Debug.Log("Impulse Listener ڵ ٿϴ!");
        }
    }
}
