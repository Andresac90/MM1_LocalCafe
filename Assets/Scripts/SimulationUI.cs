using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// Manages all UI for the M/M/1 Queue Simulation.
/// Displays real-time stats, parameter controls, and theoretical comparisons.
public class SimulationUI : MonoBehaviour
{
    [Header("Parameter Controls")]
    public Slider interArrivalSlider;
    public Slider serviceTimeSlider;
    public Slider simSpeedSlider;
    public TMP_Text interArrivalLabel;
    public TMP_Text serviceTimeLabel;
    public TMP_Text simSpeedLabel;

    [Header("Control Buttons")]
    public Button startButton;
    public Button stopButton;
    public Button resetButton;

    [Header("Stats Display - Simulation")]
    public TMP_Text clockText;
    public TMP_Text queueLengthText;
    public TMP_Text spawnedServedText;
    public TMP_Text serverStatusText;
    public TMP_Text avgWaitText;
    public TMP_Text avgSystemTimeText;
    public TMP_Text idlePercentText;
    public TMP_Text rhoText;

    [Header("Stats Display - Theoretical")]
    public TMP_Text theoIdleText;
    public TMP_Text theoLqText;
    public TMP_Text theoWText;
    public TMP_Text theoServedHrText;

    [Header("Legend")]
    public TMP_Text legendText;

    private QueueSimManager sim;

    private void Start()
    {
        sim = QueueSimManager.Instance;
        if (sim == null)
        {
            Debug.LogError("SimulationUI: QueueSimManager not found!");
            return;
        }

        // Setup sliders
        if (interArrivalSlider != null)
        {
            interArrivalSlider.minValue = 10f;
            interArrivalSlider.maxValue = 300f;
            interArrivalSlider.value = sim.meanInterArrivalTime;
            interArrivalSlider.onValueChanged.AddListener(OnInterArrivalChanged);
        }

        if (serviceTimeSlider != null)
        {
            serviceTimeSlider.minValue = 10f;
            serviceTimeSlider.maxValue = 300f;
            serviceTimeSlider.value = sim.meanServiceTime;
            serviceTimeSlider.onValueChanged.AddListener(OnServiceTimeChanged);
        }

        if (simSpeedSlider != null)
        {
            simSpeedSlider.minValue = 1f;
            simSpeedSlider.maxValue = 100f;
            simSpeedSlider.value = sim.simulationSpeed;
            simSpeedSlider.onValueChanged.AddListener(OnSimSpeedChanged);
        }

        // Setup buttons
        if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
        if (stopButton != null) stopButton.onClick.AddListener(OnStopClicked);
        if (resetButton != null) resetButton.onClick.AddListener(OnResetClicked);

        // Set legend
        if (legendText != null)
        {
            legendText.text = "<color=#4DB8FF>Blue</color> = Arriving  " +
                              "<color=#FFD933>Yellow</color> = Waiting  " +
                              "<color=#33E64D>Green</color> = Being Served  " +
                              "<color=#999999>Gray</color> = Leaving";
        }

        UpdateTheoreticalDisplay();
    }

    private void Update()
    {
        if (sim == null || !sim.isRunning) return;

        // Update simulation stats
        if (clockText != null)
            clockText.text = $"Sim Clock: {sim.SimClock:F1}s ({sim.SimClock / 60f:F1} min)";

        if (queueLengthText != null)
            queueLengthText.text = $"Queue Length: {sim.QueueLength} (Avg: {sim.AvgQueueLength:F2})";

        if (spawnedServedText != null)
            spawnedServedText.text = $"Spawned: {sim.TotalSpawned} | Served: {sim.TotalServed}";

        if (serverStatusText != null)
        {
            serverStatusText.text = sim.ServerIdle ? "Server: IDLE" : "Server: BUSY";
            serverStatusText.color = sim.ServerIdle ? Color.green : Color.red;
        }

        if (avgWaitText != null)
            avgWaitText.text = $"Avg Wait: {sim.AvgWaitTime:F1}s ({sim.AvgWaitTime / 60f:F1} min)";

        if (avgSystemTimeText != null)
            avgSystemTimeText.text = $"Avg Time in System: {sim.AvgSystemTime:F1}s ({sim.AvgSystemTime / 60f:F1} min)";

        if (idlePercentText != null)
            idlePercentText.text = $"Server Idle: {sim.IdlePercent:F1}%";

        if (rhoText != null)
            rhoText.text = $"Rho (traffic intensity): {sim.Rho:F4}";
    }

    private void OnInterArrivalChanged(float val)
    {
        sim.meanInterArrivalTime = val;
        if (interArrivalLabel != null)
            interArrivalLabel.text = $"Mean Inter-Arrival: {val:F1}s (Lambda={1f / val:F4}/s)";
        UpdateTheoreticalDisplay();
    }

    private void OnServiceTimeChanged(float val)
    {
        sim.meanServiceTime = val;
        if (serviceTimeLabel != null)
            serviceTimeLabel.text = $"Mean Service Time: {val:F1}s (Mu={1f / val:F4}/s)";
        UpdateTheoreticalDisplay();
    }

    private void OnSimSpeedChanged(float val)
    {
        sim.simulationSpeed = val;
        if (simSpeedLabel != null)
            simSpeedLabel.text = $"Sim Speed: {val:F0}x";
    }

    private void OnStartClicked()
    {
        sim.StartSimulation();
    }

    private void OnStopClicked()
    {
        sim.StopSimulation();
    }

    private void OnResetClicked()
    {
        sim.ResetSimulation();
        // Clear display
        if (clockText != null) clockText.text = "Sim Clock: 0.0s";
        if (queueLengthText != null) queueLengthText.text = "Queue Length: 0";
        if (spawnedServedText != null) spawnedServedText.text = "Spawned: 0 | Served: 0";
        if (serverStatusText != null) { serverStatusText.text = "Server: IDLE"; serverStatusText.color = Color.green; }
        if (avgWaitText != null) avgWaitText.text = "Avg Wait: 0.0s";
        if (avgSystemTimeText != null) avgSystemTimeText.text = "Avg Time in System: 0.0s";
        if (idlePercentText != null) idlePercentText.text = "Server Idle: --";
    }

    private void UpdateTheoreticalDisplay()
    {
        if (sim == null) return;
        float rho = sim.Rho;

        if (theoIdleText != null)
            theoIdleText.text = rho < 1f
                ? $"Theo P(idle): {(1f - rho) * 100f:F2}%"
                : "Theo P(idle): UNSTABLE (rho >= 1)";

        if (theoLqText != null)
            theoLqText.text = rho < 1f
                ? $"Theo Avg Queue (Lq): {rho * rho / (1f - rho):F2}"
                : "Theo Lq: UNSTABLE";

        if (theoWText != null)
            theoWText.text = rho < 1f
                ? $"Theo Avg System Time (W): {1f / ((1f - rho) * sim.Mu):F1}s ({1f / ((1f - rho) * sim.Mu) / 60f:F1} min)"
                : "Theo W: UNSTABLE";

        if (theoServedHrText != null)
            theoServedHrText.text = $"Theo Served/hr: {sim.Mu * 3600f:F1}";

        if (rhoText != null)
            rhoText.text = $"Rho (traffic intensity): {rho:F4}";
    }
}
