using UnityEngine;

public class GargouilleDetecteur : MonoBehaviour
{
    [Header("Detection Settings")]
    public float detectionRadius = 5f;
    public LayerMask playerLayer;

    private bool playerAlreadyDetected = false;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !playerAlreadyDetected)
        {
            playerAlreadyDetected = true;
            Debug.Log($"Player detected by Gargoyle at position: {transform.position}");
            
            // Trouve tous les fantômes et les envoie vers cette position
            GostIA_Controller[] ghosts = FindObjectsOfType<GostIA_Controller>();
            Debug.Log($"Found {ghosts.Length} ghosts");
            
            foreach (var ghost in ghosts)
            {
                ghost.MoveToPoint(transform.position);
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Reset après un délai pour permettre une nouvelle détection
            Invoke("ResetDetection", 2f);
        }
    }

    void ResetDetection()
    {
        playerAlreadyDetected = false;
        Debug.Log("Gargoyle detection reset");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}