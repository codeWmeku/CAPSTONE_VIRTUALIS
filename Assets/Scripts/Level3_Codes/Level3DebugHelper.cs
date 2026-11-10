using UnityEngine;

/// <summary>
/// Temporary debug helper for Level 3 configuration panel issues
/// Attach this to any GameObject to test opening panels manually
/// </summary>
public class Level3DebugHelper : MonoBehaviour
{
    private Level3Manager level3Manager;
    private SwitchConfigurationLevel3 switchPanel;
    private PCConfigurationLevel3 pcPanel;

    private void Start()
    {
        level3Manager = FindAnyObjectByType<Level3Manager>();
        switchPanel = FindAnyObjectByType<SwitchConfigurationLevel3>();
        pcPanel = FindAnyObjectByType<PCConfigurationLevel3>();

        Debug.Log("=== LEVEL 3 DEBUG HELPER STARTED ===");
        Debug.Log($"Level3Manager found: {level3Manager != null}");
        Debug.Log($"SwitchConfigurationLevel3 found: {switchPanel != null}");
        Debug.Log($"PCConfigurationLevel3 found: {pcPanel != null}");

        if (level3Manager != null)
        {
            Debug.Log($"Current Task: {(int)level3Manager.GetCurrentTask()} ({level3Manager.GetCurrentTask()})");
        }
    }

    private void Update()
    {
        // Press 'S' key to force open Switch Configuration panel
        if (Input.GetKeyDown(KeyCode.S))
        {
            Debug.Log("🔑 DEBUG: 'S' key pressed - Force opening Switch Configuration");
            ForceOpenSwitchConfig();
        }

        // Press 'P' key to force open PC Configuration panel
        if (Input.GetKeyDown(KeyCode.P))
        {
            Debug.Log("🔑 DEBUG: 'P' key pressed - Force opening PC Configuration");
            ForceOpenPCConfig();
        }

        // Press 'T' key to print current task info
        if (Input.GetKeyDown(KeyCode.T))
        {
            Debug.Log("🔑 DEBUG: 'T' key pressed - Printing task info");
            PrintTaskInfo();
        }
    }

    private void ForceOpenSwitchConfig()
    {
        if (switchPanel == null)
        {
            Debug.LogError("❌ Switch panel is NULL - searching...");
            switchPanel = FindAnyObjectByType<SwitchConfigurationLevel3>();
        }

        if (switchPanel != null)
        {
            Debug.Log($"✓ Switch panel found, current active state: {switchPanel.gameObject.activeSelf}");
            Debug.Log($"   Panel GameObject name: {switchPanel.gameObject.name}");
            Debug.Log($"   Panel parent: {(switchPanel.transform.parent != null ? switchPanel.transform.parent.name : "null")}");
            
            switchPanel.gameObject.SetActive(true);
            Debug.Log($"✓ SetActive(true) called, new state: {switchPanel.gameObject.activeSelf}");
        }
        else
        {
            Debug.LogError("❌ Switch panel NOT FOUND in scene!");
        }
    }

    private void ForceOpenPCConfig()
    {
        if (pcPanel == null)
        {
            Debug.LogError("❌ PC panel is NULL - searching...");
            pcPanel = FindAnyObjectByType<PCConfigurationLevel3>();
        }

        if (pcPanel != null)
        {
            Debug.Log($"✓ PC panel found, current active state: {pcPanel.gameObject.activeSelf}");
            Debug.Log($"   Panel GameObject name: {pcPanel.gameObject.name}");
            Debug.Log($"   Panel parent: {(pcPanel.transform.parent != null ? pcPanel.transform.parent.name : "null")}");
            
            pcPanel.OpenConfigurationForPC(1);
            Debug.Log($"✓ OpenConfigurationForPC(1) called, new state: {pcPanel.gameObject.activeSelf}");
        }
        else
        {
            Debug.LogError("❌ PC panel NOT FOUND in scene!");
        }
    }

    private void PrintTaskInfo()
    {
        if (level3Manager == null)
        {
            level3Manager = FindAnyObjectByType<Level3Manager>();
        }

        if (level3Manager != null)
        {
            Level3Manager.TaskType currentTask = level3Manager.GetCurrentTask();
            Debug.Log("=== CURRENT TASK INFO ===");
            Debug.Log($"Task Number: {(int)currentTask}");
            Debug.Log($"Task Name: {currentTask}");
            Debug.Log($"ConfigureSwitch Task Number: {(int)Level3Manager.TaskType.ConfigureSwitch}");
            Debug.Log($"ConfigureIPs Task Number: {(int)Level3Manager.TaskType.ConfigureIPs}");
            Debug.Log($"Can open Switch Config: {(int)currentTask >= (int)Level3Manager.TaskType.ConfigureSwitch}");
            Debug.Log($"Can open PC Config: {(int)currentTask >= (int)Level3Manager.TaskType.ConfigureIPs}");
        }
        else
        {
            Debug.LogError("❌ Level3Manager NOT FOUND!");
        }
    }
}
