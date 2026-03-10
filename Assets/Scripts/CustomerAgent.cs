using UnityEngine;

public enum CustomerState
{
    Arriving,
    Waiting,
    BeingServed,
    Leaving
}

/// Individual customer agent. Handles movement and visual state.
/// Attached to each spawned customer prefab.
public class CustomerAgent : MonoBehaviour
{
    [HideInInspector] public int customerId;
    [HideInInspector] public float arrivalTime;
    [HideInInspector] public float serviceStartTime;
    [HideInInspector] public float serviceTime;
    [HideInInspector] public float waitTime;
    [HideInInspector] public float departureTime;
    [HideInInspector] public float simulationSpeed = 1f;

    private Vector3 targetPosition;
    private CustomerState state = CustomerState.Arriving;
    private Renderer meshRenderer;
    private float moveSpeed = 5f;

    // Colors for different states
    private static readonly Color colorArriving = new Color(0.3f, 0.7f, 1f);   // light blue
    private static readonly Color colorWaiting = new Color(1f, 0.85f, 0.2f);    // yellow
    private static readonly Color colorServing = new Color(0.2f, 0.9f, 0.3f);   // green
    private static readonly Color colorLeaving = new Color(0.6f, 0.6f, 0.6f);   // gray

    private void Awake()
    {
        meshRenderer = GetComponentInChildren<Renderer>();
        targetPosition = transform.position;
    }

    private void Update()
    {
        // Smooth movement toward target
        if (Vector3.Distance(transform.position, targetPosition) > 0.05f)
        {
            float speed = moveSpeed * Mathf.Max(simulationSpeed * 0.5f, 1f);
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, speed * Time.deltaTime);
        }
    }

    public void MoveTo(Vector3 position)
    {
        targetPosition = position;
    }

    public void SetState(CustomerState newState)
    {
        state = newState;
        if (meshRenderer != null)
        {
            // Use a new material instance to avoid shared material issues
            switch (state)
            {
                case CustomerState.Arriving:
                    meshRenderer.material.color = colorArriving;
                    break;
                case CustomerState.Waiting:
                    meshRenderer.material.color = colorWaiting;
                    break;
                case CustomerState.BeingServed:
                    meshRenderer.material.color = colorServing;
                    break;
                case CustomerState.Leaving:
                    meshRenderer.material.color = colorLeaving;
                    break;
            }
        }
    }

    public CustomerState GetState() => state;
}
