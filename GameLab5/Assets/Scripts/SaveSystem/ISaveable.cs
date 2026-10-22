/* =========================================================================================================
 * I-SAVEABLE INTERFACE
 * =========================================================================================================
 * Interface implemented by any MonoBehaviour in the game that needs its state preserved in save files.
 * Provides compile-time safety and prevents reflection stripping in WebGL (IL2CPP).
 * =========================================================================================================
 */
public interface ISaveable
{
    /// <summary>
    /// Writes this component's persistent state into the shared save data container.
    /// </summary>
    /// <param name="data">The root GameSaveData object being populated.</param>
    void SaveData(GameSaveData data);

    /// <summary>
    /// Reads and restores this component's state from the shared save data container.
    /// </summary>
    /// <param name="data">The root GameSaveData object being loaded.</param>
    void LoadData(GameSaveData data);
}
