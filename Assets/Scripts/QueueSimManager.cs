using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Core M/M/1 Queue Simulation Manager.
/// Manages customer spawning, queue logic, service, and statistics.
/// Assumes exponential inter-arrival and service times (Markovian).
public class QueueSimManager : MonoBehaviour
{
    public static QueueSimManager Instance { get; private set; }

    [Header("M/M/1 Parameters")]
    [Tooltip("Average inter-arrival time in seconds (1/lambda)")]
    public float meanInterArrivalTime = 104.99f;

    [Tooltip("Average service time in seconds (1/mu)")]
    public float meanServiceTime = 96.41f;

    [Header("Simulation Settings")]
    public float simulationSpeed = 10f;
    public int maxCustomersToSpawn = 200;
    public bool isRunning = false;

    [Header("References")]
    public Transform spawnPoint;
    public Transform queueStartPoint;
    public Transform servicePoint;
    public Transform exitPoint;
    public GameObject customerPrefab;

    [Header("Queue Layout")]
    public float spacingInQueue = 1.5f;
    public Vector3 queueDirection = Vector3.back; // direction queue extends

    // Queue data structures
    private Queue<CustomerAgent> waitingQueue = new Queue<CustomerAgent>();
    private CustomerAgent currentlyServing = null;
    private List<CustomerAgent> allCustomers = new List<CustomerAgent>();

    // Simulation state
    private float nextArrivalTime = 0f;
    private float serviceEndTime = float.MaxValue;
    private float simClock = 0f;
    private int totalSpawned = 0;
    private int totalServed = 0;
    private bool serviceIdle = true;

    // Statistics
    private float totalWaitTime = 0f;
    private float totalSystemTime = 0f;
    private float totalIdleTime = 0f;
    private float lastIdleStart = 0f;
    private int customersWhoWaited = 0;
    private List<float> waitTimes = new List<float>();
    private List<float> systemTimes = new List<float>();

    // Properties for UI
    public float SimClock => simClock;
    public int QueueLength => waitingQueue.Count;
    public int TotalSpawned => totalSpawned;
    public int TotalServed => totalServed;
    public bool ServerIdle => serviceIdle;
    public float Lambda => 1f / meanInterArrivalTime;
    public float Mu => 1f / meanServiceTime;
    public float Rho => Lambda / Mu;

    // Calculated stats
    public float AvgWaitTime => totalServed > 0 ? totalWaitTime / totalServed : 0f;
    public float AvgSystemTime => totalServed > 0 ? totalSystemTime / totalServed : 0f;
    public float IdlePercent => simClock > 0 ? (totalIdleTime / simClock) * 100f : 0f;
    public float AvgQueueLength => simClock > 0 ? GetAvgQueueLength() : 0f;

    // Theoretical M/M/1 values
    public float TheoreticalIdlePercent => (1f - Rho) * 100f;
    public float TheoreticalLq => Rho < 1f ? (Rho * Rho) / (1f - Rho) : float.PositiveInfinity;
    public float TheoreticalW => Rho < 1f ? 1f / ((1f - Rho) * Mu) : float.PositiveInfinity;
    public float TheoreticalServedPerHour => Mu * 3600f;

    // For average queue length tracking
    private float queueLengthTimeProduct = 0f;
    private float lastQueueChangeTime = 0f;
    private int lastQueueLength = 0;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (spawnPoint == null || queueStartPoint == null || servicePoint == null || exitPoint == null)
        {
            Debug.LogError("QueueSimManager: Assign all Transform references in the Inspector!");
            return;
        }
    }

    private void Update()
    {
        if (!isRunning) return;

        float dt = Time.deltaTime * simulationSpeed;
        simClock += dt;

        // Check for new arrival
        if (simClock >= nextArrivalTime && totalSpawned < maxCustomersToSpawn)
        {
            SpawnCustomer();
            ScheduleNextArrival();
        }

        // Check if service is complete
        if (!serviceIdle && simClock >= serviceEndTime)
        {
            FinishService();
        }

        // If server idle and queue not empty, start serving
        if (serviceIdle && waitingQueue.Count > 0)
        {
            StartService();
        }

        // Track idle time
        if (serviceIdle && lastIdleStart > 0)
        {
            // idle time accumulates naturally
        }
    }

    public void StartSimulation()
    {
        ResetSimulation();
        isRunning = true;
        simClock = 0f;
        lastIdleStart = 0f;
        serviceIdle = true;
        totalIdleTime = 0f;
        ScheduleNextArrival();

        Debug.Log($"Simulation started. Lambda={Lambda:F4}/s, Mu={Mu:F4}/s, Rho={Rho:F4}");
    }

    public void StopSimulation()
    {
        isRunning = false;
        // Finalize idle tracking
        if (serviceIdle)
        {
            totalIdleTime += simClock - lastIdleStart;
        }
        Debug.Log($"Simulation stopped at t={simClock:F1}s. Served={totalServed}, AvgWait={AvgWaitTime:F1}s");
    }

    public void ResetSimulation()
    {
        isRunning = false;
        simClock = 0f;
        totalSpawned = 0;
        totalServed = 0;
        totalWaitTime = 0f;
        totalSystemTime = 0f;
        totalIdleTime = 0f;
        customersWhoWaited = 0;
        serviceIdle = true;
        serviceEndTime = float.MaxValue;
        currentlyServing = null;
        queueLengthTimeProduct = 0f;
        lastQueueChangeTime = 0f;
        lastQueueLength = 0;
        waitTimes.Clear();
        systemTimes.Clear();

        // Destroy all customer objects
        foreach (var c in allCustomers)
        {
            if (c != null) Destroy(c.gameObject);
        }
        allCustomers.Clear();
        waitingQueue.Clear();
    }

    private void ScheduleNextArrival()
    {
        float interArrival = ExponentialRandom(meanInterArrivalTime);
        nextArrivalTime = simClock + interArrival;
    }

    private void SpawnCustomer()
    {
        totalSpawned++;

        GameObject obj = Instantiate(customerPrefab, spawnPoint.position, Quaternion.identity);
        obj.name = $"Customer_{totalSpawned}";

        CustomerAgent agent = obj.GetComponent<CustomerAgent>();
        if (agent == null) agent = obj.AddComponent<CustomerAgent>();

        agent.customerId = totalSpawned;
        agent.arrivalTime = simClock;
        agent.simulationSpeed = simulationSpeed;

        allCustomers.Add(agent);

        // Add to queue
        UpdateQueueLengthTracking();
        waitingQueue.Enqueue(agent);

        // Set queue position
        Vector3 queuePos = queueStartPoint.position + queueDirection.normalized * spacingInQueue * (waitingQueue.Count - 1);
        agent.MoveTo(queuePos);
        agent.SetState(CustomerState.Waiting);
    }

    private void StartService()
    {
        if (waitingQueue.Count == 0) return;

        // Track idle time ending
        if (serviceIdle)
        {
            totalIdleTime += simClock - lastIdleStart;
        }

        UpdateQueueLengthTracking();
        currentlyServing = waitingQueue.Dequeue();
        serviceIdle = false;

        float serviceTime = ExponentialRandom(meanServiceTime);
        serviceEndTime = simClock + serviceTime;

        currentlyServing.serviceStartTime = simClock;
        currentlyServing.serviceTime = serviceTime;

        float waitTime = simClock - currentlyServing.arrivalTime;
        currentlyServing.waitTime = waitTime;
        if (waitTime > 0.01f) customersWhoWaited++;

        currentlyServing.MoveTo(servicePoint.position);
        currentlyServing.SetState(CustomerState.BeingServed);

        // Shift remaining queue members forward
        RefreshQueuePositions();
    }

    private void FinishService()
    {
        if (currentlyServing == null) return;

        totalServed++;

        float waitTime = currentlyServing.waitTime;
        float sysTime = simClock - currentlyServing.arrivalTime;

        totalWaitTime += waitTime;
        totalSystemTime += sysTime;
        waitTimes.Add(waitTime);
        systemTimes.Add(sysTime);

        currentlyServing.departureTime = simClock;
        currentlyServing.MoveTo(exitPoint.position);
        currentlyServing.SetState(CustomerState.Leaving);

        // Destroy after a delay
        Destroy(currentlyServing.gameObject, 3f);

        currentlyServing = null;
        serviceIdle = true;
        lastIdleStart = simClock;
        serviceEndTime = float.MaxValue;
    }

    private void RefreshQueuePositions()
    {
        int i = 0;
        foreach (var agent in waitingQueue)
        {
            Vector3 pos = queueStartPoint.position + queueDirection.normalized * spacingInQueue * i;
            agent.MoveTo(pos);
            i++;
        }
    }

    private void UpdateQueueLengthTracking()
    {
        float elapsed = simClock - lastQueueChangeTime;
        queueLengthTimeProduct += lastQueueLength * elapsed;
        lastQueueChangeTime = simClock;
        lastQueueLength = waitingQueue.Count;
    }

    private float GetAvgQueueLength()
    {
        float current = queueLengthTimeProduct + lastQueueLength * (simClock - lastQueueChangeTime);
        return current / simClock;
    }

    /// Generate exponential random variate using inverse CDF method.
    /// X = -mean * ln(1 - U), where U ~ Uniform(0,1)
    public static float ExponentialRandom(float mean)
    {
        float u = Random.Range(0.0001f, 0.9999f);
        return -mean * Mathf.Log(1f - u);
    }
}
