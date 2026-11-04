using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// SessionManager - Saves and restores game session state
/// Automatically saves when game closes and restores on game start
/// Works across all devices using Unity's persistent data path
/// 
/// Tracked Data:
/// - Current level (1-5)
/// - Current task progress
/// - Device placement positions and rotations
/// - PC/Router IP configurations
/// - Connection states
/// - Progress percentage
/// </summary>
public class SessionManager : MonoBehaviour
{
    public static SessionManager Instance { get; private set; }

    [System.Serializable]
    public class SessionData
    {
        public string deviceId = "";  // Unique device identifier
        public int currentLevel = 1;
        public int currentTask = 1;
        public float progressPercentage = 0f;
        public string timestamp = "";
        
        // Device positions (store as Vector3 data)
        public Dictionary<string, Vector3PositionData> devicePositions = new Dictionary<string, Vector3PositionData>();
        
        // IP configurations
        public Dictionary<string, string> ipConfigurations = new Dictionary<string, string>();
        
        // Completion states
        public bool[] completedTasks = new bool[22];
        
        // Miscellaneous flags
        public Dictionary<string, bool> flags = new Dictionary<string, bool>();
    }

    [System.Serializable]
    public class Vector3PositionData
    {
        public float x, y, z;
        public float rotX, rotY, rotZ;

        public Vector3PositionData(Vector3 position, Quaternion rotation)
        {
            x = position.x;
            y = position.y;
            z = position.z;
            rotX = rotation.eulerAngles.x;
            rotY = rotation.eulerAngles.y;
            rotZ = rotation.eulerAngles.z;
        }

        public Vector3 GetPosition() => new Vector3(x, y, z);
        public Quaternion GetRotation() => Quaternion.Euler(rotX, rotY, rotZ);
    }

    private SessionData currentSession;
    private string sessionFilePath;
    private const string SESSION_FILE_NAME = "GameSession.json";

    private void Awake()
    {
        // Singleton pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Set up file path
        sessionFilePath = System.IO.Path.Combine(Application.persistentDataPath, SESSION_FILE_NAME);
        
        Debug.Log($"✓ SessionManager initialized");
        Debug.Log($"  Session file path: {sessionFilePath}");
    }

    private void Start()
    {
        // Load session when game starts
        LoadSession();
    }

    private void OnApplicationQuit()
    {
        // Save session when game closes
        SaveSession();
        Debug.Log("✓ Session saved on application quit");
    }

    /// <summary>
    /// Save current game state to file
    /// </summary>
    public void SaveSession()
    {
        try
        {
            // Update timestamp
            currentSession.timestamp = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            
            // Serialize to JSON
            string json = JsonUtility.ToJson(currentSession, true);
            
            // Write to file
            System.IO.File.WriteAllText(sessionFilePath, json);
            
            Debug.Log($"✅ Session saved successfully");
            Debug.Log($"   Device ID: {currentSession.deviceId}");
            Debug.Log($"   Level: {currentSession.currentLevel}");
            Debug.Log($"   Task: {currentSession.currentTask}");
            Debug.Log($"   Progress: {currentSession.progressPercentage}%");
            Debug.Log($"   Time: {currentSession.timestamp}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Failed to save session: {e.Message}");
        }
    }

    /// <summary>
    /// Load game state from file
    /// </summary>
    public void LoadSession()
    {
        try
        {
            if (System.IO.File.Exists(sessionFilePath))
            {
                // Read from file
                string json = System.IO.File.ReadAllText(sessionFilePath);
                
                // Deserialize from JSON
                currentSession = JsonUtility.FromJson<SessionData>(json);
                
                Debug.Log($"✅ Session loaded successfully");
                Debug.Log($"   Device ID: {currentSession.deviceId}");
                Debug.Log($"   Level: {currentSession.currentLevel}");
                Debug.Log($"   Task: {currentSession.currentTask}");
                Debug.Log($"   Progress: {currentSession.progressPercentage}%");
                Debug.Log($"   Last played: {currentSession.timestamp}");
            }
            else
            {
                // No session file - create new
                CreateNewSession();
                Debug.Log($"ℹ️ No previous session found - starting fresh");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Failed to load session: {e.Message}");
            CreateNewSession();
        }
    }

    /// <summary>
    /// Create a fresh session
    /// </summary>
    private void CreateNewSession()
    {
        currentSession = new SessionData();
        
        // Generate unique device ID if not already set
        if (string.IsNullOrEmpty(currentSession.deviceId))
        {
            currentSession.deviceId = GenerateDeviceId();
        }
        
        currentSession.currentLevel = 1;
        currentSession.currentTask = 1;
        currentSession.progressPercentage = 0f;
        currentSession.timestamp = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        currentSession.devicePositions = new Dictionary<string, Vector3PositionData>();
        currentSession.ipConfigurations = new Dictionary<string, string>();
        currentSession.completedTasks = new bool[22];
        currentSession.flags = new Dictionary<string, bool>();
        
        Debug.Log($"🆕 New session created - Device ID: {currentSession.deviceId}");
    }

    /// <summary>
    /// Generate a unique device ID based on device name and timestamp
    /// </summary>
    private string GenerateDeviceId()
    {
        string deviceName = SystemInfo.deviceName;
        string deviceModel = SystemInfo.deviceModel;
        string uniqueId = SystemInfo.deviceUniqueIdentifier;
        
        // Create device ID: DeviceName_Model_Timestamp
        string deviceId = $"{deviceName}_{deviceModel}_{System.DateTime.Now.Ticks}";
        
        Debug.Log($"✅ Device ID Generated: {deviceId}");
        Debug.Log($"   Device Name: {deviceName}");
        Debug.Log($"   Device Model: {deviceModel}");
        Debug.Log($"   Unique ID: {uniqueId}");
        
        return deviceId;
    }

    /// <summary>
    /// Update current level in session
    /// </summary>
    public void SetCurrentLevel(int levelId)
    {
        if (currentSession != null)
        {
            currentSession.currentLevel = levelId;
            Debug.Log($"📍 Session level updated to: {levelId}");
            SaveSession(); // AUTO-SAVE
        }
    }

    /// <summary>
    /// Update current task in session
    /// </summary>
    public void SetCurrentTask(int taskId)
    {
        if (currentSession != null)
        {
            currentSession.currentTask = taskId;
            Debug.Log($"📍 Session task updated to: {taskId}");
            SaveSession(); // AUTO-SAVE
        }
    }

    /// <summary>
    /// Update progress percentage
    /// </summary>
    public void SetProgressPercentage(float percentage)
    {
        if (currentSession != null)
        {
            currentSession.progressPercentage = percentage;
            Debug.Log($"📊 Session progress updated to: {percentage}%");
            SaveSession(); // AUTO-SAVE
        }
    }

    /// <summary>
    /// Save a device position (for restoring placement)
    /// </summary>
    public void SaveDevicePosition(string deviceName, Vector3 position, Quaternion rotation)
    {
        if (currentSession != null)
        {
            currentSession.devicePositions[deviceName] = new Vector3PositionData(position, rotation);
            Debug.Log($"💾 Saved position for {deviceName}");
            SaveSession(); // AUTO-SAVE
        }
    }

    /// <summary>
    /// Get a device position
    /// </summary>
    public bool TryGetDevicePosition(string deviceName, out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;

        if (currentSession != null && currentSession.devicePositions.ContainsKey(deviceName))
        {
            var posData = currentSession.devicePositions[deviceName];
            position = posData.GetPosition();
            rotation = posData.GetRotation();
            return true;
        }

        return false;
    }

    /// <summary>
    /// Save IP configuration
    /// </summary>
    public void SaveIPConfiguration(string deviceName, string ipAddress)
    {
        if (currentSession != null)
        {
            currentSession.ipConfigurations[deviceName] = ipAddress;
            Debug.Log($"💾 Saved IP for {deviceName}: {ipAddress}");
            SaveSession(); // AUTO-SAVE
        }
    }

    /// <summary>
    /// Get IP configuration
    /// </summary>
    public bool TryGetIPConfiguration(string deviceName, out string ipAddress)
    {
        ipAddress = "";

        if (currentSession != null && currentSession.ipConfigurations.ContainsKey(deviceName))
        {
            ipAddress = currentSession.ipConfigurations[deviceName];
            return true;
        }

        return false;
    }

    /// <summary>
    /// Save router configuration (Fa0/1 LAN gateway IP)
    /// </summary>
    public void SaveRouterConfiguration(string routerIP)
    {
        if (currentSession != null)
        {
            currentSession.ipConfigurations["Router_Fa0/1"] = routerIP;
            Debug.Log($"💾 Saved Router Fa0/1 IP: {routerIP}");
            SaveSession(); // AUTO-SAVE
        }
    }

    /// <summary>
    /// Mark task as completed
    /// </summary>
    public void MarkTaskCompleted(int taskIndex)
    {
        if (currentSession != null && taskIndex >= 0 && taskIndex < currentSession.completedTasks.Length)
        {
            currentSession.completedTasks[taskIndex] = true;
            Debug.Log($"✅ Task {taskIndex} marked as completed");
            SaveSession(); // AUTO-SAVE
        }
    }

    /// <summary>
    /// Set a boolean flag
    /// </summary>
    public void SetFlag(string flagName, bool value)
    {
        if (currentSession != null)
        {
            currentSession.flags[flagName] = value;
            Debug.Log($"🚩 Flag '{flagName}' set to: {value}");
        }
    }

    /// <summary>
    /// Get a boolean flag
    /// </summary>
    public bool GetFlag(string flagName, bool defaultValue = false)
    {
        if (currentSession != null && currentSession.flags.ContainsKey(flagName))
        {
            return currentSession.flags[flagName];
        }

        return defaultValue;
    }

    /// <summary>
    /// Get current session data
    /// </summary>
    public SessionData GetCurrentSession() => currentSession;

    /// <summary>
    /// Get the unique device ID for this device
    /// </summary>
    public string GetDeviceId()
    {
        if (currentSession != null && !string.IsNullOrEmpty(currentSession.deviceId))
        {
            return currentSession.deviceId;
        }
        return "Unknown";
    }

    /// <summary>
    /// Clear session (for new game or reset)
    /// </summary>
    public void ClearSession()
    {
        try
        {
            if (System.IO.File.Exists(sessionFilePath))
            {
                System.IO.File.Delete(sessionFilePath);
            }

            CreateNewSession();
            Debug.Log("🧹 Session cleared successfully");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Failed to clear session: {e.Message}");
        }
    }

    /// <summary>
    /// Get session file size (for debugging)
    /// </summary>
    public long GetSessionFileSize()
    {
        try
        {
            if (System.IO.File.Exists(sessionFilePath))
            {
                return new System.IO.FileInfo(sessionFilePath).Length;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Failed to get file size: {e.Message}");
        }

        return 0;
    }

    /// <summary>
    /// Log session information (for debugging)
    /// </summary>
    public void LogSessionInfo()
    {
        if (currentSession == null)
        {
            Debug.Log("❌ No session data");
            return;
        }

        Debug.Log("═══ SESSION INFORMATION ═══");
        Debug.Log($"Current Level: {currentSession.currentLevel}");
        Debug.Log($"Current Task: {currentSession.currentTask}");
        Debug.Log($"Progress: {currentSession.progressPercentage}%");
        Debug.Log($"Last Played: {currentSession.timestamp}");
        Debug.Log($"Devices Saved: {currentSession.devicePositions.Count}");
        Debug.Log($"IP Configs: {currentSession.ipConfigurations.Count}");
        Debug.Log($"File Size: {GetSessionFileSize()} bytes");
        Debug.Log("═══════════════════════════");
    }
}
