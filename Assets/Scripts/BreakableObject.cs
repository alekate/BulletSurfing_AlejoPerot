using System.Collections;
using UnityEngine;

public class BreakableObject : MonoBehaviour
{
    [Header("Configuración")]
    public float breakSpeedThreshold = 20f;
    public ParticleSystem destructionParticles;
    public float delayBeforeDestroy = 1.5f;

    private bool isBroken = false;
    private Collider[] colliders;
    private Renderer[] renderers;

    private void Start()
    {
        colliders = GetComponents<Collider>();
        renderers = GetComponentsInChildren<Renderer>();

        if (destructionParticles != null)
        {
            destructionParticles.Stop();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        TryBreak(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryBreak(other);
    }

    private void TryBreak(Collider other)
    {
        if (isBroken) return;

        NewSkateMovement skate = other.GetComponent<NewSkateMovement>();
        if (skate != null && skate.currentSpeed >= breakSpeedThreshold)
        {
            StartCoroutine(BreakObject());
        }
    }

    private IEnumerator BreakObject()
    {
        isBroken = true;

        foreach (var col in colliders)
        {
            col.enabled = false;
        }

        foreach (var rend in renderers)
        {
            if (destructionParticles != null && rend.gameObject == destructionParticles.gameObject)
                continue;

            rend.enabled = false;
        }

        if (destructionParticles != null)
        {
            destructionParticles.Play();
        }

        yield return new WaitForSeconds(delayBeforeDestroy);

        Destroy(gameObject);
    }
}