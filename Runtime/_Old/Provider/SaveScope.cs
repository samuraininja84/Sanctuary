namespace Sanctuary
{
    /// <summary>
    /// Specifies the type of save data used in the application.
    /// </summary>
    /// <remarks>
    /// This enumeration defines the different categories of save data, which determine how the data is stored and accessed. 
    /// Use the appropriate value based on the scope and persistence requirements of the save data: 
    /// <list type="bullet"> 
    /// <item> <description> <see cref="Absolute"/>: Save data with absolute scope, unaffected by session, scene, or slot context.</description> </item>
    /// <item> <description> <see cref="Global"/>: Save data that is specific to a single save slot.</description> </item> 
    /// <item> <description> <see cref="Scene"/>: Save data associated with the current scene under the current save slot.</description> </item>
    /// </list>
    /// </remarks>
    public enum SaveScope
    {
        /// <summary>
        /// Save and load data with absolute scope, unaffected by session, scene, or slot context.
        /// </summary>
        /// <remarks>
        /// Recommended for use in debugging tools or global settings, as it can lead to data persistence issues if not managed carefully.
        /// Should be used sparingly, in single file save layouts, and only when the data is not specific to a session, scene, or slot.
        /// </remarks>
        Absolute = 0,
        /// <summary>
        /// Save and load data specific to the current save slot.
        /// </summary>
        /// <remarks>
        /// Recommended for most gameplay data.
        /// Can be used in both single file and multi-file save layouts, but is most commonly used in semi-multi-file layouts where each slot has its own directory with multiple named files.
        /// </remarks>
        Global = 1,
        /// <summary>
        /// Represents save data associated with the current scene under the current save slot.
        /// </summary>
        /// <remarks>
        /// This scope is typically used for scene-specific data that should be saved and loaded when transitioning between scenes within the same save slot.
        /// Should be used in multi-file save layouts where each scene has its own file or directory within the save slot's structure.
        /// </remarks>
        Scene = 2
    }

    public static class SaveScopeExtensions
    {
        public static bool IsValid(this SaveScope scope) => scope == SaveScope.Absolute || scope == SaveScope.Global || scope == SaveScope.Scene;
    }
}
